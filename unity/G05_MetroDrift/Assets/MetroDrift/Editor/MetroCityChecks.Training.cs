// Independent P3 acceptance. Root owns Play Mode invocation after runtime integration.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift.Editor
{
    public static partial class MetroCityChecks
    {
        sealed class TrainingSnapshot
        {
            readonly string json, files, legacy;
            readonly long ticket;
            public TrainingSnapshot(MetroProductSession product,string directory)
            { json=product.Profile.ToJson(); files=TrainingFiles(directory);ticket=TrainingTicket(product);legacy=PlayerPrefs.GetString("MetroDrift.Unity.v1",null); }
            public void Verify(MetroGame game,string directory,string stage)
            {
                Require(!game.QaMode,"P3 isolation was hidden by QaMode at "+stage);
                Require(game.Product.Profile.ToJson()==json&&TrainingFiles(directory)==files&&TrainingTicket(game.Product)==ticket&&
                    PlayerPrefs.GetString("MetroDrift.Unity.v1",null)==legacy,
                    "P3 training mutated complete profile/file SHA/ticket/legacy preferences at "+stage);
            }
        }
        static string TrainingFiles(string directory)
        {
            using(var hash=SHA256.Create())
                return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(path=>path,StringComparer.Ordinal)
                    .Select(path=>Path.GetRelativePath(directory,path)+":"+Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)))));
        }
        static long TrainingTicket(MetroProductSession product)
        { return (long)typeof(MetroProductSession).GetField("ticket",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(product); }
        static void TrainingSwipe(MetroGame game,int x,int y)
        {
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(MetroGame).GetField("pointerStart",flags).SetValue(game,point);
            typeof(MetroGame).GetField("consumed",flags).SetValue(game,false);
            game.SendMessage("Swipe",point+new Vector2(x,y)*Mathf.Max(100,Screen.width*.2f),SendMessageOptions.RequireReceiver);
        }
        sealed class TrainingInput
        {
            bool firstJump,wallJump,lastJump,holdStarted,holdReleased;
            float holdGameTime,holdClock;
            readonly Vector2 point=new Vector2(Screen.width*.5f,Screen.height*.4f);
            public void Drive(MetroGame game,int lesson,bool skipManual=false)
            {
                var run=game.Run;
                int lane=lesson==3||lesson==5?1:0;
                if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target!=lane)TrainingSwipe(game,lane>run.Target?1:-1,0);
                if(lesson==0&&!firstJump&&run.Distance>=34){TrainingSwipe(game,0,1);firstJump=true;}
                if((lesson==1||lesson==5)&&run.Ducks==0&&run.Distance>=(lesson==1?29:25))TrainingSwipe(game,0,-1);
                if((lesson==2||lesson==4)&&!firstJump&&run.Distance>=27.2f){TrainingSwipe(game,0,1);firstJump=true;}
                if(lesson==3&&!wallJump&&run.Distance>=30.2f){TrainingSwipe(game,0,1);wallJump=true;}
                if(lesson==5&&!wallJump&&run.Distance>=33.8f){TrainingSwipe(game,0,1);wallJump=true;}
                if((lesson==4||lesson==5)&&!skipManual)
                {
                    if(!holdStarted&&run.ManualAvailable)
                    {holdStarted=true;holdGameTime=run.Time;holdClock=1000+run.Time;game.HoldManualBegin(point,false,holdClock);}
                    if(holdStarted&&!holdReleased)
                    {
                        game.HoldManualUpdate(point,holdClock+run.Time-holdGameTime);
                        if(run.Manualing&&run.CurrentManualDistance>=3.3f){game.HoldManualEnd();holdReleased=true;}
                    }
                }
                if(lesson==5&&!lastJump&&run.Distance>=72){TrainingSwipe(game,0,1);lastJump=true;}
            }
        }
        static void TrainingStep(MetroGame game,int hz)
        {
            game.Advance(1f/hz); game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            var ghost=game.GetComponent<MetroGhostController>();var highlights=game.GetComponent<MetroRunHighlights>();
            Require(!ghost||ghost.Recording==null&&ghost.Reference==null&&(!ghost.LiveView||!ghost.LiveView.gameObject.activeInHierarchy),
                "P3 training retained ghost recording/reference/render state");
            Require(!highlights||highlights.RecentCount==0&&highlights.ClipCount==0&&!highlights.Available,
                "P3 training recorded or retained a replay clip");
        }
        static void TrainingFinish(MetroGame game,int lesson,int hz,bool success=true,bool skipManual=false)
        {
            var driver=new TrainingInput();int guard=hz*16;
            while(game.Run.Phase!=RunPhase.Result&&guard-->0){driver.Drive(game,lesson,skipManual);TrainingStep(game,hz);}
            Require(guard>0&&game.Run.Mode==MetroMode.Training&&game.Run.Paid&&game.Product.TrainingSummary!=null,
                "P3 real lesson did not reach local settled result lesson="+lesson+" hz="+hz+" reason="+game.Run.Reason);
            Require(game.Product.TrainingSucceeded==success&&MetroTrainingCatalog.Succeeded(game.Run,lesson)==success,
                "P3 lesson success disagrees with genuine committed skill lesson="+lesson+" hz="+hz+" reason="+game.Run.Reason+
                " grind="+game.Run.CleanGrindLandings+" wall="+game.Run.CleanWallRideLandings+" manual="+game.Run.CleanManuals);
            game.SendMessage("UpdateUI");
            Require(game.Product.TrainingResultScreen.activeInHierarchy&&!game.Product.ResultScreen.activeInHierarchy,
                "P3 lesson incorrectly entered financial result screen");
        }
        static void TrainingScene(MetroGame game)
        {
            bool oldQa=game.QaMode;var product=game.Product;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P3-"+Guid.NewGuid().ToString("N"));
            var disk=new MetroProfileStore(directory);var initial=MetroProfileV2.FromJson(null,"{\"wallet\":321,\"best\":77}");
            disk.Save(initial);disk.Save(initial); // Both actual recoverable snapshots exist before acceptance.
            try
            {
                // Settle the initial legacy menu fixture while harness QaMode is still
                // true; this is a real API call, not a forged Paid flag or prefs write.
                game.Run.Abort();game.Advance(0);product.UseTestStore(directory);product.OpenHome();game.QaMode=false;
                var baseline=new TrainingSnapshot(product,directory);
                product.HomeTrainingButton.onClick.Invoke();
                Require(product.TrainingScreen.activeInHierarchy&&product.TrainingLessonButtons.Length==6,"P3 real school entry lacks six lessons");
                CaptureHud(game,"p3-school-menu.png");
                foreach(int hz in new[]{30,60,120})
                for(int lesson=0;lesson<6;lesson++)
                {
                    if(product.CurrentPage!="Training")product.OpenTraining();
                    product.TrainingLessonButtons[lesson].onClick.Invoke();
                    Require(game.Run.Mode==MetroMode.Training&&MetroTrainingCatalog.Index(game.Run.Definition)==lesson&&TrainingTicket(product)==0,
                        "P3 school lesson button did not start isolated requested course");
                    TrainingFinish(game,lesson,hz);baseline.Verify(game,directory,"complete "+lesson+"/"+hz);
                    if(hz==60)CaptureHud(game,"p3-lesson-"+lesson+"-success.png");
                    product.TrainingRetryButton.onClick.Invoke();
                    Require(game.Run.Phase==RunPhase.Running&&game.Run.Distance==0&&game.Run.Jumps==0&&game.Run.CleanManuals==0,
                        "P3 retry did not reset the actual same lesson");
                    game.EndProductRun();baseline.Verify(game,directory,"retry-abort "+lesson+"/"+hz);
                    Require(!product.TrainingSucceeded&&product.TrainingFeedback.Length>0,"P3 abort has no meaningful feedback");
                    product.TrainingSchoolButton.onClick.Invoke();
                    Check(product.TrainingScreen.activeInHierarchy,"P3 real lesson/success/retry/abort/school at "+hz+"Hz lesson="+lesson);
                }
                foreach(int lesson in new[]{0,1})
                {
                    product.StartTraining(lesson);TrainingSwipe(game,1,0);int guard=1800;
                    while(game.Run.Phase!=RunPhase.Result&&guard-->0)TrainingStep(game,120);
                    Check(guard>0&&!product.TrainingSucceeded&&game.Run.HazardClears==0,
                        "P3 lane escape cannot fake a genuine "+(lesson==0?"jump":"duck")+" lesson success");
                    baseline.Verify(game,directory,"lane-escape");product.OpenTraining();
                }
                product.StartTraining(0);int collisionGuard=1800;
                while(game.Run.Phase!=RunPhase.Result&&collisionGuard-->0)TrainingStep(game,120);
                Check(collisionGuard>0&&game.Run.EndReason==MetroEndReason.Collision&&!product.TrainingSucceeded&&product.TrainingFeedback==game.Run.Reason,
                    "P3 genuine missed barrier produces failure and exact actionable collision feedback");
                CaptureHud(game,"p3-lesson-failure.png");baseline.Verify(game,directory,"collision");product.OpenTraining();
                product.StartTraining(5);TrainingFinish(game,5,60,false,true);
                Check(game.Run.CleanWallRideLandings>0&&game.Run.CleanManuals==0&&!product.TrainingSucceeded,
                    "P3 chain completion rejects skipping the manual even after actual wall and hazard clears");
                baseline.Verify(game,directory,"chain-skip");product.OpenTraining();
                TrainingCancellation(game,baseline,directory);
                TrainingGuards(game,baseline,directory);
                product.OpenTraining();TrainingLayout(game);product.TrainingBackButton.onClick.Invoke();
                Check(product.HomeScreen.activeInHierarchy&&!product.TrainingScreen.activeInHierarchy,
                    "P3 real school-back button restores home without starting a paid run");
                baseline.Verify(game,directory,"home");
                Check(true,"P3 QaMode=false all18real lessons/retries/failures preserve full profile JSON, primary/backup/all file SHA, ticket, daily, mission, wardrobe, ghost and legacy state");
                DailyTrainingDenial(game);
                RecoveredReservationTraining(game);
                PostTrainingProgression(game);
            }
            finally{game.QaMode=oldQa;product.RestoreDefaultStore();game.StartRun();}
        }
        static void TrainingCancellation(MetroGame game,TrainingSnapshot baseline,string directory)
        {
            foreach(string reason in new[]{"pointer","pause","focus","swipe"})
            {
                game.Product.OpenTraining();Require(game.Product.StartTraining(4),"P3 cancel lesson could not start");
                var driver=new TrainingInput();int guard=1600;
                while(!game.Run.Manualing&&game.Run.Phase==RunPhase.Running&&guard-->0){driver.Drive(game,4);TrainingStep(game,120);}
                Require(guard>0&&game.Run.Manualing,"P3 cancellation fixture did not reach genuine manual");
                while(game.Run.CurrentManualDistance<3.2f&&game.Run.Phase==RunPhase.Running&&guard-->0)TrainingStep(game,120);
                if(reason=="pointer")game.HoldManualEnd(true);
                else if(reason=="pause")game.Pause();
                else if(reason=="focus")game.SendMessage("OnApplicationFocus",false,SendMessageOptions.RequireReceiver);
                else
                {
                    var point=new Vector2(Screen.width*.5f,Screen.height*.4f);
                    game.HoldManualUpdate(point+Vector2.right*Screen.width*.25f,2000);
                }
                Require(!game.Run.Manualing&&game.Run.CleanManuals==0&&game.Run.ManualBonusScore==0,
                    "P3 qualified manual cancellation awarded score: "+reason);
                if(game.Run.Phase==RunPhase.Paused)
                {
                    float time=game.Run.Time,distance=game.Run.Distance;for(int i=0;i<60;i++)TrainingStep(game,120);
                    Require(game.Run.Time==time&&game.Run.Distance==distance,"P3 paused lesson simulation advanced");
                    game.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);game.actionButton.onClick.Invoke();
                    for(int i=0;i<365;i++)TrainingStep(game,120);
                }
                game.EndProductRun();baseline.Verify(game,directory,"cancel-"+reason);
                Check(!game.Product.TrainingSucceeded,"P3 actual "+reason+" cancellation and pause/resume cannot pay/finish manual lesson");
            }
        }
        static void TrainingGuards(MetroGame game,TrainingSnapshot baseline,string directory)
        {
            var product=game.Product;
            foreach(var mode in new[]{MetroMode.Training,(MetroMode)999})
            {
                var summary=new MetroRunSummary{RunId="attack-run",DefinitionId="attack",Mode=mode,EndReason=MetroEndReason.Completed,
                    Won=true,Distance=100,ActiveTime=10,Score=999,Chips=999};
                var clone=MetroProfileV2.FromJson(product.Profile.ToJson(),null);long ticket=clone.BeginRun(summary.RunId);string before=clone.ToJson();
                Require(!clone.Settle(summary,ticket).Applied&&clone.ToJson()==before,"P3 profile settlement accepted untrusted mode "+mode);
                bool rejected=false;try{product.Complete(summary);}catch(ArgumentException){rejected=true;}catch(InvalidOperationException){rejected=true;}
                Require(rejected,"P3 Product.Complete accepted untrusted mode "+mode);baseline.Verify(game,directory,"Complete-guard");
                var definition=new MetroRunDefinition("attack","attack",mode,-1,0,100,0,Array.Empty<RouteItem>(),Array.Empty<float>());
                rejected=false;try{product.IssueDefinitionTicket(summary.RunId,definition,DateTime.UtcNow);}catch(ArgumentException){rejected=true;}catch(InvalidOperationException){rejected=true;}
                Require(rejected,"P3 ticket boundary accepted untrusted mode "+mode);baseline.Verify(game,directory,"ticket-guard");
                rejected=false;try{game.StartProductRun(definition);}catch(ArgumentException){rejected=true;}catch(InvalidOperationException){rejected=true;}
                Require(rejected,"P3 normal paid start accepted training/unknown mode "+mode);baseline.Verify(game,directory,"start-guard");
                Check(true,"P3 profile/product/ticket/paid-start reject "+mode+" before any persistent mutation");
            }
        }
        static void DailyTrainingDenial(MetroGame game)
        {
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P3-Daily-"+Guid.NewGuid().ToString("N"));
            game.Product.UseTestStore(directory,"{\"wallet\":91,\"best\":11}");game.Product.OpenHome();
            game.Product.StartDaily(new DateTime(2026,11,27,12,0,0,DateTimeKind.Utc));
            Require(game.Run.Mode==MetroMode.Daily&&game.Run.Phase==RunPhase.Running&&TrainingTicket(game.Product)>0,"P3 daily reservation fixture failed");
            var baseline=new TrainingSnapshot(game.Product,directory);string id=game.Run.Id;
            game.Product.OpenTraining();
            Require(!game.StartTrainingRun(0)&&!game.Product.StartTraining(0)&&game.Run.Id==id&&game.Run.Mode==MetroMode.Daily,
                "P3 school stole an active daily run/ticket");baseline.Verify(game,directory,"active-daily-denied");
            Check(true,"P3 actual active daily reservation rejects school entry without changing attempts, reservation, ticket, files or run");
            game.EndProductRun();
        }
        static void TrainingLayout(MetroGame game)
        {
            var root=(RectTransform)game.Product.ProductRoot.transform;
            Vector2 min=root.anchorMin,max=root.anchorMax,size=root.sizeDelta,position=root.anchoredPosition;
            try
            {
                // Reproduce production CanvasScaler logical dimensions; not physical-device safe-area acceptance.
                foreach(var logical in new[]{new Vector2(844f*320/568,844),new Vector2(390,390f*900/320)})
                {
                    root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);root.anchoredPosition=Vector2.zero;root.sizeDelta=logical;
                    game.Product.Render();Canvas.ForceUpdateCanvases();
                    var screen=(RectTransform)game.Product.TrainingScreen.transform;Bounds previous=default;bool first=true;
                    foreach(var button in game.Product.TrainingLessonButtons)
                    {
                        var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(screen,button.transform);
                        Require(bounds.min.y>=screen.rect.yMin+8&&bounds.max.y<=screen.rect.yMax-8&&bounds.min.x>=screen.rect.xMin&&bounds.max.x<=screen.rect.xMax&&
                            bounds.size.y>=48,"P3 school lesson target clipped/too small in logical layout "+logical);
                        if(!first)Require(previous.min.y-bounds.max.y>=4,"P3 school lesson targets overlap or have no gap");
                        previous=bounds;first=false;
                    }
                    Check(true,"P3 school six logical48-unit targets fit short/tall CanvasScaler dimensions "+logical+"; physical thumb/safe-area remains separate");
                }
            }
            finally{root.anchorMin=min;root.anchorMax=max;root.sizeDelta=size;root.anchoredPosition=position;Canvas.ForceUpdateCanvases();}
        }
        static void RecoveredReservationTraining(MetroGame game)
        {
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P3-Recovered-"+Guid.NewGuid().ToString("N"));
            var profile=MetroProfileV2.FromJson(null,"{\"wallet\":51,\"best\":11}");
            int day=MetroDailyRoute.DayKey(new DateTime(2026,11,27,12,0,0,DateTimeKind.Utc));
            profile.ReserveDaily(MetroDailyRoute.Create(game.route,day),"crashed-daily-ticket",day);
            var store=new MetroProfileStore(directory);store.Save(profile);store.Save(profile);
            game.Product.UseTestStore(directory);game.Product.OpenHome();
            Require(game.Product.Profile.DailyReservedTicket>0&&TrainingTicket(game.Product)==0&&game.Product.CanStartTraining,
                "P3 recovered reservation without a live session incorrectly locks school");
            var baseline=new TrainingSnapshot(game.Product,directory);
            Require(game.Product.StartTraining(0),"P3 recovered profile could not enter free training");
            TrainingFinish(game,0,60);baseline.Verify(game,directory,"recovered-reservation-training");
            Check(true,"P3 cold recovered daily reservation permits training while preserving exact old attempts, issued/settled IDs, reservation, profile JSON and file SHA");
        }
        static void PostTrainingProgression(MetroGame game)
        {
            // This is a separate normal transaction window. Mission claims and
            // cosmetic purchases MUST persist; only the intervening school is inert.
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P3-MenuReturn-"+Guid.NewGuid().ToString("N"));
            var product=game.Product;
            product.UseTestStore(directory,"{\"wallet\":5000,\"best\":11}");product.OpenHome();
            game.StartProductRun(MetroProductCatalog.Endless(game.route,42));int guard=6000,cards=0;
            while(game.Run.Distance<620&&game.Run.Phase!=RunPhase.Result&&guard-->0)
            {
                if(game.Run.Phase==RunPhase.PowerChoice){game.powerButtons[cards%2].onClick.Invoke();cards++;}
                var run=game.Run;
                int pattern=MetroChunkCatalog.PatternAt(run.Definition.Seed,(long)(run.Distance/MetroChunkCatalog.Length),run.Definition.RouteRevision);
                int lane=MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(run.Distance%MetroChunkCatalog.Length);
                if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target!=lane)run.Move(lane>run.Target?1:-1);
                foreach(var item in run.Items)
                {
                    if(item.lane!=lane)continue;float ahead=item.z-run.Distance;
                    if((item.kind==ItemKind.Tunnel||item.kind==ItemKind.Overhead)&&ahead<=3&&ahead>2)run.Duck();
                    if((item.kind==ItemKind.Barrier||item.kind==ItemKind.LuggageCart)&&ahead<=4&&ahead>1)run.Jump();
                }
                game.Advance(1f/60);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            }
            Require(guard>0&&game.Run.Phase==RunPhase.Running&&game.Run.Distance>=620,
                "P3 menu-return fixture did not earn real620m mission: "+game.Run.Reason);
            game.EndProductRun();
            int slot=product.Profile.ActiveMissions.FindIndex(mission=>MetroMissions.Template(mission.TemplateId).Metric==MetroMissionMetric.Distance&&
                mission.Progress>=MetroMissions.Template(mission.TemplateId).Target);
            Require(slot>=0,"P3 actual settled620m did not complete distance mission");
            var baseline=new TrainingSnapshot(product,directory);
            Require(product.StartTraining(0),"P3 menu-return school fixture could not start");
            TrainingFinish(game,0,60);baseline.Verify(game,directory,"school-between-normal-transactions");
            product.TrainingSchoolButton.onClick.Invoke();product.TrainingBackButton.onClick.Invoke();
            product.HomeMissionsButton.onClick.Invoke();
            Require(game.Run.Mode==MetroMode.Training&&game.Run.Phase==RunPhase.Result&&
                product.MissionScreen.activeInHierarchy&&product.MissionClaimButtons[slot].interactable,
                "P3 leaving school did not show the genuinely completed mission claim");
            var completed=product.Profile.ActiveMissions[slot];long oldId=completed.InstanceId;
            int before=product.Profile.Wallet,reward=MetroMissions.Template(completed.TemplateId).Reward;
            product.MissionClaimButtons[slot].onClick.Invoke();
            var replacement=product.Profile.ActiveMissions[slot];var replacementTemplate=MetroMissions.Template(replacement.TemplateId);
            Check(replacement.InstanceId!=oldId&&product.Profile.Wallet==before+reward&&
                !product.MissionClaimButtons[slot].interactable&&product.MissionTitles[slot].text==replacementTemplate.Title&&
                product.MissionProgressLabels[slot].text.StartsWith("0 /",StringComparison.Ordinal)&&
                !product.MissionClaimButtons[slot].GetComponentInChildren<Text>().text.StartsWith("AL",StringComparison.Ordinal),
                "P3 after school actual mission claim persists one reward and immediately refreshes replacement title/progress/disabled claim text");
            Require(!product.ClaimMissionFromUI(slot,oldId)&&product.Profile.Wallet==before+reward,
                "P3 post-school stale mission callback paid twice");
            CaptureHud(game,"p3-after-school-mission-claimed.png");
            product.MissionBackButton.onClick.Invoke();product.HomeGarageButton.onClick.Invoke();
            string board=MetroBoardCatalog.Id(1);int wallet=product.Profile.Wallet,price=MetroBoardCatalog.Price(board);
            Require(game.Run.Mode==MetroMode.Training&&game.Run.Phase==RunPhase.Result&&
                product.GarageScreen.activeInHierarchy&&product.GarageButtons[1].interactable&&
                product.GarageButtons[1].GetComponentInChildren<Text>().text.Contains("SATIN AL"),
                "P3 after school unowned normal cosmetic has no actionable purchase label");
            product.GarageButtons[1].onClick.Invoke();
            Check(product.Profile.OwnedBoards.Contains(board)&&product.Profile.Wallet==wallet-price&&
                product.GarageButtons[1].interactable&&product.GarageButtons[1].GetComponentInChildren<Text>().text=="KUŞAN"&&
                product.GarageWalletLabel.text.Contains(product.Profile.Wallet.ToString()),
                "P3 after school normal cosmetic purchase immediately refreshes owned/equip action and wallet label");
            product.GarageButtons[1].onClick.Invoke();
            Check(product.Profile.EquippedBoardId==board&&product.Profile.Wallet==wallet-price&&
                !product.GarageButtons[1].interactable&&product.GarageButtons[1].GetComponentInChildren<Text>().text=="KUŞANILDI",
                "P3 after school equip refreshes equipped/disabled state and does not charge twice");
            CaptureHud(game,"p3-after-school-garage-equipped.png");
            Require(new MetroProfileStore(directory).Load().ToJson()==product.Profile.ToJson(),
                "P3 expected normal mission/garage transactions did not survive disk reload");
            product.GarageBackButton.onClick.Invoke();
        }
    }
}
