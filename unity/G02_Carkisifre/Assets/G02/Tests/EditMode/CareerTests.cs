using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
namespace G02.Tests
{
    public sealed class CareerTests
    {
        public static MatchController Finished(long human=2400,long ada=1600,long efe=900,bool final=false)
        {
            var pack=PuzzlePack.CreateMatch(17);var match=new MatchController(pack,seed:17,withFinal:final);
            for(int i=0;i<3;i++){match.Session.OpenSolution();match.Session.Submit(match.Session.Puzzle.Answer);if(i<2)match.Human(MatchAction.NextRound);}
            var data=match.Capture();data.round.banks=new[]{human,ada,efe};return MatchController.Restore(data);
        }
        [Test] public void CompletedMatchAndReloadAreIdempotentAndBanksStaySeparate()
        {
            var p=new CareerProgress();var m=Finished();var receipt=p.Complete(m,"2026-11-10");Assert.AreEqual(80,receipt.Award);Assert.AreEqual(1,p.Data.completed);Assert.AreEqual(1,p.Data.wins);Assert.AreEqual(2400,p.Data.bestBank);Assert.AreEqual(1,p.Data.roundsSolved);
            var restored=new CareerProgress(JsonUtility.FromJson<CareerData>(JsonUtility.ToJson(p.Data)));Assert.AreEqual(80,restored.Complete(MatchController.Restore(m.Capture()),"later").Award);Assert.AreEqual(1,restored.Data.completed);Assert.AreEqual(80,restored.Data.xp);Assert.AreEqual(2400,m.Session.PlayerBank(0));
        }
        [Test] public void LossTieAndAbandonedMatchDoNotCountAsWins()
        {
            var p=new CareerProgress();Assert.IsNull(p.Complete(new MatchController(PuzzlePack.CreateMatch(1)),""));Assert.AreEqual(0,p.Data.completed);
            Assert.AreEqual(30,p.Complete(Finished(100,200,50),"").Award);Assert.AreEqual(30,p.Complete(Finished(200,200,50),"").Award);Assert.AreEqual(0,p.Data.wins);Assert.AreEqual(1,p.Data.ties);Assert.AreEqual(2,p.Data.completed);Assert.AreEqual(60,p.Data.xp);
        }
        [Test] public void FinalMustFinishAndBonusChangesXpWithoutChangingMainBank()
        {
            var m=Finished(final:true);var p=new CareerProgress();Assert.IsNull(p.Complete(m,""));Assert.AreEqual(0,p.Data.completed);var f=m.Final;long seq=0;
            Action<FinalAction,char,string> act=(action,letter,text)=>Assert.IsTrue(f.Apply(new FinalCommand{Final=f.Id,Actor=0,Sequence=++seq,Action=action,Letter=letter,Text=text}));
            act(FinalAction.Category,'\0',f.Categories[0]);foreach(char c in "NLKİ")act(FinalAction.ToggleLetter,c,null);act(FinalAction.Reveal,'\0',null);act(FinalAction.Ready,'\0',null);var d=m.Capture().final;string answer=d.candidates.Single(c=>c.id==d.puzzleId).answer;act(FinalAction.Submit,'\0',answer);
            Assert.AreEqual(100,p.Complete(m,"").Award);Assert.AreEqual(1,p.Data.finalsWon);Assert.AreEqual(2400,p.Data.bestBank);Assert.AreEqual(2400,m.Session.PlayerBank(0));Assert.IsTrue((p.BadgeMask&4)!=0);Assert.AreEqual(1,p.Data.completed);
        }
        [Test] public void RoundWinMaskSurvivesSaveAndRestartCreatesNewCareerIdentity()
        {
            var p=PuzzlePack.CreateMatch(7);var m=new MatchController(p);m.Human(MatchAction.OpenSolution);m.Human(MatchAction.Submit,text:m.Session.Puzzle.Answer);Assert.AreEqual(1,m.HumanSolvedRounds);m.Human(MatchAction.NextRound);m=MatchController.Restore(m.Capture());Assert.AreEqual(1,m.HumanSolvedRounds);
            for(int i=0;i<2;i++){m.Session.OpenSolution();m.Session.Submit(m.Session.Puzzle.Answer);if(i==0)m.Human(MatchAction.NextRound);}Guid previous=m.MatchId;Assert.IsTrue(m.Human(MatchAction.RestartMatch));Assert.AreNotEqual(previous,m.MatchId);Assert.AreEqual(0,m.HumanSolvedRounds);
        }
        [Test] public void LevelsAndAchievementsUnlockFromActualResultsOnly()
        {
            var p=new CareerProgress();Assert.AreEqual(0,p.BadgeMask);for(int i=0;i<25;i++)p.Complete(Finished(12400),"");Assert.AreEqual(2000,p.Data.xp);Assert.AreEqual(5,p.Level);Assert.AreEqual(25,p.Data.completed);Assert.IsTrue((p.BadgeMask&1)!=0);Assert.IsTrue((p.BadgeMask&2)!=0);Assert.IsTrue((p.BadgeMask&8)!=0);Assert.IsTrue((p.BadgeMask&16)!=0);Assert.IsTrue((p.BadgeMask&32)!=0);Assert.AreEqual(0,p.BadgeMask&4);Assert.DoesNotThrow(()=>new CareerProgress(p.Data));
        }
        [Test] public void ProfileRejectsMarkupAndBadDataAndCopiesAreIndependent()
        {
            var p=new CareerProgress();Assert.IsTrue(p.Edit(" deniz ışık ",3));Assert.AreEqual("DENİZ IŞIK",p.Data.name);Assert.IsFalse(p.Edit("<b>ad</b>",0));Assert.IsFalse(p.Edit("🙂",0));Assert.IsFalse(p.Edit("A",0));Assert.IsFalse(p.Edit("DENİZ",9));Assert.IsFalse(p.Edit("\uD800",0));var copy=p.Copy();copy.Edit("EFE",1);Assert.AreEqual("DENİZ IŞIK",p.Data.name);copy.Data.xp=80;Assert.Throws<ArgumentException>(()=>new CareerProgress(copy.Data));
        }
        [Test] public void CareerDiskBackupRecoveryProtectsUnrecoverableProfile()
        {
            string dir=Path.Combine(Path.GetTempPath(),"G02-career-"+Guid.NewGuid());Directory.CreateDirectory(dir);string path=Path.Combine(dir,"profile.json");try{var store=new CareerStore(path);var p=store.Read();Assert.IsTrue(store.CanWrite);Assert.AreEqual(0,p.Data.completed);p.Edit("DENİZ",0);store.Write(p);p.Complete(Finished(),"");store.Write(p);Assert.AreEqual(80,new CareerStore(path).Read().Data.xp);File.WriteAllText(path,"broken");var recovery=new CareerStore(path);Assert.AreEqual("DENİZ",recovery.Read().Data.name);Assert.IsTrue(recovery.CanWrite);StringAssert.Contains("yedekten",recovery.Notice);File.WriteAllText(path+".bak","{}");var bad=new CareerStore(path);bad.Read();Assert.IsFalse(bad.CanWrite);Assert.Throws<IOException>(()=>bad.Write(new CareerProgress()));}finally{Directory.Delete(dir,true);}
        }
    }
}
