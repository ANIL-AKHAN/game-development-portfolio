using System;
using System.Collections.Generic;
using System.Text;

namespace G02
{
    public enum FinalPhase { Category, Letters, Ready, Solution, Result }
    public enum FinalAction { Category, ToggleLetter, Reveal, Ready, Submit }
    public sealed class FinalCommand
    {
        public Guid Final; public int Actor; public long Sequence;
        public FinalAction Action; public string Text; public char Letter;
    }
    public sealed partial class FinalSession
    {
        private readonly Puzzle[] candidates;
        private readonly HashSet<char> chosen=new HashSet<char>();
        private Puzzle puzzle;
        private long lastSequence;
        private double remaining=30;
        public const string Given="AER";
        public readonly Guid Id=Guid.NewGuid();
        public readonly int Finalist;
        public FinalPhase State {get;private set;}
        public int Version {get;private set;}
        public bool Paused {get;private set;}
        public bool Stopped {get;private set;}
        public bool Won {get;private set;}
        public int Bonus {get{return Won?500:0;}}
        public float Remaining {get{return (float)remaining;}}
        public string Category {get{return puzzle==null?"":puzzle.Category;}}
        public string Answer {get{return State==FinalPhase.Result&&puzzle!=null?puzzle.Answer:"";}}
        public string Message {get;private set;}
        public int Consonants {get{int n=0;foreach(char c in chosen)if(!Turkish.IsVowel(c))n++;return n;}}
        public int Vowels {get{int n=0;foreach(char c in chosen)if(Turkish.IsVowel(c))n++;return n;}}
        public bool CanReveal {get{return State==FinalPhase.Letters&&Consonants==3&&Vowels==1;}}
        public string[] Categories {get{var result=new List<string>();foreach(var p in candidates)if(!result.Contains(p.Category))result.Add(p.Category);return result.ToArray();}}
        public bool Selected(char c){return chosen.Contains(c);}
        public string SelectedLetters {get{var b=new StringBuilder();foreach(char c in Turkish.Alphabet)if(chosen.Contains(c))b.Append(c);return b.ToString();}}
        public FinalSession(int finalist,Puzzle[] content)
        {
            if(finalist<0||finalist>2)throw new ArgumentException("Finalist geçersiz.");
            FinalCatalog.Validate(content);candidates=(Puzzle[])content.Clone();Finalist=finalist;State=FinalPhase.Category;Version=1;
            Message="Kategorini seç; süre henüz başlamadı.";
        }
        public void SetPaused(bool value){Paused=value;}
        public void Stop(){Stopped=true;Paused=true;}
        public bool CanSelect(char c)
        {return State==FinalPhase.Letters&&Turkish.IsLetter(c)&&Given.IndexOf(c)<0&&(chosen.Contains(c)||(Turkish.IsVowel(c)?Vowels<1:Consonants<3));}
        public bool Apply(FinalCommand command)
        {
            if(command==null||command.Final!=Id||command.Actor!=Finalist||command.Sequence<=lastSequence||Stopped||Paused||State==FinalPhase.Result)return false;
            bool accepted=false;
            switch(command.Action){
                case FinalAction.Category:
                    if(State!=FinalPhase.Category)break;
                    foreach(var p in candidates)if(p.Category==command.Text){puzzle=p;State=FinalPhase.Letters;accepted=true;break;}
                    if(accepted){Message="3 sessiz + 1 sesli seç.";if(AllRevealed())Finish(true);}break;
                case FinalAction.ToggleLetter:
                    string normalized=Turkish.Normalize(command.Letter.ToString());if(normalized.Length!=1||!CanSelect(normalized[0]))break;
                    char c=normalized[0];if(!chosen.Remove(c))chosen.Add(c);accepted=true;break;
                case FinalAction.Reveal:
                    if(!CanReveal)break;State=FinalPhase.Ready;accepted=true;Message="Çözüm ekranı hazırlanıyor.";if(AllRevealed())Finish(true);break;
                case FinalAction.Ready:
                    if(State!=FinalPhase.Ready)break;State=FinalPhase.Solution;Message="30 saniyede finali çöz.";accepted=true;break;
                case FinalAction.Submit:
                    if(State!=FinalPhase.Solution||remaining<=0||String.IsNullOrWhiteSpace(command.Text))break;
                    accepted=true;if(Turkish.Normalize(command.Text)==puzzle.Answer)Finish(true);else Message="Yanlış çözüm; süre devam ediyor.";break;
            }
            if(accepted){lastSequence=command.Sequence;Version++;}return accepted;
        }
        public void Advance(float seconds)
        {
            if(State!=FinalPhase.Solution||Paused||Stopped||seconds<=0||Single.IsNaN(seconds)||Single.IsInfinity(seconds))return;
            remaining=Math.Max(0,remaining-seconds);if(remaining<.000001){remaining=0;Finish(false);Version++;}
        }
        private void Finish(bool won){if(State==FinalPhase.Result)return;Won=won;State=FinalPhase.Result;Message=won?"Final çözüldü! +500 bonus":"Süre doldu. Ana maç kasan korunur.";}
        private bool AllRevealed(){foreach(char c in Board)if(c=='_')return false;return true;}
        public string Board
        {
            get{if(puzzle==null)return "";var text=new StringBuilder();bool revealChosen=State==FinalPhase.Ready||State==FinalPhase.Solution||State==FinalPhase.Result;
                foreach(char c in puzzle.Answer)text.Append(State==FinalPhase.Result||!Turkish.IsLetter(c)||Given.IndexOf(c)>=0||revealChosen&&chosen.Contains(c)?c:'_');return text.ToString();}
        }
    }
    public static class FinalCatalog
    {
        public const string Version="g0211-pilot-1";
        public static void Validate(Puzzle[] content)
        {
            if(content==null||content.Length==0)throw new ArgumentException("Final içeriği gerekli.");
            var ids=new HashSet<string>();var answers=new HashSet<string>();
            foreach(var p in content)if(p==null||!ids.Add(p.Id)||!answers.Add(p.Answer))throw new ArgumentException("Tekrarlı veya boş final içeriği.");
        }
        public static Puzzle[] Create()
        {
            return new[]{
                new Puzzle("fin-01","Doğa","Bahar bahçesi"),new Puzzle("fin-02","Doğa","Orman yürüyüşü"),new Puzzle("fin-03","Doğa","Deniz kabuğu"),
                new Puzzle("fin-04","Doğa","Dağ çiçekleri"),new Puzzle("fin-05","Doğa","Kutup yıldızı"),new Puzzle("fin-06","Doğa","Sonbahar yaprakları"),
                new Puzzle("fin-07","Günlük yaşam","Sabah gazetesi"),new Puzzle("fin-08","Günlük yaşam","Pazar alışverişi"),new Puzzle("fin-09","Günlük yaşam","Çalışma masası"),
                new Puzzle("fin-10","Günlük yaşam","Bisiklet turu"),new Puzzle("fin-11","Günlük yaşam","Akşam yemeği"),new Puzzle("fin-12","Günlük yaşam","Mutfak önlüğü"),
                new Puzzle("fin-13","Kültür ve sanat","Tiyatro sahnesi"),new Puzzle("fin-14","Kültür ve sanat","Kütüphane rafı"),new Puzzle("fin-15","Kültür ve sanat","Resim atölyesi"),
                new Puzzle("fin-16","Kültür ve sanat","Keman konseri"),new Puzzle("fin-17","Kültür ve sanat","Şiir defteri"),new Puzzle("fin-18","Kültür ve sanat","Sinema perdesi")};
        }
    }
}
