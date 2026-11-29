using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace G02
{
    public enum Phase { Decision, Spinning, Consonant, Vowel, Joker, Solution, Result }

    public sealed class Puzzle
    {
        public readonly string Id, Category, Answer;
        public Puzzle(string id, string category, string answer)
        {
            if (String.IsNullOrWhiteSpace(id) || String.IsNullOrWhiteSpace(category))
                throw new ArgumentException("Bulmaca kimliği ve kategorisi gerekli.");
            Answer = Turkish.Normalize(answer);
            bool hasLetter = false;
            foreach (char c in Answer)
            {
                if (Turkish.IsLetter(c)) hasLetter = true;
                else if (c != ' ' && !Char.IsPunctuation(c))
                    throw new ArgumentException("Cevap Türkçe harf ve noktalama içermeli.");
            }
            if (!hasLetter) throw new ArgumentException("Cevap boş olamaz.");
            Id = id; Category = category.Trim();
        }
    }

    public static class Turkish
    {
        public const string Alphabet = "ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ";
        public const string Vowels = "AEIİOÖUÜ";
        private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("tr-TR");
        public static string Normalize(string value)
        {
            return Regex.Replace((value ?? "").Normalize(NormalizationForm.FormC).Trim(), @"\s+", " ").ToUpper(Culture);
        }
        public static bool IsLetter(char c) { return Alphabet.IndexOf(c) >= 0; }
        public static bool IsVowel(char c) { return Vowels.IndexOf(c) >= 0; }
    }

    // A returned slice index is the authority for both scoring and wheel presentation.
    public static class Wheel
    {
        private static readonly string[] Labels = { "100", "200", "300", "100", "200", "300", "500", "İFLAS", "İFLAS", "400", "400", "750" };
        private static readonly int[] DisplayOrder = { 0, 1, 2, 7, 3, 4, 5, 6, 9, 8, 10, 11 };
        public static int Count { get { return Labels.Length; } }
        public const int TicketCount = 22;
        public static string Label(int index) { return Labels[index]; }
        public static bool IsBankrupt(int index)
        {
            ValidateIndex(index);
            return index == 7 || index == 8;
        }

        public static float StartAngle(int index)
        {
            ValidateIndex(index);
            int tickets = 0;
            foreach (int sector in DisplayOrder)
            {
                if (sector == index) break;
                tickets += IsBankrupt(sector) ? 1 : 2;
            }
            return tickets * (360f / TicketCount);
        }

        public static float SweepAngle(int index)
        {
            return (IsBankrupt(index) ? 1 : 2) * (360f / TicketCount);
        }

        public static float CenterAngle(int index)
        {
            return StartAngle(index) + SweepAngle(index) * .5f;
        }

        public static int FromTicket(int ticket)
        {
            if (ticket < 0 || ticket >= TicketCount) throw new ArgumentOutOfRangeException("ticket");
            foreach (int sector in DisplayOrder)
            {
                int weight = IsBankrupt(sector) ? 1 : 2;
                if (ticket < weight) return sector;
                ticket -= weight;
            }
            throw new InvalidOperationException("Çark ağırlıkları geçersiz.");
        }

        public static int Value(int index)
        {
            ValidateIndex(index);
            int value;
            return Int32.TryParse(Labels[index], out value) ? value : 0;
        }

        private static void ValidateIndex(int index)
        {
            if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException("index");
        }
    }

    public sealed partial class RoundSession
    {
        private readonly HashSet<char> guessed = new HashSet<char>();
        private readonly int[] letterOwners = new int[Turkish.Alphabet.Length];
        private int nextSpin;
        private int pendingSpin;
        private readonly bool competitive;
        private readonly long[] playerPoints = new long[3], playerBanks = new long[3], lastCommands = new long[3];
        private readonly StableRandom wheelRandom = new StableRandom(Environment.TickCount);
        private readonly Func<int> wheelSource;
        private long soloPoints, soloBank;
        public bool IsCompetitive { get { return competitive; } }
        public int CurrentPlayer { get; private set; }
        public int TurnId { get; private set; }
        public int RoundNumber { get; private set; }
        public int PendingSpinToken { get { return pendingSpin; } }
        public bool MatchComplete { get { return competitive && State == Phase.Result && RoundNumber >= 3; } }
        public string PlayerName(int player) { return player == 0 ? "SEN" : player == 1 ? "ADA" : "EFE"; }
        public long PlayerPoints(int player) { return playerPoints[player]; }
        public long PlayerBank(int player) { return playerBanks[player]; }
        public Guid RoundId { get; private set; }
        public Puzzle Puzzle { get; private set; }
        public Phase State { get; private set; }
        public int Lives { get; private set; }
        public long Points { get { return competitive ? playerPoints[CurrentPlayer] : soloPoints; } private set { if (competitive) playerPoints[CurrentPlayer] = value; else soloPoints = value; } }
        public long Bank { get { return competitive ? playerBanks[CurrentPlayer] : soloBank; } private set { if (competitive) playerBanks[CurrentPlayer] = value; else soloBank = value; } }
        public long Award { get; private set; }
        public bool Won { get; private set; }
        public int Slice { get; private set; }
        public string Message { get; private set; }

        public RoundSession(Puzzle puzzle) : this(puzzle, false, null) { }
        public RoundSession(Puzzle puzzle, bool competition, Func<int> drawWheel = null)
        {
            competitive = competition; wheelSource = drawWheel; RoundNumber = 1; TurnId = 1; Start(puzzle);
        }

        private void Start(Puzzle puzzle)
        {
            if (puzzle == null) throw new ArgumentNullException("puzzle");
            if (competitive) { Array.Clear(playerPoints, 0, 3); CurrentPlayer = (RoundNumber - 1) % 3; TurnId++; }
            Puzzle = puzzle; RoundId = Guid.NewGuid(); State = Phase.Decision;
            Lives = 3; Points = Award = 0; Won = false; Slice = -1;
            guessed.Clear();
            for (int i = 0; i < letterOwners.Length; i++) letterOwners[i] = -1;
            pendingSpin = 0; Message = "Çevir veya çözmeyi dene.";
        }

        public bool NewRound(Puzzle puzzle)
        {
            if (puzzle == null || State != Phase.Result || MatchComplete) return false;
            RoundNumber++;
            Start(puzzle); return true;
        }

        public bool RestartMatch(Puzzle puzzle)
        {
            if (puzzle == null || !MatchComplete) return false;
            Array.Clear(playerBanks, 0, 3); RoundNumber = 1; Start(puzzle); return true;
        }

        // Explicit command boundary: actor, round, turn and monotonic actor sequence.
        // Current demo invokes it locally; no transport/server is claimed.
        public bool Apply(MatchCommand command)
        {
            if (!competitive || command == null || command.Actor < 0 || command.Actor > 2 ||
                command.Round != RoundId || command.Turn != TurnId || command.Sequence <= lastCommands[command.Actor]) return false;
            bool next = command.Action == MatchAction.NextRound || command.Action == MatchAction.RestartMatch;
            if (next ? command.Actor != 0 || State != Phase.Result : command.Actor != CurrentPlayer || State == Phase.Result) return false;
            bool accepted;
            switch(command.Action) {
                case MatchAction.Spin: accepted = CanSpin && Spin(wheelSource == null ? Wheel.FromTicket(wheelRandom.Next(Wheel.TicketCount)) : wheelSource()) != 0; break;
                case MatchAction.Guess: accepted = Guess(command.Letter); break;
                case MatchAction.BuyVowel: accepted = BuyVowel(); break;
                case MatchAction.OpenSolution: accepted = OpenSolution(); break;
                case MatchAction.CancelSolution: accepted = CancelSolution(); break;
                case MatchAction.Submit: accepted = Submit(command.Text); break;
                case MatchAction.Pass: accepted = State == Phase.Decision; if (accepted) AdvanceTurn("Pas geçildi."); break;
                case MatchAction.NextRound: accepted = NewRound(command.NextPuzzle); break;
                case MatchAction.RestartMatch: accepted = RestartMatch(command.NextPuzzle); break;
                default: accepted = false; break;
            }
            if (accepted) lastCommands[command.Actor] = command.Sequence;
            return accepted;
        }

        public BotObservation Observe()
        {
            var used = new StringBuilder(); foreach(char c in Turkish.Alphabet) if (guessed.Contains(c)) used.Append(c);
            return new BotObservation(RoundId, TurnId, CurrentPlayer, State, Board, used.ToString(), Points, CanSpin, CanBuyVowel);
        }

        // Caller provides the sampled slice. Completion requires BOTH round and spin tokens.
        public int Spin(int slice)
        {
            if (State != Phase.Decision || slice < 0 || slice >= Wheel.Count || !HasAvailable(false)) return 0;
            Slice = slice; State = Phase.Spinning; pendingSpin = ++nextSpin;
            Message = "Çark dönüyor…"; return pendingSpin;
        }

        public bool CompleteSpin(Guid round, int spin)
        {
            if (round != RoundId || spin != pendingSpin || State != Phase.Spinning) return false;
            pendingSpin = 0;
            if (Wheel.IsBankrupt(Slice))
            {
                Points = 0;
                LoseLife("İflas: tur puanı sıfırlandı.");
            }
            else
            {
                State = Phase.Consonant;
                Message = Wheel.Value(Slice) + " puan / Bir sessiz seç.";
            }
            return true;
        }

        public bool BuyVowel()
        {
            if (State != Phase.Decision || Points < 250 || !HasAvailable(true)) return false;
            Points -= 250; State = Phase.Vowel; Message = "250 ödendi / Bir sesli seç."; return true;
        }

        public bool CanGuess(char letter)
        {
            string normalized = Turkish.Normalize(letter.ToString());
            if (normalized.Length != 1) return false;
            char c = normalized[0];
            if (!Turkish.IsLetter(c) || guessed.Contains(c)) return false;
            return State == Phase.Joker || (State == Phase.Consonant && !Turkish.IsVowel(c)) || (State == Phase.Vowel && Turkish.IsVowel(c));
        }

        public bool Guess(char letter)
        {
            if (!CanGuess(letter)) return false;
            char c = Turkish.Normalize(letter.ToString())[0];
            guessed.Add(c);
            letterOwners[Turkish.Alphabet.IndexOf(c)] = competitive ? CurrentPlayer : 0;
            int count = 0;
            foreach (char a in Puzzle.Answer) if (a == c) count++;
            if (count == 0) { LoseLife(c + " yok: bir can kaybettin."); return true; }
            long gain = State == Phase.Consonant ? (long)Wheel.Value(Slice) * count : 0;
            Points += gain;
            Message = count + " adet " + c + " açıldı. +" + gain;
            State = Phase.Decision;
            if (AllRevealed()) Finish(true);
            return true;
        }

        public bool OpenSolution()
        {
            if (State != Phase.Decision) return false;
            State = Phase.Solution; Message = competitive ? "Cümleyi yaz; yanlış çözümde sıra değişir." : "Cümleyi yaz; yanlış çözüm bir can götürür."; return true;
        }
        public bool CancelSolution()
        {
            if (State != Phase.Solution) return false;
            State = Phase.Decision; Message = "Çevir veya çözmeyi dene."; return true;
        }
        public bool Submit(string answer)
        {
            string normalized = Turkish.Normalize(answer);
            if (State != Phase.Solution || normalized.Length == 0) return false;
            if (normalized == Puzzle.Answer) Finish(true);
            else LoseLife("Yanlış çözüm: bir can kaybettin.");
            return true;
        }
        public bool WasGuessed(char c) { return guessed.Contains(c); }
        public int GuessedBy(char letter)
        {
            string normalized = Turkish.Normalize(letter.ToString());
            if (normalized.Length != 1) return -1;
            int index = Turkish.Alphabet.IndexOf(normalized[0]);
            return index < 0 ? -1 : letterOwners[index];
        }
        public string Board
        {
            get
            {
                var text = new StringBuilder();
                foreach (char c in Puzzle.Answer)
                    text.Append(State == Phase.Result || !Turkish.IsLetter(c) || guessed.Contains(c) ? c : '_');
                return text.ToString();
            }
        }
        public bool CanSpin { get { return State == Phase.Decision && HasAvailable(false); } }
        public bool CanBuyVowel { get { return State == Phase.Decision && Points >= 250 && HasAvailable(true); } }
        private bool HasAvailable(bool vowel)
        {
            foreach (char c in Turkish.Alphabet)
                if (Turkish.IsVowel(c) == vowel && !guessed.Contains(c)) return true;
            return false;
        }
        private bool AllRevealed()
        {
            foreach (char c in Puzzle.Answer)
                if (Turkish.IsLetter(c) && !guessed.Contains(c)) return false;
            return true;
        }
        private void LoseLife(string message)
        {
            if (competitive) { AdvanceTurn(message.Replace("bir can kaybettin.", "sıra değişti.")); return; }
            Lives--; Message = message; State = Phase.Decision;
            if (Lives == 0) Finish(false);
        }
        private void AdvanceTurn(string message)
        {
            pendingSpin = 0; CurrentPlayer = (CurrentPlayer + 1) % 3; TurnId++; State = Phase.Decision;
            Message = message + " Sıra: " + PlayerName(CurrentPlayer) + ".";
        }
        private void Finish(bool won)
        {
            if (State == Phase.Result) return;
            Won = won; Award = won ? Points : 0; Bank += Award;
            if (!won) Points = 0;
            if (competitive) for(int i=0;i<3;i++) if(i!=CurrentPlayer) playerPoints[i]=0;
            State = Phase.Result; Message = competitive ? PlayerName(CurrentPlayer) + " turu kazandı!" : won ? "Tur kazanıldı!" : "Canların bitti.";
        }
    }
}
