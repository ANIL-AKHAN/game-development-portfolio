using System;
using System.Collections.Generic;
using NUnit.Framework;
namespace G02.Tests
{
    public sealed class CompetitionTests
    {
        private long sequence;
        private RoundSession New(Func<int> wheel=null){return new RoundSession(new Puzzle("r1","Test","BİR FİNCAN KAHVE"),true,wheel??(()=>1));}
        private bool Send(RoundSession r,MatchAction action,char letter='\0',string text=null,int actor=-1,Puzzle next=null)
        {return r.Apply(new MatchCommand{Actor=actor<0?r.CurrentPlayer:actor,Round=r.RoundId,Turn=r.TurnId,Sequence=++sequence,Action=action,Letter=letter,Text=text,NextPuzzle=next});}
        private void Spin(RoundSession r){Assert.IsTrue(Send(r,MatchAction.Spin));Assert.IsTrue(r.CompleteSpin(r.RoundId,r.PendingSpinToken));}
        [Test]
        public void TwoCompleteSeatCyclesNeverLoseLivesOrLock()
        {
            var r=New();for(int i=0;i<6;i++){Assert.AreEqual(i%3,r.CurrentPlayer);Spin(r);Assert.IsTrue(Send(r,MatchAction.Guess,"LJĞÇŞZ"[i]));}
            Assert.AreEqual(0,r.CurrentPlayer);Assert.AreEqual(3,r.Lives);Assert.AreEqual(Phase.Decision,r.State);
        }
        [Test]
        public void CorrectLettersKeepTurnAndPersonalScore()
        {
            var r=New();Spin(r);Send(r,MatchAction.Guess,'K');Assert.AreEqual(0,r.CurrentPlayer);Assert.AreEqual(200,r.PlayerPoints(0));
            Send(r,MatchAction.Pass);Spin(r);Send(r,MatchAction.Guess,'F');Assert.AreEqual(1,r.CurrentPlayer);Assert.AreEqual(200,r.PlayerPoints(1));Assert.AreEqual(200,r.PlayerPoints(0));
        }
        [Test]
        public void VowelChargeIsOnceAndWrongVowelChangesSeat()
        {
            var r=New(()=>6);Spin(r);Send(r,MatchAction.Guess,'K');Send(r,MatchAction.BuyVowel);Assert.AreEqual(250,r.Points);
            Assert.IsFalse(Send(r,MatchAction.BuyVowel));Send(r,MatchAction.Guess,'Ö');Assert.AreEqual(1,r.CurrentPlayer);Assert.AreEqual(250,r.PlayerPoints(0));Assert.AreEqual(3,r.Lives);
        }
        [TestCase(7)] [TestCase(8)]
        public void BothBankruptcySlicesTransferSeatAndLeaveBank(int slice)
        {
            var q=new Queue<int>(new[]{6,slice});var r=New(()=>q.Dequeue());Spin(r);Send(r,MatchAction.Guess,'K');Spin(r);
            Assert.AreEqual(1,r.CurrentPlayer);Assert.AreEqual(0,r.PlayerPoints(0));Assert.AreEqual(0,r.PlayerBank(0));
        }
        [Test]
        public void WinnerOnlyBanksAndRepeatedResultRejected()
        {
            var r=New();Spin(r);Send(r,MatchAction.Guess,'K');Send(r,MatchAction.Pass);Spin(r);Send(r,MatchAction.Guess,'F');
            Send(r,MatchAction.OpenSolution);Send(r,MatchAction.Submit,text:"bir fincan kahve");
            Assert.AreEqual(Phase.Result,r.State);Assert.AreEqual(1,r.CurrentPlayer);Assert.AreEqual(200,r.PlayerBank(1));Assert.AreEqual(0,r.PlayerBank(0));Assert.AreEqual(0,r.PlayerPoints(0));
            Assert.IsFalse(Send(r,MatchAction.Submit,text:"bir fincan kahve"));Assert.AreEqual(200,r.PlayerBank(1));
        }
        [Test]
        public void WrongActorStaleTurnAndReplayAreRejected()
        {
            var r=New();var stale=new MatchCommand{Actor=0,Round=r.RoundId,Turn=r.TurnId,Sequence=100,Action=MatchAction.Pass};
            Assert.IsFalse(Send(r,MatchAction.Spin,actor:1));Assert.IsTrue(r.Apply(stale));Assert.IsFalse(r.Apply(stale));
            Send(r,MatchAction.Pass);Send(r,MatchAction.Pass);Assert.AreEqual(0,r.CurrentPlayer);
            stale.Sequence=101;Assert.IsFalse(r.Apply(stale));Assert.AreEqual(0,r.CurrentPlayer);
        }
        [Test]
        public void NewRoundRotatesStarterAndStaleSpinCannotModifyIt()
        {
            var r=New();Spin(r);int oldToken=1;Guid old=r.RoundId;Send(r,MatchAction.Guess,'K');Send(r,MatchAction.OpenSolution);Send(r,MatchAction.Submit,text:"bir fincan kahve");
            Send(r,MatchAction.NextRound,actor:0,next:new Puzzle("2","Test","BAR"));Assert.AreEqual(1,r.CurrentPlayer);Assert.AreEqual(2,r.RoundNumber);Assert.AreEqual(200,r.PlayerBank(0));Assert.AreEqual(0,r.Points);
            Assert.IsFalse(r.CompleteSpin(old,oldToken));
        }
        [Test]
        public void ThreeRoundsFinishMatchAndRestartClearsBanks()
        {
            var r=New();for(int i=0;i<3;i++){
                Assert.AreEqual(i,r.CurrentPlayer);Spin(r);Send(r,MatchAction.Guess,'K');Send(r,MatchAction.OpenSolution);Send(r,MatchAction.Submit,text:"bir fincan kahve");
                if(i<2)Assert.IsTrue(Send(r,MatchAction.NextRound,actor:0,next:new Puzzle("r"+i,"Test","BİR FİNCAN KAHVE")));
            }
            Assert.IsTrue(r.MatchComplete);for(int i=0;i<3;i++)Assert.AreEqual(200,r.PlayerBank(i));
            Assert.IsFalse(Send(r,MatchAction.NextRound,actor:0,next:new Puzzle("4","Test","BAR")));
            Assert.IsTrue(Send(r,MatchAction.RestartMatch,actor:0,next:new Puzzle("fresh","Test","BAR")));Assert.AreEqual(1,r.RoundNumber);Assert.AreEqual(0,r.CurrentPlayer);for(int i=0;i<3;i++)Assert.AreEqual(0,r.PlayerBank(i));
        }
        [Test]
        public void BotDecisionUsesPublicObservationAndCannotKnowUnrevealedAnswer()
        {
            var a=new BotAgent(42);var b=new BotAgent(42);
            var view=new BotObservation(Guid.NewGuid(),1,1,Phase.Decision,"___ ______ _____","",0,true,false);
            var ca=a.Decide(view);var cb=b.Decide(view);Assert.AreEqual(ca.Action,cb.Action);Assert.AreEqual(MatchAction.Spin,ca.Action);Assert.IsNull(ca.Text);
            var near=new BotObservation(view.Round,1,1,Phase.Decision,"BİR FİNCAN KAHV_","",200,true,false);Assert.AreEqual(MatchAction.OpenSolution,a.Decide(near).Action);
        }
        [Test]
        public void BotOnlyMatchReachesResultWithoutHiddenAnswerCommands()
        {
            var wheel=new Random(99);var r=New(()=>wheel.Next(Wheel.Count));var bots=new[]{new BotAgent(1),new BotAgent(2),new BotAgent(3)};
            for(int i=0;i<500&&r.State!=Phase.Result;i++){
                if(r.State==Phase.Spinning)Assert.IsTrue(r.CompleteSpin(r.RoundId,r.PendingSpinToken));
                else Assert.IsTrue(r.Apply(bots[r.CurrentPlayer].Decide(r.Observe())),"Rejected step "+i+" in "+r.State);
            }Assert.AreEqual(Phase.Result,r.State);Assert.AreEqual(r.Award,r.PlayerBank(r.CurrentPlayer));
        }
    }
}
