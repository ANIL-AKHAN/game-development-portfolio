using System;
using System.Collections.Generic;
namespace G02
{
    public enum MatchAction { Spin, Guess, BuyVowel, OpenSolution, CancelSolution, Submit, Pass, NextRound, RestartMatch }
    public sealed class MatchCommand
    {
        public Guid Round; public int Turn, Actor; public long Sequence;
        public MatchAction Action; public char Letter; public string Text; public Puzzle NextPuzzle;
    }
    // Intentionally contains NO Puzzle/Answer/Repository reference.
    public sealed class BotObservation
    {
        public readonly Guid Round; public readonly int Turn, Actor;
        public readonly Phase State; public readonly string Board, Used;
        public readonly long Points; public readonly bool CanSpin, CanBuy;
        public BotObservation(Guid round,int turn,int actor,Phase state,string board,string used,long points,bool canSpin,bool canBuy)
        {Round=round;Turn=turn;Actor=actor;State=state;Board=board;Used=used;Points=points;CanSpin=canSpin;CanBuy=canBuy;}
    }
    public sealed class BotAgent
    {
        private readonly StableRandom random;
        public BotDifficulty Difficulty=BotDifficulty.Normal;
        public uint RandomState {get{return random.State;} set{random.State=value;}}
        private long sequence;
        private const string Frequency = "AEİINRLKDTMSYUBOÜŞZGÇHVPCÖFĞJ";
        // A finite independent demonstration vocabulary; not the active puzzle's hidden answer.
        private static readonly string[] Vocabulary = {
            "TAŞ SOKAKLAR","TREN PENCERESİNDEN MANZARA","RENKLİ PERDELER","GÖL KENARINDA SESSİZLİK","TAZE MEYVE SEPETİ","MAHALLE BAKKALI","KİTAP DOLU RAFLAR","SABAH VAPURU","UZUN BİR YOL HİKAYESİ","PENCEREYE VURAN GÜNEŞ","ÇAM AĞAÇLARININ GÖLGESİ","YAĞMURLU BİR GÜN","LİMONLU EV KURABİYESİ","SAHİL BOYUNCA BİSİKLET","YENİ BİR ŞEHİR KEŞFİ","DUVARA ASILI TABLO",
            "BİR FİNCAN KAHVE","BİR BARDAK KAHVE","BİR FİNCAN SAHLEP","BİR BARDAK ŞERBET",
            "YAĞMURDAN SONRA GÖKKUŞAĞI","YAĞMURDAN SONRA SERİNLİK","YAĞMURDAN SONRA GÜNEŞ",
            "FIRINDAN YENİ ÇIKMIŞ EKMEK","FIRINDAN YENİ ÇIKMIŞ BÖREK","FIRINDAN SICAK EKMEK",
            "PENCERE KENARINDA BİR KOLTUK","PENCERE KENARINDA BİR MASA","PENCERE ÖNÜNDE BİR ÇİÇEK",
            "SOKAĞIN KÖŞESİNDEKİ KİTAPÇI","SOKAĞIN KÖŞESİNDEKİ FIRINCI","SOKAĞIN SONUNDAKİ KİTAPÇI",
            "MASANIN ÜZERİNDEKİ ANAHTAR","MASANIN ÜZERİNDEKİ BARDAK","MASANIN ALTINDAKİ KUTU",
            "BİR TUTAM MUTLULUK","AKŞAM ÜSTÜ YÜRÜYÜŞÜ","SICAK ÇORBA KOKUSU","SABAH ERKEN SAATLER",
            "GÖKYÜZÜNDE BEYAZ BULUTLAR","DENİZ KENARINDA BİR BANK","KÜÇÜK BİR HATIRA","RENKLİ BİR UÇURTMA",
            "BAHAR BAHÇESİ","BAHAR ÇİÇEĞİ","ORMAN YÜRÜYÜŞÜ","DENİZ KABUĞU","DAĞ ÇİÇEKLERİ","KUTUP YILDIZI","SONBAHAR YAPRAKLARI",
            "SABAH GAZETESİ","SABAH KAHVESİ","PAZAR ALIŞVERİŞİ","ÇALIŞMA MASASI","BİSİKLET TURU","AKŞAM YEMEĞİ","MUTFAK ÖNLÜĞÜ",
            "TİYATRO SAHNESİ","TİYATRO BİLETİ","KÜTÜPHANE RAFI","RESİM ATÖLYESİ","KEMAN KONSERİ","ŞİİR DEFTERİ","SİNEMA PERDESİ"
        };
        public BotAgent(int seed) { random=new StableRandom(seed); }
        public string FinalGuess(string board)
        {var candidates=Candidates(board);int known=0,total=0;foreach(char c in board){if(c=='_'||Turkish.IsLetter(c))total++;if(Turkish.IsLetter(c))known++;}return candidates.Count==1&&known>=3&&known>=total*.5f?candidates[0]:null;}
        public MatchCommand Decide(BotObservation view)
        {
            var command=new MatchCommand{Round=view.Round,Turn=view.Turn,Actor=view.Actor,Sequence=++sequence};
            var candidates=Candidates(view.Board);candidates.RemoveAll(word=>HasAbsentLetter(word,view));int known=0,total=0;
            foreach(char c in view.Board){if(c=='_'||Turkish.IsLetter(c))total++;if(Turkish.IsLetter(c))known++;}
            float threshold=Difficulty==BotDifficulty.Easy?.85f:Difficulty==BotDifficulty.Hard?.5f:.65f;
            if(!view.CanSpin)threshold=Math.Min(threshold,.4f);
            bool canSolve=total>0&&known>=3&&(float)known/total>=threshold&&candidates.Count==1;
            if(view.State==Phase.Decision){
                command.Action=canSolve?MatchAction.OpenSolution:view.CanBuy&&random.NextDouble()<.45?MatchAction.BuyVowel:view.CanSpin?MatchAction.Spin:MatchAction.Pass;
            }else if(view.State==Phase.Solution){
                command.Action=candidates.Count>0?MatchAction.Submit:MatchAction.CancelSolution;
                command.Text=candidates.Count>0?candidates[0]:"";
            }else{
                command.Action=MatchAction.Guess;var letters=new List<char>();
                foreach(char c in Frequency)if(view.Used.IndexOf(c)<0&&(view.State==Phase.Joker||view.State==Phase.Vowel&&Turkish.IsVowel(c)||view.State==Phase.Consonant&&!Turkish.IsVowel(c)))letters.Add(c);
                if(letters.Count==0){command.Action=MatchAction.Pass;return command;}
                // Sometimes explores rather than always choosing the highest frequency letter.
                if(Difficulty==BotDifficulty.Hard&&candidates.Count>0)letters.Sort((a,b)=>CandidateCount(candidates,b).CompareTo(CandidateCount(candidates,a)));
                double exploration=Difficulty==BotDifficulty.Easy?.65:Difficulty==BotDifficulty.Hard?.08:.28;
                command.Letter=letters[random.NextDouble()<exploration?random.Next(letters.Count):0];
            }
            return command;
        }
        private static int CandidateCount(List<string> words,char c){int n=0;foreach(var word in words)if(word.IndexOf(c)>=0)n++;return n;}
        private static bool HasAbsentLetter(string word,BotObservation view){foreach(char c in view.Used)if(view.Board.IndexOf(c)<0&&word.IndexOf(c)>=0)return true;return false;}
        private static List<string> Candidates(string board)
        {
            var result=new List<string>();foreach(string word in Vocabulary){
                if(word.Length!=board.Length)continue;bool match=true;
                for(int i=0;i<word.Length;i++)if(board[i]!='_'&&board[i]!=word[i]){match=false;break;}
                if(match)result.Add(word);
            }return result;
        }
    }
}
