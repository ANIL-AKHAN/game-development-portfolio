using System;
using NUnit.Framework;

namespace G02.Tests
{
    public sealed class MatchControllerTests
    {
        private MatchController Create(){var p=new Puzzle("controller","Test","BAR");return new MatchController(new[]{p},new RoundSession(p,true,()=>0));}
        [Test] public void PausePreservesSpinAndStopRejectsFurtherWork()
        {
            var m=Create();Assert.IsTrue(m.Human(MatchAction.Spin));m.Advance(1.2f);int token=m.Session.PendingSpinToken;
            m.SetPaused(true);m.Advance(99);Assert.AreEqual(.5f,m.SpinProgress,.001);Assert.AreEqual(token,m.Session.PendingSpinToken);
            Assert.IsFalse(m.Human(MatchAction.Guess,'B'));m.SetPaused(false);m.Advance(1.21f);Assert.AreEqual(Phase.Consonant,m.Session.State);
            m.Stop();int version=m.Version;m.Advance(99);Assert.IsFalse(m.Human(MatchAction.Guess,'B'));Assert.AreEqual(version,m.Version);
            var fresh=Create();Assert.AreNotEqual(m.Session.RoundId,fresh.Session.RoundId);Assert.AreEqual(0,fresh.Session.PlayerBank(0));
        }
        [Test] public void BotWaitDoesNotElapseWhilePaused()
        {
            var m=Create();m.BotDelay=1;m.Human(MatchAction.Pass);m.Advance(.4f);m.SetPaused(true);m.Advance(200);
            m.SetPaused(false);m.Advance(.59f);Assert.AreEqual(Phase.Decision,m.Session.State);m.Advance(.02f);Assert.AreEqual(Phase.Spinning,m.Session.State);
        }
        [TestCase(30)] [TestCase(60)] [TestCase(120)] public void SpinCompletesByElapsedTimeAtDifferentFrameRates(int fps)
        {
            var m=Create();m.Human(MatchAction.Spin);
            for(int i=0;i<(int)Math.Ceiling(2.4*fps)+2;i++)m.Advance(1f/fps);
            Assert.AreEqual(Phase.Consonant,m.Session.State);Assert.AreEqual(0,m.Session.Slice);Assert.AreEqual(0,m.Session.PendingSpinToken);
        }
        [Test] public void StableRankingHandlesBotWinnerAndTies()
        {
            var m=Create();long sequence=100;
            for(int i=0;i<3;i++){
                if(i==1){m.Apply(new MatchCommand{Actor=1,Round=m.Session.RoundId,Turn=m.Session.TurnId,Sequence=++sequence,Action=MatchAction.Spin});m.Advance(GamePacing.SpinSeconds+.01f);
                    m.Apply(new MatchCommand{Actor=1,Round=m.Session.RoundId,Turn=m.Session.TurnId,Sequence=++sequence,Action=MatchAction.Guess,Letter='B'});}
                m.Apply(new MatchCommand{Actor=i,Round=m.Session.RoundId,Turn=m.Session.TurnId,Sequence=++sequence,Action=MatchAction.OpenSolution});
                m.Apply(new MatchCommand{Actor=i,Round=m.Session.RoundId,Turn=m.Session.TurnId,Sequence=++sequence,Action=MatchAction.Submit,Text="BAR"});
                if(i<2)Assert.IsTrue(m.Human(MatchAction.NextRound));
            }
            Assert.IsTrue(m.Session.MatchComplete);CollectionAssert.AreEqual(new[]{1,0,2},m.Ranking());Assert.AreEqual("ADA KAZANDI!",m.WinnerText());
            Assert.AreEqual(2,m.RankOf(0));Assert.AreEqual(2,m.RankOf(2));Assert.IsTrue(m.Human(MatchAction.RestartMatch));
            Assert.AreEqual(0,m.Session.PlayerBank(1));Assert.IsTrue(m.WinnerText().StartsWith("BERABERE"));
        }
        [Test] public void SlowerDefaultsKeepWheelAndBotFromActingEarly()
        {
            var m=Create();m.Human(MatchAction.Spin);m.Advance(2.39f);
            Assert.AreEqual(Phase.Spinning,m.Session.State);Assert.IsFalse(m.Human(MatchAction.Guess,'B'));
            m.Advance(.02f);Assert.AreEqual(Phase.Consonant,m.Session.State);m.Human(MatchAction.Guess,'B');m.Human(MatchAction.Pass);
            m.Advance(1.59f);Assert.AreEqual(Phase.Decision,m.Session.State);m.Advance(.02f);Assert.AreEqual(Phase.Spinning,m.Session.State);
        }
    }
}
