using System;
using System.Collections.Generic;
namespace G02
{
    [Serializable] public sealed class PuzzleData
    {
        public string id,category,answer;
        public PuzzleData(Puzzle p){id=p.Id;category=p.Category;answer=p.Answer;}
        public Puzzle Restore(){return new Puzzle(id,category,answer);}
        public static PuzzleData[] Capture(Puzzle[] source){return Array.ConvertAll(source,p=>new PuzzleData(p));}
        public static Puzzle[] Restore(PuzzleData[] source){if(source==null||source.Length==0||source.Length>100)throw new ArgumentException("İçerik geçersiz.");return Array.ConvertAll(source,p=>p.Restore());}
    }
    [Serializable] public sealed class RoundData
    {
        public string id,used,message; public PuzzleData puzzle;
        public int seat,turn,number,phase,lives,slice,nextSpin,pendingSpin;
        public int[] letterOwners;
        public long[] points,banks,sequences;public long award;public bool won;public uint random;
    }
    [Serializable] public sealed class FinalData
    {
        public string id,selected,puzzleId,message; public PuzzleData[] candidates;
        public int finalist,phase,version;public long sequence;public double remaining;public bool won;
    }
    [Serializable] public sealed class MatchData
    {
        public int schema=1;public string id; public PuzzleData[] content,finalContent;public RoundData round;public FinalData final;
        public int index,version,humanRoundWins;public float spinElapsed,botElapsed,finalBotElapsed,botDelay;
        public float spinDuration;
        public bool enableFinal,finalPrepared,hasFinal;public long finalSequence;public string finalNotice;
        public string[] usedAnswers; public long[] sequences;public uint[] bots;public int difficulty;
    }
    public sealed partial class RoundSession
    {
        internal RoundData Capture(){return new RoundData{id=RoundId.ToString(),puzzle=new PuzzleData(Puzzle),used=Observe().Used,message=Message,seat=CurrentPlayer,turn=TurnId,number=RoundNumber,phase=(int)State,lives=Lives,slice=Slice,nextSpin=nextSpin,pendingSpin=pendingSpin,letterOwners=(int[])letterOwners.Clone(),points=(long[])playerPoints.Clone(),banks=(long[])playerBanks.Clone(),sequences=(long[])lastCommands.Clone(),award=Award,won=Won,random=wheelRandom.State};}
        internal static RoundSession Restore(RoundData d)
        {
            if(d==null||d.seat<0||d.seat>2||d.number<1||d.number>3||d.turn<1||!Enum.IsDefined(typeof(Phase),d.phase)||d.slice< -1||d.slice>=Wheel.Count||d.points==null||d.points.Length!=3||d.banks==null||d.banks.Length!=3||d.sequences==null||d.sequences.Length!=3||d.used==null||d.random==0||d.award<0||d.pendingSpin<0||d.nextSpin<d.pendingSpin)throw new ArgumentException("Tur kaydı geçersiz.");
            foreach(long n in d.points)if(n<0)throw new ArgumentException("Puan geçersiz.");foreach(long n in d.banks)if(n<0)throw new ArgumentException("Kasa geçersiz.");
            if(d.phase==(int)Phase.Spinning&&(d.pendingSpin==0||d.slice<0))throw new ArgumentException("Çark kaydı geçersiz.");
            var r=new RoundSession(d.puzzle.Restore(),true);r.RoundId=Guid.Parse(d.id);r.CurrentPlayer=d.seat;r.TurnId=d.turn;r.RoundNumber=d.number;r.State=(Phase)d.phase;r.Lives=d.lives;r.Slice=d.slice;r.nextSpin=d.nextSpin;r.pendingSpin=d.pendingSpin;r.Award=d.award;r.Won=d.won;r.Message=d.message;r.wheelRandom.State=d.random;
            Array.Copy(d.points,r.playerPoints,3);Array.Copy(d.banks,r.playerBanks,3);Array.Copy(d.sequences,r.lastCommands,3);
            foreach(char c in d.used){if(!Turkish.IsLetter(c)||!r.guessed.Add(c))throw new ArgumentException("Harf kaydı geçersiz.");}
            if (d.letterOwners != null)
            {
                if (d.letterOwners.Length != Turkish.Alphabet.Length)
                    throw new ArgumentException("Harf sahipliği kaydı geçersiz.");
                for (int i = 0; i < d.letterOwners.Length; i++)
                {
                    int owner = d.letterOwners[i];
                    if (owner < -1 || owner > 2 || owner >= 0 && !r.guessed.Contains(Turkish.Alphabet[i]))
                        throw new ArgumentException("Harf sahipliği kaydı geçersiz.");
                    r.letterOwners[i] = owner;
                }
            }
            return r;
        }
    }
    public sealed partial class FinalSession
    {
        internal FinalData Capture(){return new FinalData{id=Id.ToString(),selected=SelectedLetters,puzzleId=puzzle==null?null:puzzle.Id,candidates=PuzzleData.Capture(candidates),finalist=Finalist,phase=(int)State,version=Version,sequence=lastSequence,remaining=remaining,won=Won,message=Message};}
        internal FinalSession(FinalData d):this(d.finalist,PuzzleData.Restore(d.candidates))
        {
            if(!Enum.IsDefined(typeof(FinalPhase),d.phase)||Double.IsNaN(d.remaining)||Double.IsInfinity(d.remaining)||d.remaining<0||d.remaining>30||d.selected==null)throw new ArgumentException("Final kaydı geçersiz.");
            Id=Guid.Parse(d.id);State=(FinalPhase)d.phase;Version=d.version;lastSequence=d.sequence;remaining=d.remaining;Won=d.won;Message=d.message;
            foreach(var p in candidates)if(p.Id==d.puzzleId)puzzle=p;
            foreach(char c in d.selected)if(!Turkish.IsLetter(c)||Given.IndexOf(c)>=0||!chosen.Add(c))throw new ArgumentException("Final harf kaydı geçersiz.");
            if(Consonants>3||Vowels>1||State!=FinalPhase.Category&&puzzle==null||State==FinalPhase.Solution&&(remaining<=0||Consonants!=3||Vowels!=1)||Won&&State!=FinalPhase.Result)throw new ArgumentException("Final durumu geçersiz.");
        }
    }
    public sealed partial class MatchController
    {
        public Guid MatchId {get;private set;}=Guid.NewGuid();
        public MatchData Capture()
        {
            if(Stopped)throw new InvalidOperationException("Biten denetleyici kaydedilemez.");
            ObserveRoundResult();
            return new MatchData{id=MatchId.ToString(),content=PuzzleData.Capture(puzzles),finalContent=PuzzleData.Capture(finalContent),round=Session.Capture(),final=Final==null?null:Final.Capture(),hasFinal=Final!=null,index=puzzleIndex,version=Version,humanRoundWins=humanRoundWinMask,spinElapsed=spinElapsed,spinDuration=SpinDuration,botElapsed=botElapsed,finalBotElapsed=finalBotElapsed,botDelay=BotDelay,enableFinal=enableFinal,finalPrepared=finalPrepared,finalSequence=finalSequence,finalNotice=FinalNotice,usedAnswers=new List<string>(usedAnswers).ToArray(),sequences=(long[])sequences.Clone(),bots=Array.ConvertAll(bots,b=>b.RandomState),difficulty=(int)bots[0].Difficulty};
        }
        public static MatchController Restore(MatchData d)
        {
            if(d==null||d.schema!=1||d.sequences==null||d.sequences.Length!=3||d.bots==null||d.bots.Length!=3||d.usedAnswers==null||!Enum.IsDefined(typeof(BotDifficulty),d.difficulty)||!Finite(d.spinElapsed)||d.spinElapsed<0||!Finite(d.botElapsed)||d.botElapsed<0||!Finite(d.finalBotElapsed)||d.finalBotElapsed<0||!Finite(d.botDelay)||d.botDelay<GamePacing.BotThinkSeconds)throw new ArgumentException("Maç kaydı sürümü veya içeriği geçersiz.");
            // Older schema-1 saves omit this presentation duration and deserialize it as zero.
            float spinDuration = d.spinDuration == 0f ? GamePacing.SpinSeconds : d.spinDuration;
            if (!Finite(spinDuration) || spinDuration < MinimumSpinDuration || spinDuration > MaximumSpinDuration)
                throw new ArgumentException("Çark süresi geçersiz.");
            var m=new MatchController(PuzzleData.Restore(d.content),RoundSession.Restore(d.round),withFinal:d.enableFinal,finals:PuzzleData.Restore(d.finalContent));
            if(d.humanRoundWins<0||d.humanRoundWins>7||d.index<0||d.index>=m.puzzles.Length||m.puzzles[d.index].Id!=m.Session.Puzzle.Id)throw new ArgumentException("Tur içeriği uyuşmuyor.");
            m.humanRoundWinMask=d.humanRoundWins;m.MatchId=Guid.Parse(d.id);m.puzzleIndex=d.index;m.Version=d.version;m.spinElapsed=d.spinElapsed;m.SpinDuration=spinDuration;m.botElapsed=d.botElapsed;m.finalBotElapsed=d.finalBotElapsed;m.BotDelay=d.botDelay;m.finalPrepared=d.finalPrepared;m.finalSequence=d.finalSequence;m.FinalNotice=d.finalNotice;
            // Constructor shuffles finals; persisted order must be restored exactly.
            Array.Copy(PuzzleData.Restore(d.finalContent),m.finalContent,m.finalContent.Length);
            m.usedAnswers.Clear();foreach(string a in d.usedAnswers)m.usedAnswers.Add(a);Array.Copy(d.sequences,m.sequences,3);
            for(int i=0;i<3;i++){if(d.bots[i]==0)throw new ArgumentException("Bot kaydı geçersiz.");m.bots[i].RandomState=d.bots[i];}
            m.SetDifficulty((BotDifficulty)d.difficulty);if(d.hasFinal){if(d.final==null)throw new ArgumentException("Final kaydı eksik.");if(!m.Session.MatchComplete)throw new ArgumentException("Erken final kaydı.");m.Final=new FinalSession(d.final);}return m;
        }
        private static bool Finite(float value){return !Single.IsNaN(value)&&!Single.IsInfinity(value);}
    }
}
