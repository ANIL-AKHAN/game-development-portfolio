using System;
using System.IO;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
namespace G02.Tests
{
    public sealed class ExpansionTests
    {
        private static MatchController Match(){var p=PuzzlePack.CreateMatch(37);return new MatchController(p,new RoundSession(p[0],true,()=>0),37,true);}
        private static MatchController Reload(MatchController m){return MatchController.Restore(JsonUtility.FromJson<MatchData>(JsonUtility.ToJson(m.Capture())));}
        [Test] public void SaveSpinKeepsTokenProgressAndRejectsDuplicateCompletion()
        {
            var m=Match();m.Human(MatchAction.Spin);m.Advance(.9f);var r=Reload(m);Assert.AreEqual(m.Session.RoundId,r.Session.RoundId);Assert.AreEqual(m.SpinProgress,r.SpinProgress);r.Advance(1.6f);Assert.AreEqual(Phase.Consonant,r.Session.State);Assert.IsFalse(r.Session.CompleteSpin(r.Session.RoundId,r.Session.PendingSpinToken));Assert.IsTrue(r.Human(MatchAction.Guess,'B'));
        }
        [Test] public void SaveAfterWinDoesNotAwardAgainAndNextRoundStillWorks()
        {
            var m=Match();m.Human(MatchAction.Spin);m.Advance(3);char letter='B';foreach(char c in m.Session.Puzzle.Answer)if(Turkish.IsLetter(c)&&!Turkish.IsVowel(c)){letter=c;break;}m.Human(MatchAction.Guess,letter);m.Human(MatchAction.OpenSolution);m.Human(MatchAction.Submit,text:m.Session.Puzzle.Answer);
            var r=Reload(m);Assert.Greater(r.Session.PlayerBank(0),0);Assert.AreEqual(m.Session.PlayerBank(0),r.Session.PlayerBank(0));Assert.IsFalse(r.Human(MatchAction.Submit,text:r.Session.Puzzle.Answer));Assert.IsTrue(r.Human(MatchAction.NextRound));Assert.AreEqual(2,r.Session.RoundNumber);Assert.AreEqual(m.Session.PlayerBank(0),r.Session.PlayerBank(0));
        }
        [Test] public void SaveBotRandomStateProducesSameNextChoices()
        {
            var m=new MatchController(PuzzlePack.CreateMatch(37),seed:37);m.Human(MatchAction.Pass);var r=Reload(m);for(int i=0;i<200;i++){m.Advance(.1f);r.Advance(.1f);Assert.AreEqual(m.Session.Board,r.Session.Board);Assert.AreEqual(m.Session.State,r.Session.State);Assert.AreEqual(m.Session.CurrentPlayer,r.Session.CurrentPlayer);if(m.Session.State==Phase.Spinning)Assert.AreEqual(m.Session.Slice,r.Session.Slice);}
        }
        [Test] public void SaveVowelPaymentAndSolutionStateArePreserved()
        {
            var p=new Puzzle("save-vowel","Test","BANANA");var m=new MatchController(new[]{p},new RoundSession(p,true,()=>6));Assert.IsTrue(m.Human(MatchAction.Spin));m.Advance(3);Assert.IsTrue(m.Human(MatchAction.Guess,'N'));Assert.AreEqual(1000,m.Session.Points);
            Assert.IsTrue(m.Human(MatchAction.BuyVowel));var r=Reload(m);Assert.AreEqual(Phase.Vowel,r.Session.State);Assert.AreEqual(750,r.Session.Points);Assert.IsFalse(r.Human(MatchAction.BuyVowel));Assert.IsTrue(r.Human(MatchAction.Guess,'A'));Assert.AreEqual(750,r.Session.Points);
            Assert.IsTrue(r.Human(MatchAction.OpenSolution));Assert.AreEqual(Phase.Solution,Reload(r).Session.State);
        }
        [Test] public void FinalTimerLettersIdAndBonusSurviveReload()
        {
            var m=Match();for(int i=0;i<3;i++){m.Session.OpenSolution();m.Session.Submit(m.Session.Puzzle.Answer);if(i<2)m.Human(MatchAction.NextRound);}
            // All zero banks tie; make an isolated full save with a legitimate finalist fixture.
            var data=m.Capture();data.round.banks[0]=100;var r=MatchController.Restore(data);r.PrepareFinal();Assert.NotNull(r.Final);
            var f=r.Final;long seq=0;Func<FinalAction,char,string,bool> apply=(a,c,t)=>f.Apply(new FinalCommand{Final=f.Id,Actor=0,Sequence=++seq,Action=a,Letter=c,Text=t});
            apply(FinalAction.Category,'\0',f.Categories[0]);foreach(char c in "NLKİ")Assert.IsTrue(apply(FinalAction.ToggleLetter,c,null));Assert.IsTrue(apply(FinalAction.Reveal,'\0',null));Assert.IsTrue(apply(FinalAction.Ready,'\0',null));f.Advance(7.25f);
            var restored=Reload(r);Assert.AreEqual(f.Id,restored.Final.Id);Assert.AreEqual(f.SelectedLetters,restored.Final.SelectedLetters);Assert.AreEqual(f.Remaining,restored.Final.Remaining);restored.SetPaused(true);restored.Advance(50);Assert.AreEqual(f.Remaining,restored.Final.Remaining);restored.SetPaused(false);restored.Advance(30);Assert.AreEqual(FinalPhase.Result,restored.Final.State);Assert.AreEqual(100,restored.Session.PlayerBank(0));
        }
        [Test] public void DiskSaveRecoversBackupAndRejectsCorruptAndFutureSchema()
        {
            string dir=Path.Combine(Path.GetTempPath(),"G02-save-"+Guid.NewGuid());Directory.CreateDirectory(dir);string path=Path.Combine(dir,"test.json");try{var store=new MatchStore(path);var m=Match();store.Write(new SavedGame{match=m.Capture(),mainDraft="İstanbul"});m.Human(MatchAction.Spin);store.Write(new SavedGame{match=m.Capture()});File.WriteAllText(path,"broken");var saved=store.Read();Assert.NotNull(saved);Assert.AreEqual("İstanbul",saved.mainDraft);StringAssert.Contains("Yedek",store.Notice);File.WriteAllText(path+".bak","{}");Assert.IsNull(store.Read());var data=m.Capture();data.schema=99;Assert.Throws<ArgumentException>(()=>MatchController.Restore(data));}finally{Directory.Delete(dir,true);}
        }
        [Test] public void AllBotLevelsUseOnlyLegalPublicLetters()
        {
            foreach(BotDifficulty level in Enum.GetValues(typeof(BotDifficulty))){var b=new BotAgent(7){Difficulty=level};foreach(Phase phase in new[]{Phase.Consonant,Phase.Vowel,Phase.Joker})for(int i=0;i<100;i++){var cmd=b.Decide(new BotObservation(Guid.NewGuid(),1,1,phase,"___ ____","ABÇ",100,false,false));Assert.Less("ABÇ".IndexOf(cmd.Letter),0);Assert.IsTrue(Turkish.IsLetter(cmd.Letter));if(phase!=Phase.Joker)Assert.AreEqual(phase==Phase.Vowel,Turkish.IsVowel(cmd.Letter));}}
        }
        private static RoomState Wait(FriendRoomServer server,FriendRoomClient client,Func<RoomState,bool> predicate)
        {
            var stop=DateTime.UtcNow.AddSeconds(4);RoomState state;while(DateTime.UtcNow<stop){server.Tick(.02f);while(client.States.TryDequeue(out state))if(predicate(state))return state;Thread.Sleep(5);}Assert.Fail("Oda yanıtı zaman aşımı: "+client.Error);return null;
        }
        [Test] public void LobbyGuestDepartureReleasesSeatAndDoesNotPauseNewMatch()
        {
            using (var server = new FriendRoomServer(0, true))
            using (var host = new FriendRoomClient())
            {
                host.Connect("127.0.0.1", server.Port, server.Code);
                Wait(server, host, state => state.seat == 0 && state.token != null);
                for (int guestNumber = 0; guestNumber < 2; guestNumber++)
                {
                    using (var guest = new FriendRoomClient())
                    {
                        guest.Connect("127.0.0.1", server.Port, server.Code);
                        var joined = Wait(server, guest, state => state.token != null);
                        Assert.AreEqual(1, joined.seat);
                        Wait(server, host, state => state.occupied == 2);
                    }
                    Wait(server, host, state => state.occupied == 1);
                }
                host.Send(new RoomRequest { start = true });
                Wait(server, host, state => state.playing);
                Assert.IsFalse(server.Authority.HumanSeats[1]);
                Assert.IsFalse(server.Authority.Paused);
            }
        }
        [Test] public void TwoRealTcpClientsPlayRejectSpoofAndReconnectWithoutAnswerLeak()
        {
            using(var server=new FriendRoomServer(0,true))using(var a=new FriendRoomClient())using(var b=new FriendRoomClient()){
                a.Connect("127.0.0.1",server.Port,server.Code);var first=Wait(server,a,s=>s.seat==0&&s.token!=null);b.Connect("127.0.0.1",server.Port,server.Code);var second=Wait(server,b,s=>s.seat==1);a.Send(new RoomRequest{start=true});var state=Wait(server,a,s=>s.playing);Assert.AreEqual(0,state.actor);StringAssert.DoesNotContain("answer",JsonUtility.ToJson(state).ToLowerInvariant());Assert.AreNotEqual(server.Authority.Session.Puzzle.Answer,state.board);
                b.Send(new RoomRequest{round=state.round,turn=state.turn,sequence=1,action=(int)MatchAction.Spin});Wait(server,b,s=>s.playing&&!s.accepted);Assert.AreEqual(Phase.Decision,server.Authority.Session.State);
                a.Send(new RoomRequest{round=state.round,turn=state.turn,sequence=1,action=(int)MatchAction.Pass});var turn=Wait(server,b,s=>s.actor==1);Assert.AreEqual(1,server.Authority.Session.CurrentPlayer);
                b.Send(new RoomRequest{round=turn.round,turn=turn.turn,sequence=2,action=(int)MatchAction.OpenSolution});var solution=Wait(server,b,s=>s.phase==(int)Phase.Solution);
                b.Send(new RoomRequest{round=solution.round,turn=solution.turn,sequence=3,action=(int)MatchAction.Submit,text=server.Authority.Session.Puzzle.Answer});Wait(server,b,s=>s.phase==(int)Phase.Result);Assert.AreEqual(Phase.Result,server.Authority.Session.State);
                a.Send(new RoomRequest{round=solution.round,turn=solution.turn,sequence=5,action=(int)MatchAction.NextRound});Wait(server,a,s=>s.number==2);string token=b.Token;b.Dispose();for(int i=0;i<20;i++){server.Tick(.02f);Thread.Sleep(5);}Assert.IsTrue(server.Authority.Paused);
                using(var reconnect=new FriendRoomClient{Token=token}){reconnect.Connect("127.0.0.1",server.Port,server.Code);var resumed=Wait(server,reconnect,s=>s.seat==1&&s.number==2);server.Tick(.02f);Assert.IsFalse(server.Authority.Paused);Assert.AreEqual(token,resumed.token);}
            }
        }
    }
}
