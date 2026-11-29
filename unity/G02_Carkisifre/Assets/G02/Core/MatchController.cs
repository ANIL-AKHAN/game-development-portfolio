using System;
using System.Collections.Generic;

namespace G02
{
    // Transient public move receipt: never contains a bot's private solution draft.
    public sealed class BotFeedback
    {
        public readonly int Actor; public readonly MatchAction Action; public readonly char Letter;
        public readonly string Message; public readonly Guid Round; public readonly long Sequence;
        public readonly bool Successful;
        internal BotFeedback(int actor, MatchAction action, char letter, string message, Guid round, long sequence, bool successful)
        { Actor=actor;Action=action;Letter=letter;Message=message;Round=round;Sequence=sequence;Successful=successful; }
    }
    // Local match owner. No Unity, UI, files or network dependencies.
    public sealed partial class MatchController
    {
        private readonly Puzzle[] puzzles;
        private readonly BotAgent[] bots;
        private readonly long[] sequences = new long[3];
        private int puzzleIndex;
        private float spinElapsed, botElapsed;
        private readonly bool enableFinal;
        private readonly Puzzle[] finalContent;
        private readonly HashSet<string> usedAnswers=new HashSet<string>();
        private bool finalPrepared;
        private long finalSequence;
        private float finalBotElapsed;
        public FinalSession Final {get;private set;}
        public string FinalNotice {get;private set;}
        public RoundSession Session { get; private set; }
        public bool Paused { get; private set; }
        public bool Stopped { get; private set; }
        public int Version { get; private set; }
        public BotFeedback LastBotFeedback { get; private set; }
        private long botFeedbackSequence;
        public const float MinimumSpinDuration = 1.5f;
        public const float MaximumSpinDuration = 5.5f;
        public float SpinDuration { get; private set; } = GamePacing.SpinSeconds;
        public float BotDelay = GamePacing.BotThinkSeconds;
        public readonly bool[] HumanSeats = { true, false, false };
        public void SetDifficulty(BotDifficulty difficulty) { foreach(var bot in bots) bot.Difficulty=difficulty; }
        public float SpinProgress { get { return Math.Min(1, spinElapsed / SpinDuration); } }

        public MatchController(Puzzle[] content, RoundSession session = null, int seed = 0,bool withFinal=false,Puzzle[] finals=null)
        {
            if (content == null || content.Length == 0) throw new ArgumentException("Bulmaca paketi gerekli.");
            puzzles = (Puzzle[])content.Clone();
            Session = session ?? new RoundSession(puzzles[0], true);
            if (!Session.IsCompetitive) throw new ArgumentException("Rekabet oturumu gerekli.");
            bots = new[] { new BotAgent(seed), new BotAgent(seed + 1), new BotAgent(seed + 2) };
            Version = 1;
            enableFinal=withFinal;usedAnswers.Add(Session.Puzzle.Answer);
            finalContent=(Puzzle[])(finals??FinalCatalog.Create()).Clone();FinalCatalog.Validate(finalContent);
            var finalRandom=new Random(seed);for(int i=finalContent.Length-1;i>0;i--){int j=finalRandom.Next(i+1);var p=finalContent[i];finalContent[i]=finalContent[j];finalContent[j]=p;}
        }

        public void SetPaused(bool value) { Paused = value;if(Final!=null)Final.SetPaused(value); }
        public void Stop() { Stopped = true; Paused = true;if(Final!=null)Final.Stop(); }

        public bool Apply(MatchCommand command)
        {
            ObserveRoundResult();
            if (Stopped || Paused || !Session.Apply(command)) return false;
            ObserveRoundResult();
            sequences[command.Actor] = Math.Max(sequences[command.Actor], command.Sequence);
            botElapsed = 0;
            if (command.Action == MatchAction.Spin)
            {
                spinElapsed = 0;
                SpinDuration = GamePacing.SpinSeconds;
            }
            usedAnswers.Add(Session.Puzzle.Answer);
            if(LastBotFeedback!=null && LastBotFeedback.Round!=Session.RoundId) LastBotFeedback=null;
            if(command.Actor>0 && !HumanSeats[command.Actor]) RecordBotFeedback(command);
            Version++;
            return true;
        }

        private void RecordBotFeedback(MatchCommand command)
        {
            string name=Session.PlayerName(command.Actor), text; char letter='\0'; bool successful=true;
            switch(command.Action)
            {
                case MatchAction.Guess:
                    letter=Turkish.Normalize(command.Letter.ToString())[0];
                    successful=Session.Board.IndexOf(letter)>=0;
                    text=name+" · "+letter+" harfi · "+(successful?"Tahtada var.":"Tahtada yok.");break;
                case MatchAction.BuyVowel:text=name+" sesli harf satın aldı.";break;
                case MatchAction.Submit:
                    successful=Session.State==Phase.Result;
                    text=name+" çözüm denedi · "+(successful?"Doğru çözüm.":"Yanlış çözüm.");break;
                case MatchAction.Spin:text=name+" çarkı çevirdi.";break;
                case MatchAction.OpenSolution:text=name+" çözüm deniyor.";break;
                case MatchAction.CancelSolution:text=name+" harf seçimine döndü.";break;
                case MatchAction.Pass:text=name+" pas geçti.";break;
                default:return;
            }
            LastBotFeedback=new BotFeedback(command.Actor,command.Action,letter,text,Session.RoundId,++botFeedbackSequence,successful);
        }

