// OFF-ASSETS P5 Play acceptance draft. Root promotes only after P4 GO/runtime integration.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift.Editor
{
    public static partial class MetroCityChecks
    {
        static MetroRunSummary MasteryModel(string id)=>new MetroRunSummary
        {
            // Explicit persisted UI/model fixture, never reported as gameplay evidence.
            RunId=id,Mode=MetroMode.Endless,DefinitionId="p5-ui-model",EndReason=MetroEndReason.Completed,Won=true,
            Distance=2000,HazardClears=50,CleanManuals=10,GrindDistance=500,PulseBest=10,CleanWallRideLandings=10,
            CleanGrindLandings=10,CleanCity180s=10,CleanBoardslides=10,RoofDistance=200
        };
        static MetroProfileV2 MasteryFixture(int claimedRounds,bool readyNext=true)
        {
            var profile=MetroProfileV2.FromJson(null,"{\"wallet\":5000,\"best\":11}");
            for(int order=0;order<claimedRounds;order++)
            {
                var result=MasteryModel("p5-ui-fixture-"+order);Require(profile.Settle(result,profile.BeginRun(result.RunId)).Applied,"P5 UI model fixture settlement failed");
                foreach(MetroCityBranch branch in Enum.GetValues(typeof(MetroCityBranch)))
                    Require(profile.ClaimCityContract(MetroMasteryContracts.At(branch,order).Id),"P5 UI model fixture claim failed");
            }
            if(readyNext&&claimedRounds<6)
            {var result=MasteryModel("p5-ui-fixture-ready");Require(profile.Settle(result,profile.BeginRun(result.RunId)).Applied,"P5 ready UI fixture failed");}
            return profile;
        }
        static string MasteryStore(MetroGame game,MetroProfileV2 profile,string label)
        {
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P5-"+label+"-"+Guid.NewGuid().ToString("N"));
            var disk=new MetroProfileStore(directory);disk.Save(profile);disk.Save(profile);
            game.Product.UseTestStore(directory);game.Product.OpenHome();return directory;
        }
        static void OpenMasteryFromHome(MetroProductSession product)
        {product.OpenHome();product.HomeMissionsButton.onClick.Invoke();product.MissionMasteryButton.onClick.Invoke();}
        static void MasteryScene(MetroGame game)
        {
            bool oldQa=game.QaMode;
            try
            {
                game.Run.Abort();game.Advance(0);game.QaMode=false;
                MasteryClaimAndRollback(game);MasteryWardrobePaging(game);MasteryOwnedCosmetics(game);MasteryActualP4UI(game);
                MasteryContextModes(game);
                if(Application.isBatchMode)Check(AudioListener.volume==0,"P5 normal-mode test profiles preserve batch-only silence");
            }
            finally{game.QaMode=oldQa;game.Product.RestoreDefaultStore();game.StartRun();}
        }
        static void MasteryClaimAndRollback(MetroGame game)
        {
            var product=game.Product;string directory=MasteryStore(game,MasteryFixture(2),"Claim");
            OpenMasteryFromHome(product);product.CityBranchButtons[0].onClick.Invoke();
            Require(product.CityMasteryScreen.activeInHierarchy&&product.CityClaimButtons.Length==6&&product.CityClaimButtons[2].interactable,
                "P5 real mastery entry did not show ready third flow target");
            string before=product.Profile.ToJson(),files=TrainingFiles(directory);int wallet=product.Profile.Wallet;
            string blocked=new MetroProfileStore(directory).PrimaryPath+".tmp";
            Require(Path.GetDirectoryName(Path.GetFullPath(blocked))==Path.GetFullPath(directory),"P5 unexpected IO-failure fixture path");
            Directory.CreateDirectory(blocked);product.CityClaimButtons[2].onClick.Invoke();
            Check(!game.QaMode&&product.Profile.ToJson()==before&&TrainingFiles(directory)==files&&product.CityClaimButtons[2].interactable&&
                !product.Profile.CityState("city-flow-03").Claimed&&!product.Profile.OwnedWardrobe.Contains("jacket-city-flow")&&
                product.CityClaimButtons[3].GetComponentInChildren<Text>().text=="KİLİTLİ",
                "P5 real claim callback IOException restores complete profile/owned/next target/UI and unchanged disk with QaMode=false");
            Directory.Delete(blocked);product.CityClaimButtons[2].onClick.Invoke();
            Require(product.Profile.CityState("city-flow-03").Claimed&&product.Profile.OwnedWardrobe.Contains("jacket-city-flow")&&
                !product.CityClaimButtons[2].interactable&&product.CityClaimButtons[2].GetComponentInChildren<Text>().text=="ALINDI"&&
                product.CityClaimButtons[3].GetComponentInChildren<Text>().text=="SÜR"&&product.Profile.Wallet==wallet,
                "P5 actual retry claim did not atomically unlock cosmetic and refresh next target");
            string once=product.Profile.ToJson(),onceFiles=TrainingFiles(directory);
            product.CityClaimButtons[2].onClick.Invoke();
            Check(product.Profile.ToJson()==once&&TrainingFiles(directory)==onceFiles&&new MetroProfileStore(directory).Load().ToJson()==once,
                "P5 double UI claim/reload cannot pay, duplicate ownership or rewrite profile");
            foreach(int branch in new[]{0,1,2})
            {
                product.CityBranchButtons[branch].onClick.Invoke();
                Require(product.CityContractLabels.All(label=>!string.IsNullOrWhiteSpace(label.text)),"P5 branch UI contains blank contract title/progress");
            }
            product.CityMasteryBackButton.onClick.Invoke();Require(product.MissionScreen.activeInHierarchy,"P5 mastery-back did not return to missions");
        }
        static string[] VisibleWardrobe(MetroProductSession product)
        {return (string[])typeof(MetroProductSession).GetField("visibleWardrobeIds",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(product);}
        static void MasteryWardrobePaging(MetroGame game)
        {
            var product=game.Product;string directory=MasteryStore(game,MasteryFixture(0,false),"Catalog");
            product.HomeGarageButton.onClick.Invoke();product.GarageWardrobeButton.onClick.Invoke();
            Require(product.WardrobeScreen.activeInHierarchy&&product.WardrobePreviewButtons.Length==3&&product.WardrobeEquipButtons.Length==3,
                "P5 actual wardrobe must keep three preview/equip pairs");
            var skin=MetroGhostController.FindSkin(game.presentation);var mesh=skin.sharedMesh;
            int[] materials=skin.sharedMaterials.Select(value=>value.GetInstanceID()).ToArray();
            var visited=new HashSet<string>();string before=product.Profile.ToJson(),files=TrainingFiles(directory);
            foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))
            {
                product.WardrobeTabs[(int)slot].onClick.Invoke();
                var expected=Enumerable.Range(0,MetroWardrobeCatalog.Count).Select(MetroWardrobeCatalog.At).Where(item=>item.Slot==slot).ToArray();
                int page=0;
                do
                {
                    var ids=VisibleWardrobe(product);Require(ids.Length==3,"P5 visible wardrobe list grew beyond fixed three slots");
                    for(int row=0;row<3;row++)
                    {
                        int index=page*3+row;
                        if(index>=expected.Length)
                        {
                            Require(ids[row]==null&&!product.WardrobePreviewButtons[row].gameObject.activeSelf&&!product.WardrobeEquipButtons[row].gameObject.activeSelf,
                                "P5 empty page row retained stale active product callback");continue;
                        }
                        var item=expected[index];Require(ids[row]==item.Id,"P5 page row maps to wrong/stale wardrobe ID");visited.Add(item.Id);
                        product.WardrobePreviewButtons[row].onClick.Invoke();product.WardrobePreview.RenderNow();
                        Require(PreviewInk(product.WardrobePreview.Texture)>300&&product.Profile.ToJson()==before&&TrainingFiles(directory)==files&&
                            skin.sharedMesh==mesh&&skin.sharedMaterials.Select(value=>value.GetInstanceID()).SequenceEqual(materials),
                            "P5 unowned real preview changed profile/main mesh/material or rendered empty: "+item.Id);
                        if(MetroCityRewards.UnlockOnly(item.Id))
                        {
                            Require(!product.WardrobeEquipButtons[row].interactable&&product.WardrobeEquipButtons[row].GetComponentInChildren<Text>().text.Contains("USTALIKTA AÇ"),
                                "P5 unearned mastery reward exposed a free purchase button: "+item.Id);
                            product.WardrobeEquipButtons[row].onClick.Invoke();
                            Require(product.Profile.ToJson()==before&&TrainingFiles(directory)==files,"P5 direct stale/disabled callback bought locked reward");
                        }
                    }
                    Require(product.WardrobePagePrevious.interactable==(page>0),"P5 previous-page state wrong");
                    if(!product.WardrobePageNext.interactable)break;
                    product.WardrobePageNext.onClick.Invoke();page++;
                    Require(page<3,"P5 wardrobe pagination did not terminate");
                }while(true);
                Require(page+1==(expected.Length+2)/3,"P5 wardrobe slot page count does not match catalog");
                while(product.WardrobePagePrevious.interactable)product.WardrobePagePrevious.onClick.Invoke();
                Require(VisibleWardrobe(product)[0]==expected[0].Id,"P5 page-back retained second-page ID");
            }
            Check(visited.Count==17,"P5 actual four tabs/three-column pages render all17 unique real products with locked reward purchase isolation");
            product.WardrobeBackButton.onClick.Invoke();product.GarageBackButton.onClick.Invoke();
        }
        static int PreviewInk(RenderTexture target)
        {
            var previous=RenderTexture.active;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                var pixels=image.GetPixels32();var background=pixels[0];int count=0;
                for(int i=0;i<pixels.Length;i+=4)if(Math.Abs(pixels[i].r-background.r)+Math.Abs(pixels[i].g-background.g)+Math.Abs(pixels[i].b-background.b)>25)count++;
                return count;
            }
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);}
        }
        static int FindRewardRow(MetroProductSession product,MetroWardrobeItem item)
        {
            product.SelectWardrobeSlot(item.Slot);int guard=3;
            while(Array.IndexOf(VisibleWardrobe(product),item.Id)<0&&product.WardrobePageNext.interactable&&guard-->0)product.WardrobePageNext.onClick.Invoke();
            int row=Array.IndexOf(VisibleWardrobe(product),item.Id);Require(row>=0&&guard>=0,"P5 actual reward not reachable through wardrobe pages "+item.Id);return row;
        }
        static void MasteryOwnedCosmetics(MetroGame game)
        {
            var product=game.Product;string directory=MasteryStore(game,MasteryFixture(6,false),"Rewards");
            float jump=game.route.jumpSpeed,gravity=game.route.gravity,lane=game.route.laneSeconds;
            Mesh helmet=null;
            for(int i=0;i<6;i++)
            {
                var item=MetroCityRewards.At(i);product.OpenGarage();product.GarageWardrobeButton.onClick.Invoke();int row=FindRewardRow(product,item);
                int wallet=product.Profile.Wallet;product.WardrobeEquipButtons[row].onClick.Invoke();
                Require(product.Profile.EquippedWardrobe(item.Slot)==item.Id&&product.Profile.Wallet==wallet&&
                    product.WardrobeEquipButtons[row].GetComponentInChildren<Text>().text=="KUŞANILDI",
                    "P5 earned reward did not equip through its actual page callback: "+item.Id);
                product.WardrobePreviewButtons[row].onClick.Invoke();product.WardrobePreview.RenderNow();
                Require(PreviewInk(product.WardrobePreview.Texture)>300,"P5 earned reward preview is blank "+item.Id);
                SaveMasteryTexture(product.WardrobePreview.Texture,"p5-reward-"+i+"-preview.png");
                product.WardrobeBackButton.onClick.Invoke();product.GarageBackButton.onClick.Invoke();
                game.StartProductRun(MetroProductCatalog.Career(game.route,0));game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
                Require(MetroGhostController.FindSkin(game.presentation).bones.Length==13&&game.route.jumpSpeed==jump&&game.route.gravity==gravity&&game.route.laneSeconds==lane,
                    "P5 cosmetic reward replaced real rig or gameplay motion settings");
                var ghost=game.GetComponent<MetroGhostController>().LiveView;
                Require(ghost&&ghost.Bones.Length==13&&ghost.GetComponentsInChildren<Renderer>(true).Length==2,"P5 new cosmetic changed bounded two-renderer ghost");
                if(item.Id=="head-city-risk")
                {
                    var cosmetics=game.presentation.GetComponent<MetroRiderCosmetics>();
                    var head=MetroGhostController.FindSkin(game.presentation).bones.Single(bone=>bone.name=="Head");
                    var fitted=head.Find("Wardrobe Pulse helmet");Require(cosmetics.HelmetVisible&&fitted,"P5 risk reward lacks actual existing fitted helmet");
                    helmet=fitted.GetComponent<MeshFilter>().sharedMesh;
                    for(int n=0;n<50;n++)cosmetics.Apply(game.presentation,"jacket-original","shoes-coral",n%2==0?"head-helmet":"head-city-risk","neon-original");
                    Require(fitted.GetComponent<MeshFilter>().sharedMesh==helmet,"P5 risk/ordinary helmet changes allocate new helmet meshes");cosmetics.Apply(game.presentation,product.Profile);
                }
                CaptureHud(game,"p5-reward-"+i+"-run.png");game.EndProductRun();
            }
            Check(new MetroProfileStore(directory).Load().CityClaims==18&&product.Profile.CityRank==3,"P5 six earned cosmetics preview/equip/run/reload preserve derived top rank and bounded actual geometry");
        }
        static void SaveMasteryTexture(RenderTexture target,string name)
        {
            var previous=RenderTexture.active;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try{RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();Directory.CreateDirectory(Output);File.WriteAllBytes(Path.Combine(Output,name),image.EncodeToPNG());Images.Add(name);}
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);}
        }
        static void MasteryActualP4UI(MetroGame game)
        {
            // Prior technical targets are explicitly prepared UI/model fixtures; the
            // final180 target is advanced only by this real scene's committed summary.
            var profile=MasteryFixture(2,false);MasteryStore(game,profile,"ActualP4");
            CityStart(game,true);CityHighEntry(game,120);while(!game.Run.Grounded)MasteryUiStep(game,120);
            Require(game.Run.CleanCity180s==1,"P5 real scene180 did not land");MasteryUiUntil(game,110,120);game.EndProductRun();
            var product=game.Product;Require(product.Profile.CityState("city-tech-03").Progress==1,"P5 actual P4 scene settlement did not advance technical180 target");
            OpenMasteryFromHome(product);product.CityBranchButtons[1].onClick.Invoke();Require(product.CityClaimButtons[2].interactable,"P5 actual180 claim UI did not become ready");
            product.CityClaimButtons[2].onClick.Invoke();
            Check(product.Profile.CityState("city-tech-03").Claimed&&product.Profile.OwnedWardrobe.Contains("jacket-city-tech"),
                "P5 actual P4 scene180 settlement enables real claim callback and unlocks technical jacket");
        }
        static void OnlyOneContext(MetroGame game,string stage,bool requireTarget=false)
        {
            var product=game.Product;game.SendMessage("UpdateUI");Canvas.ForceUpdateCanvases();
            var labels=product.LiveMissionLabels.Concat(new[]{product.CareerObjectiveLabel,product.ExpansionFeedback}).Where(label=>label&&label.gameObject.activeInHierarchy&&!string.IsNullOrWhiteSpace(label.text)).ToArray();
            Require(labels.Length<=1&&(!requireTarget||labels.Length==1&&labels[0]==product.CareerObjectiveLabel),
                "P5 multiple/missing visible target surfaces at "+stage+": "+string.Join("|",labels.Select(label=>label.name+":"+label.text)));
            Require(!product.StreetActionSurface.gameObject.activeInHierarchy&&!product.ExpansionMeter.gameObject.activeInHierarchy,
                "P5 old secondary action surface/meter revived at "+stage);
        }
        internal static Text ContextLabel(MetroGame game,string expected)
        {
            OnlyOneContext(game,"existing feature "+expected,true);
            var label=game.Product.CareerObjectiveLabel;
            Require(label.text.IndexOf(expected,StringComparison.OrdinalIgnoreCase)>=0,
                "P5 existing feature feedback missing from single context surface: expected="+expected+" actual="+label.text);
            return label;
        }
        static void MasteryContextModes(MetroGame game)
        {
            foreach(var mode in new[]{MetroMode.Career,MetroMode.Endless,MetroMode.Daily,MetroMode.Training})
            {
                var product=game.Product;string directory=MasteryStore(game,MasteryFixture(0,false),"HUD-"+mode);
                OpenMasteryFromHome(product);product.CityBranchButtons[1].onClick.Invoke();
                string before=product.Profile.ToJson(),files=TrainingFiles(directory);product.CityPinButton.onClick.Invoke();
                Require(product.Profile.ToJson()==before&&TrainingFiles(directory)==files,"P5 pinning a target wrote profile/currency/ticket");product.OpenHome();
                if(mode==MetroMode.Career)CityStart(game,true,powers:new[]{62.5f});
                else if(mode==MetroMode.Endless)game.StartProductRun(MetroProductCatalog.Endless(game.route,42));
                else if(mode==MetroMode.Daily)product.StartDaily(new DateTime(2026,11,27,12,0,0,DateTimeKind.Utc));
                else Require(product.StartTraining(4),"P5 training HUD could not start");
                game.presentation.Sync(game.Run);OnlyOneContext(game,mode+" normal",true);
                if(mode==MetroMode.Career)
                {
                    Require(product.CareerObjectiveLabel.text.IndexOf(game.Run.Definition.ObjectiveLabel,StringComparison.OrdinalIgnoreCase)>=0,
                        "P5 pinned mastery incorrectly hid primary career objective");CityHighEntry(game,120);OnlyOneContext(game,"Career180",true);
                    game.Pause();OnlyOneContext(game,"Career paused");game.actionButton.onClick.Invoke();while(game.Run.Phase==RunPhase.Countdown)MasteryUiStep(game,120);
                    while(game.Run.Phase==RunPhase.Running)MasteryUiStep(game,120);OnlyOneContext(game,"Career card");game.powerButtons[0].onClick.Invoke();
                    while(!game.Run.Grounded)MasteryUiStep(game,120);for(int n=0;n<200;n++)MasteryUiStep(game,120);OnlyOneContext(game,"Career recovery",true);
                    Require(product.CareerObjectiveLabel.text.IndexOf(game.Run.Definition.ObjectiveLabel,StringComparison.OrdinalIgnoreCase)>=0,
                        "P5 career target failed to return after action/feedback: "+MasteryUiDetails(game));
                }
                else if(mode==MetroMode.Training)
                {
                    Require(!game.Run.HasNextPowerChoice&&game.Run.Definition.PowerDistances.Length==0,"P5 training unexpectedly exposes a power card gate");
                    var driver=new TrainingInput();int guard=1800;
                    while(!game.Run.Manualing&&game.Run.Phase==RunPhase.Running&&guard-->0){driver.Drive(game,4);MasteryUiStep(game,120);}
                    Require(guard>0&&game.Run.Manualing,"P5 training HUD lacked genuine manual action");OnlyOneContext(game,"Training manual",true);
                    Require(product.CareerObjectiveLabel.text==MetroTrainingCatalog.Cue(game.Run,4),"P5 context writer overwrote training instruction");
                    game.Pause();OnlyOneContext(game,"Training paused");game.actionButton.onClick.Invoke();while(game.Run.Phase==RunPhase.Countdown)MasteryUiStep(game,120);
                    for(int n=0;n<180;n++)MasteryUiStep(game,120);OnlyOneContext(game,"Training recovery",true);
                }
                else
                {
                    bool action=false,card=false;int guard=120*150;
                    while(!action&&game.Run.Phase!=RunPhase.Result&&guard-->0)
                    {
                        if(game.Run.Phase==RunPhase.PowerChoice){OnlyOneContext(game,mode+" card");game.powerButtons[0].onClick.Invoke();card=true;}
                        int pattern=MetroChunkCatalog.PatternAt(game.Run.Definition.Seed,(long)(game.Run.Distance/120),game.Run.Definition.RouteRevision);
                        int lane=MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(game.Run.Distance%120);
                        if(Mathf.Abs(game.Run.X-game.Run.Target)<.001f&&game.Run.Target!=lane)game.Move(lane>game.Run.Target?1:-1);
                        foreach(var rail in game.Run.Items.Where(item=>item.kind==ItemKind.GrindRail&&item.lane==lane))
                            if(rail.z-game.Run.Distance<5&&rail.z-game.Run.Distance>3)game.Jump();
                        MasteryUiStep(game,120);
                        action=game.Run.Grinding||game.Run.WallRiding||game.Run.Manualing;
                    }
                    Require(guard>0&&action,"P5 "+mode+" HUD fixture did not reach real action: "+game.Run.Reason);OnlyOneContext(game,mode+" action",true);
                    game.Pause();OnlyOneContext(game,mode+" paused");game.actionButton.onClick.Invoke();while(game.Run.Phase==RunPhase.Countdown)MasteryUiStep(game,120);
                    float until=game.Run.Time+4;
                    while(game.Run.Time<until&&game.Run.Phase!=RunPhase.Result)
                    {if(game.Run.Phase==RunPhase.PowerChoice){OnlyOneContext(game,mode+" later card");game.powerButtons[0].onClick.Invoke();card=true;}MasteryUiStep(game,120);}
                    OnlyOneContext(game,mode+" recovery",true);
                    Require(product.CareerObjectiveLabel.text.Contains(MetroMasteryContracts.At(MetroCityBranch.Technique,0).Title),
                        "P5 pinned mastery target did not return after live action: "+MasteryUiDetails(game));
                    guard=120*150;
                    while(!card&&game.Run.Phase!=RunPhase.Result&&guard-->0)
                    {
                        if(game.Run.Phase==RunPhase.PowerChoice)
                        {OnlyOneContext(game,mode+" required card");game.powerButtons[0].onClick.Invoke();card=true;break;}
                        MasterySafeDrive(game,false);MasteryUiStep(game,120);
                    }
                    Require(guard>0&&card,"P5 "+mode+" matrix never exercised a real power-card state");
                }
                game.EndProductRun();OnlyOneContext(game,mode+" result");
                Check(true,"P5 single context surface/pinning/action/recovery/pause/result across "+mode+"; no extra gameplay HUD row");
            }
        }
        static void MasterySafeDrive(MetroGame game,bool catchRail)
        {
            // Match the actual immutable route revision, including new product routes.
            var run=game.Run;int pattern=MetroChunkCatalog.PatternAt(run.Definition.Seed,(long)(run.Distance/120),run.Definition.RouteRevision);
            int lane=MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(run.Distance%120);
            if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target!=lane)game.Move(lane>run.Target?1:-1);
            if(catchRail)foreach(var rail in run.Items.Where(item=>item.kind==ItemKind.GrindRail&&item.lane==lane))
                if(rail.z-run.Distance<5&&rail.z-run.Distance>3)game.Jump();
        }
        static void MasteryUiStep(MetroGame game,int hz)
        {
            // Match the real Game.Update order: rule step, visible pose/ghost, then
            // UI observers. Skipping the last stage fabricates a late feedback clock.
            game.Advance(1f/hz);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();game.SendMessage("UpdateUI");
        }
        static void MasteryUiUntil(MetroGame game,float distance,int hz)
        {
            int guard=hz*20;while(game.Run.Distance<distance&&game.Run.Phase==RunPhase.Running&&guard-->0)MasteryUiStep(game,hz);
            Require(guard>0&&game.Run.Phase==RunPhase.Running,"P5 actual UI approach failed: "+MasteryUiDetails(game));
        }
        static string MasteryUiDetails(MetroGame game)
        {
            var run=game.Run;return "label="+game.Product.CareerObjectiveLabel.text+" time="+run.Time+" phase="+run.Phase+
                " distance="+run.Distance+" clean180="+run.CleanCity180s+" slide="+run.CleanBoardslides+
                " grind="+run.CleanGrindLandings+" manual="+run.CleanManuals+" manualAvailable="+run.ManualAvailable+
                " Pulse="+run.PulseChain+" lastPulseTime="+run.PulseLastActionTime;
        }
        static void PrepareHud(MetroGame game,MetroMode mode,int stage)
        {
            var product=game.Product;MasteryStore(game,MasteryFixture(0,false),"RasterHUD-"+mode);
            OpenMasteryFromHome(product);product.CityBranchButtons[1].onClick.Invoke();product.CityPinButton.onClick.Invoke();product.OpenHome();
            if(mode==MetroMode.Career)CityStart(game,true);
            else if(mode==MetroMode.Endless)game.StartProductRun(MetroProductCatalog.Endless(game.route,42));
            else if(mode==MetroMode.Daily)product.StartDaily(new DateTime(2026,11,27,12,0,0,DateTimeKind.Utc));
            else Require(product.StartTraining(4),"P5 raster training could not start");
            if(stage>0)
            {
                if(mode==MetroMode.Career)
                {CityHighEntry(game,120);if(stage==2){while(!game.Run.Grounded)MasteryUiStep(game,120);for(int n=0;n<200;n++)MasteryUiStep(game,120);}}
                else if(mode==MetroMode.Training)
                {
                    var input=new TrainingInput();int guard=1800;
                    while(!game.Run.Manualing&&game.Run.Phase==RunPhase.Running&&guard-->0){input.Drive(game,4);MasteryUiStep(game,120);}
                    Require(guard>0&&game.Run.Manualing,"P5 raster training never reached actual manual");
                    if(stage==2){game.HoldManualEnd(true);for(int n=0;n<200;n++)MasteryUiStep(game,120);}
                }
                else
                {
                    int guard=120*150;
                    while(!game.Run.Grinding&&game.Run.Phase!=RunPhase.Result&&guard-->0)
                    {
                        if(game.Run.Phase==RunPhase.PowerChoice)game.powerButtons[0].onClick.Invoke();
                        MasterySafeDrive(game,true);MasteryUiStep(game,120);
                    }
                    Require(guard>0&&game.Run.Grinding,"P5 raster "+mode+" never reached an actual rail catch: "+game.Run.Reason);
                    if(stage==2)
                    {
                        while(game.Run.Grinding||!game.Run.Grounded)MasteryUiStep(game,120);
                        for(int n=0;n<200;n++)MasteryUiStep(game,120);
                    }
                }
            }
            game.presentation.Sync(game.Run);OnlyOneContext(game,"raster "+mode+" stage"+stage,true);
        }
    }
}
