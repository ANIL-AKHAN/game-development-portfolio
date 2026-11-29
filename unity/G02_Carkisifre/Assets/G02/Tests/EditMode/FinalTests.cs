using System;
using System.Linq;
using NUnit.Framework;
namespace G02.Tests
{
    public sealed class FinalTests
    {
        private long seq;
        private FinalSession New(){return new FinalSession(0,new[]{new Puzzle("f","Doğa","Bahar bahçesi")});}
        private bool Send(FinalSession f,FinalAction action,char c='\0',string text=null,int actor=0){return f.Apply(new FinalCommand{Final=f.Id,Actor=actor,Sequence=++seq,Action=action,Letter=c,Text=text});}
        private void Letters(FinalSession f){Assert.IsTrue(Send(f,FinalAction.Category,text:"Doğa"));foreach(char c in "BHÇİ")Assert.IsTrue(Send(f,FinalAction.ToggleLetter,c));}
        private void Ready(FinalSession f){Letters(f);Assert.IsTrue(Send(f,FinalAction.Reveal));Assert.IsTrue(Send(f,FinalAction.Ready));}
        [Test] public void SelectionIsUntimedAndDoesNotLeakChosenLetters()
        {
            var f=New();f.Advance(200);Assert.AreEqual(30,f.Remaining);Letters(f);Assert.AreEqual("_A_AR _A__E__",f.Board);Assert.IsEmpty(f.Answer);
            Assert.IsFalse(Send(f,FinalAction.ToggleLetter,'A'));Assert.IsFalse(Send(f,FinalAction.ToggleLetter,'K'));Assert.IsFalse(Send(f,FinalAction.ToggleLetter,'Ü'));
            Assert.IsTrue(Send(f,FinalAction.ToggleLetter,'B'));Assert.IsFalse(f.CanReveal);Assert.IsTrue(Send(f,FinalAction.ToggleLetter,'b'));
            Send(f,FinalAction.Reveal);f.Advance(999);Assert.AreEqual(FinalPhase.Ready,f.State);Assert.AreEqual(30,f.Remaining);Assert.AreEqual("BAHAR BAHÇE_İ",f.Board);
        }
        [Test] public void WrongAnswerDoesNotResetClockAndWinIsIdempotent()
        {
            var f=New();Ready(f);f.Advance(7);Assert.IsFalse(Send(f,FinalAction.Submit,text:" "));Assert.IsTrue(Send(f,FinalAction.Submit,text:"yanlış"));Assert.AreEqual(23,f.Remaining);
            Assert.IsTrue(Send(f,FinalAction.Submit,text:" bahar   bahçesi "));Assert.IsTrue(f.Won);Assert.AreEqual(500,f.Bonus);Assert.AreEqual("BAHAR BAHÇESİ",f.Answer);
            Assert.IsFalse(Send(f,FinalAction.Submit,text:"bahar bahçesi"));f.Advance(500);Assert.AreEqual(500,f.Bonus);
        }
        [Test] public void TimeoutPauseStopAndActorIdentityAreEnforced()
        {
            var f=New();Assert.IsFalse(Send(f,FinalAction.Category,text:"Doğa",actor:1));Ready(f);f.Advance(10);f.SetPaused(true);f.Advance(500);Assert.AreEqual(20,f.Remaining);
            Assert.IsFalse(Send(f,FinalAction.Submit,text:"bahar bahçesi"));f.SetPaused(false);f.Advance(20);Assert.AreEqual(FinalPhase.Result,f.State);Assert.AreEqual(0,f.Bonus);
            Assert.IsFalse(Send(f,FinalAction.Submit,text:"bahar bahçesi"));var next=New();Assert.IsFalse(next.Apply(new FinalCommand{Final=f.Id,Actor=0,Sequence=999,Action=FinalAction.Category,Text="Doğa"}));
            next.Stop();Assert.IsFalse(Send(next,FinalAction.Category,text:"Doğa"));
        }
        [TestCase(30)] [TestCase(60)] [TestCase(120)] public void DeadlineUsesElapsedTime(int fps)
        {var f=New();Ready(f);for(int i=0;i<30*fps+1;i++)f.Advance(1f/fps);Assert.AreEqual(FinalPhase.Result,f.State);Assert.AreEqual(0,f.Bonus);}
        [Test] public void AllLettersRevealedAwardsOnlyOnce()
        {var f=new FinalSession(0,new[]{new Puzzle("short","Doğa","BAHÇE")});Letters(f);Send(f,FinalAction.Reveal);Assert.AreEqual(FinalPhase.Result,f.State);Assert.AreEqual(500,f.Bonus);Assert.IsFalse(Send(f,FinalAction.Ready));}
        [Test] public void PilotContentHasUniqueAnswersAndThreeCategoryFinals()
        {
            var main=PuzzlePack.Create();var finals=FinalCatalog.Create();Assert.AreEqual(30,main.Length);Assert.AreEqual(18,finals.Length);FinalCatalog.Validate(main.Concat(finals).ToArray());
            Assert.AreEqual(3,finals.Select(p=>p.Category).Distinct().Count());foreach(var group in finals.GroupBy(p=>p.Category))Assert.AreEqual(6,group.Count());
            for(int seed=0;seed<20;seed++)Assert.AreEqual(3,PuzzlePack.CreateMatch(seed).Select(p=>p.Answer).Distinct().Count());
            Assert.Throws<ArgumentException>(()=>FinalCatalog.Validate(new[]{main[0],main[0]}));
        }
        public static MatchController Finished(int winner,bool finalEnabled=true)
        {
            var p=new Puzzle("main","Test","BAR");var m=new MatchController(new[]{p},new RoundSession(p,true,()=>0),withFinal:finalEnabled);long seq=100;
            for(int seat=0;seat<3;seat++){
                Action<MatchAction,char,string> apply=(action,letter,text)=>Assert.IsTrue(m.Apply(new MatchCommand{Round=m.Session.RoundId,Turn=m.Session.TurnId,Actor=seat,Sequence=++seq,Action=action,Letter=letter,Text=text}));
                if(seat==winner){apply(MatchAction.Spin,'\0',null);m.Advance(GamePacing.SpinSeconds+.01f);apply(MatchAction.Guess,'B',null);}
                apply(MatchAction.OpenSolution,'\0',null);apply(MatchAction.Submit,'\0',"BAR");if(seat<2)m.Human(MatchAction.NextRound);
            }m.PrepareFinal();return m;
        }
        [Test] public void UniqueLeaderQualifiesAndTieSkipsFinal()
        {var tie=Finished(-1);Assert.IsNull(tie.Final);var winner=Finished(0);Assert.IsNotNull(winner.Final);Assert.AreEqual(0,winner.Final.Finalist);Assert.AreEqual(100,winner.Session.PlayerBank(0));winner.Stop();Assert.IsTrue(winner.Final.Stopped);}
        [Test] public void FastForwardMatchesNormalBotSimulationAndDoesNotChangeBank()
        {var a=Finished(1);var b=Finished(1);a.FastForwardFinal();for(int i=0;i<3000&&b.Final.State!=FinalPhase.Result;i++)b.Advance(.05f);Assert.AreEqual(FinalPhase.Result,a.Final.State);Assert.AreEqual(b.Final.Won,a.Final.Won);Assert.AreEqual(b.Final.Bonus,a.Final.Bonus);Assert.AreEqual(100,a.Session.PlayerBank(1));}
        [Test] public void FinalBotPausesBetweenCategoryAndLetterChoices()
        {
            var m=Finished(1);m.Advance(1.59f);Assert.AreEqual(FinalPhase.Category,m.Final.State);
            m.Advance(.02f);Assert.AreEqual(FinalPhase.Letters,m.Final.State);Assert.AreEqual(0,m.Final.SelectedLetters.Length);
            m.Advance(1.59f);Assert.AreEqual(0,m.Final.SelectedLetters.Length);m.Advance(.02f);Assert.AreEqual(1,m.Final.SelectedLetters.Length);
        }
    }
}