        public bool Human(MatchAction action, char letter = '\0', string text = null)
        {
            bool next = action == MatchAction.NextRound || action == MatchAction.RestartMatch;
            int index = action == MatchAction.RestartMatch ? 0 : (puzzleIndex + 1) % puzzles.Length;
            var command = new MatchCommand {
                Round = Session.RoundId, Turn = Session.TurnId, Actor = 0,
                Sequence = ++sequences[0], Action = action, Letter = letter, Text = text,
                NextPuzzle = next ? puzzles[index] : null
            };
            if (!Apply(command)) return false;
            if (next) { puzzleIndex = index; spinElapsed = 0;if(action==MatchAction.RestartMatch){MatchId=Guid.NewGuid();humanRoundWinMask=0;if(Final!=null)Final.Stop();Final=null;finalPrepared=false;FinalNotice="";usedAnswers.Clear();usedAnswers.Add(Session.Puzzle.Answer);} }
            return true;
        }

        public bool HumanSpin(float duration)
        {
            if (!Finite(duration) || duration < MinimumSpinDuration || duration > MaximumSpinDuration)
                return false;
            if (!Human(MatchAction.Spin)) return false;
            SpinDuration = duration;
            return true;
        }

        public void Advance(float seconds)
        {
            if (Stopped || Paused || seconds <= 0 || Single.IsNaN(seconds) || Single.IsInfinity(seconds)) return;
            if (Session.MatchComplete){PrepareFinal();if(Final!=null){Final.Advance(seconds);AdvanceFinalBot(seconds);}return;}
            if (Session.State == Phase.Result) return;
            if (Session.State == Phase.Spinning) {
                spinElapsed += seconds;
                if (spinElapsed >= SpinDuration && Session.CompleteSpin(Session.RoundId, Session.PendingSpinToken)) {
                    botElapsed = 0; Version++;
                }
                return;
            }
            if (HumanSeats[Session.CurrentPlayer]) { botElapsed = 0; return; }
            botElapsed += seconds;
            if (botElapsed < BotDelay) return;
            int actor = Session.CurrentPlayer;
            var command = bots[actor].Decide(Session.Observe());
            command.Sequence = ++sequences[actor];
            Apply(command);
        }

        public void PrepareFinal()
        {
            if(finalPrepared||Stopped||!Session.MatchComplete)return;finalPrepared=true;
            if(!enableFinal)return;
            int[] ranking=Ranking();if(Session.PlayerBank(ranking[0])==Session.PlayerBank(ranking[1])){FinalNotice="Beraberlik · Final oynanmadı.";return;}
            var eligible=new List<Puzzle>();var categories=new HashSet<string>();
            foreach(var p in finalContent)if(!usedAnswers.Contains(p.Answer)){eligible.Add(p);categories.Add(p.Category);}
            if(categories.Count<3){FinalNotice="Uygun final içeriği bulunamadı.";return;}
            Final=new FinalSession(ranking[0],eligible.ToArray());Version++;
        }
        private void AdvanceFinalBot(float seconds)
        {
            if(Final.Finalist==0||Final.State==FinalPhase.Result)return;
            finalBotElapsed+=seconds;if(finalBotElapsed<BotDelay)return;finalBotElapsed=0;
            FinalAction action;string text=null;char letter='\0';
            if(Final.State==FinalPhase.Category){action=FinalAction.Category;text=Final.Categories[Final.Finalist%Final.Categories.Length];}
            else if(Final.State==FinalPhase.Letters){
                action=FinalAction.ToggleLetter;foreach(char c in "NLKDTMSYUBOÜŞZGÇHVPCÖFĞJİI")if(Final.CanSelect(c)&&!Final.Selected(c)){letter=c;break;}
                if(Final.CanReveal)action=FinalAction.Reveal;
            }else if(Final.State==FinalPhase.Ready)action=FinalAction.Ready;
            else{action=FinalAction.Submit;text=bots[Final.Finalist].FinalGuess(Final.Board);if(text==null)return;}
            Final.Apply(new FinalCommand{Final=Final.Id,Actor=Final.Finalist,Sequence=++finalSequence,Action=action,Text=text,Letter=letter});
        }
        public void FastForwardFinal(){if(Paused||Stopped||Final==null||Final.Finalist==0)return;for(int i=0;i<3000&&Final.State!=FinalPhase.Result;i++)Advance(.05f);}

        public int[] Ranking()
        {
            int[] seats = { 0, 1, 2 };
            Array.Sort(seats, (a, b) => {
                int score = Session.PlayerBank(b).CompareTo(Session.PlayerBank(a));
                return score == 0 ? a.CompareTo(b) : score;
            });
            return seats;
        }
        public int RankOf(int seat)
        {
            int rank = 1;
            for (int i = 0; i < 3; i++) if (Session.PlayerBank(i) > Session.PlayerBank(seat)) rank++;
            return rank;
        }
        public string WinnerText()
        {
            int[] seats = Ranking(); long best = Session.PlayerBank(seats[0]); string names = ""; int count = 0;
            foreach (int seat in seats) if (Session.PlayerBank(seat) == best) {
                names += (count++ > 0 ? " / " : "") + Session.PlayerName(seat);
            }
            return count > 1 ? "BERABERE · " + names : seats[0] == 0 ? "SEN KAZANDIN!" : names + " KAZANDI!";
        }
    }
}
