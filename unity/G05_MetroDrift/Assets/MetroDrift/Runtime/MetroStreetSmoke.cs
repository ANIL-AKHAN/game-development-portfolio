#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift
{
    // OFF-ASSETS S10 draft. No opt-in => no object, mute, profile access or automation.
    public sealed partial class MetroStreetSmoke:MonoBehaviour
    {
        readonly List<string> checks=new List<string>(),errors=new List<string>(),captures=new List<string>();
        MetroGame game;string reportPath,profileDirectory;float simulatedSeconds;int peakItems,peakViews;
        [Serializable] sealed class Report
        {
            public string unityVersion,utc,platform,graphicsApi,graphicsDevice,ProfileDirectory,scope;
            public bool success,batchMode,beforeSceneMuteApplied;
            public float simulatedSeconds;
            public int peakItems,peakViews;
            public string[] checks,errors,captures;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if(!Application.isBatchMode)return;
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--metro-street-smoke-report");
            if(i<0||i+1>=args.Length||string.IsNullOrWhiteSpace(args[i+1]))return;
            string report=Path.GetFullPath(args[i+1]);
            var target=Object.FindAnyObjectByType<MetroGame>();if(target)target.QaMode=true;
            var harness=new GameObject("Explicit native street acceptance").AddComponent<MetroStreetSmoke>();
            harness.game=target;harness.reportPath=report;Application.runInBackground=true;
        }
        IEnumerator Start()
        {
            Application.logMessageReceived+=Log;for(int frame=0;frame<4;frame++)yield return null;
            try
            {
                Expect(game&&game.Product&&game.presentation&&Application.version=="1.5.0","Native saved1.5.0 Metro Drift scene/product loaded");
                Expect(Application.isBatchMode&&MetroAudioPolicy.BatchBeforeSceneLoadApplied&&AudioListener.volume==0,"Native batch silence applied before scene audio and preserved at test start");
                profileDirectory=Path.Combine(Path.GetTempPath(),"MetroDrift-Street-Native-QA-"+Guid.NewGuid().ToString("N"));
                Store("mechanics");WallManualDrone();Outdoors();MapFinals();Wardrobe();Daily();Highlight();
                Expect(AudioListener.volume==0,"All packaged street UI/gameplay/replay calls preserve batch silence");
                Expect(errors.Count==0,"Native street package has no logged error/exception/assertion");
            }
            catch(Exception error){errors.Add(error.ToString());}
            Application.logMessageReceived-=Log;bool success=errors.Count==0;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath,JsonUtility.ToJson(new Report{unityVersion=Application.unityVersion,utc=DateTime.UtcNow.ToString("O"),
                    platform=Application.platform.ToString(),graphicsApi=SystemInfo.graphicsDeviceType.ToString(),graphicsDevice=SystemInfo.graphicsDeviceName,
                    ProfileDirectory=profileDirectory,scope="Explicit-batch Windows S1-S8 actual rule/UI/render/storage acceptance; no phone/FPS/video-export claim",
                    success=success,batchMode=Application.isBatchMode,beforeSceneMuteApplied=MetroAudioPolicy.BatchBeforeSceneLoadApplied,simulatedSeconds=simulatedSeconds,
                    peakItems=peakItems,peakViews=peakViews,checks=checks.ToArray(),errors=errors.ToArray(),captures=captures.ToArray()},true));
            }
            catch(Exception error){Debug.LogError("Street acceptance report write failed: "+error);success=false;}
            // Retain isolated stores until after process quit callbacks; no recursive cleanup here.
            Application.Quit(success?0:1);
        }
        string Store(string name,int wallet=19)
        {
            if(game.Run!=null&&game.Run.Mode!=MetroMode.Legacy&&game.Run.Phase!=RunPhase.Result)game.EndProductRun();
            string directory=Path.Combine(profileDirectory,name);game.Product.UseTestStore(directory,"{\"wallet\":"+wallet+",\"best\":11}");game.Product.OpenHome();return directory;
        }
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        void Expect(bool value,string message){Require(value,message);checks.Add(message);}
        void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
        void Flush(){game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();game.SendMessage("UpdateUI");Canvas.ForceUpdateCanvases();}
        void Tick(){float before=game.Run.Time;game.Advance(1f/120);simulatedSeconds+=Mathf.Max(0,game.Run.Time-before);Flush();
            peakItems=Math.Max(peakItems,game.Run.Items.Count);peakViews=Math.Max(peakViews,game.presentation.RoutePool.ActiveCount);
            Require(game.Run.Items.Count<=96&&game.presentation.RoutePool.ActiveCount<=96,"Native active route/view budget exceeds96");}
        void To(float distance)
        {int guard=120*180;while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<distance&&guard-->0)Tick();Require(guard>0&&game.Run.Phase==RunPhase.Running,"Native driver failed before "+distance+": "+game.Run.Reason);}
        void End(){game.EndProductRun();Flush();}
        MetroRunDefinition Fixture(RouteItem[] items,float length=150,float[] powers=null)=>new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native street fixture",MetroMode.Career,0,0,length,0,items,powers??Array.Empty<float>());
        static RouteItem NativeWall()=>new RouteItem{kind=ItemKind.WallRide,lane=1,z=20,height=.8f,length=24,instanceId=941001,templateIndex=-1};
        void StartWall()
        {
            game.StartProductRun(Fixture(new[]{NativeWall()}));
            while(game.Run.Distance<20-game.Run.CurrentSpeed*.15f){FinalLane(game.Run,1);Tick();}
            Require(game.Run.Jump(),"Native wall approach jump rejected");int guard=360;
            while(!game.Run.WallRiding&&game.Run.Phase==RunPhase.Running&&guard-->0)Tick();
            Expect(guard>0&&game.Run.WallRiding&&game.Run.WallRideEntries==1,"Native descending jump attaches to marked outer wall");
        }
        void WallManualDrone()
        {
            StartWall();for(int i=0;i<18;i++)Tick();
            Expect(game.presentation.MaxFootError()<.01f&&Quaternion.Angle(game.presentation.rider.rotation,Quaternion.Euler(0,0,65))<.2f,
                "Native articulated wall pose banks after entry easing with planted deck contact");Capture("wallride");
            int guard=720;while((game.Run.WallRiding||!game.Run.Grounded)&&game.Run.Phase==RunPhase.Running&&guard-->0)Tick();
            Expect(guard>0&&game.Run.CleanWallRideLandings==1&&game.Run.WallRideBonusScore==30&&game.Run.ManualAvailable,"Native actual clean wall landing pays once and grants real manual window");
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);game.HoldManualBegin(point,false,100);game.HoldManualUpdate(point,100.219f);
            Expect(!game.Run.Manualing,"Native hold does not enter before220ms");game.HoldManualUpdate(point,100.221f);
            Require(game.Run.Manualing,"Native eligible hold failed to enter manual");To(game.Run.Distance+3.3f);Capture("manual");game.HoldManualEnd();Tick();
            Expect(game.Run.CleanManuals==1&&game.Run.ManualBonusScore==20&&game.Run.PursuitSkillRecoveries==2&&game.presentation.MaxFootError()<.01f,
                "Native hold/release commits one real manual, score-only reward and genuine drone skill recovery");End();
            var block=new RouteItem{kind=ItemKind.Block,lane=0,z=4,height=3,instanceId=941002,templateIndex=game.route.items.FindIndex(item=>item.kind==ItemKind.Block)};
            game.StartProductRun(Fixture(new[]{block},powers:new[]{1f}));Flush();var drone=game.presentation.GetComponent<MetroPursuitView>();float prior=drone.Drone.position.z;
            while(game.Run.Phase==RunPhase.Running)Tick();game.powerButtons[(int)PowerKind.Shield].onClick.Invoke();
            guard=360;while(game.Run.ShieldBlocks==0&&game.Run.Phase==RunPhase.Running&&guard-->0)Tick();
            Expect(game.Run.ShieldBlocks==1&&game.Run.PursuitShieldAlerts==1&&game.Run.PursuitWarningStage==3&&drone.ActiveDroneCount==1&&drone.Drone.position.z>prior,
                "Native real shield block moves one physical3D drone closer with one stage3 alert");Capture("drone-alert");End();
        }
        void Outdoors()
        {
            Store("outdoors");game.StartProductRun(Fixture(Array.Empty<RouteItem>(),1500));var view=game.presentation;var outdoor=view.GetComponent<MetroOutdoorStation>();
            Require(outdoor&&outdoor.Rows.Length==view.stationModules.Length&&outdoor.Horizon,"Native outdoor saved module geometry missing");Flush();
            Vector3 horizon=outdoor.Horizon.position;int objects=outdoor.Rows.Sum(row=>row.Module.GetComponentsInChildren<Transform>(true).Length);
            foreach(float distance in new[]{150f,270f,390f})
            {
                // Explicit presentation seek only, never presented as physics completion.
                game.Run.Distance=distance;game.Run.Time=distance/12;Flush();
                var kind=MetroOutdoorStation.EnvironmentAt(game.Run,distance);
                Expect(kind!=MetroOutdoorStation.Environment.Station&&outdoor.Rows.Any(row=>row.Active==kind&&row.OutdoorRoots[(int)kind-1].GetComponentsInChildren<MeshRenderer>().Length>0)&&
                    outdoor.Horizon.position==horizon,"Native actual outdoor geometry/horizon renders: "+kind);
                Capture("outdoor-"+kind);
            }
            Expect(outdoor.Rows.Sum(row=>row.Module.GetComponentsInChildren<Transform>(true).Length)==objects&&game.presentation.RoutePool.ActiveCount==0,
                "Native empty outdoor seeks do not grow scene geometry or route bindings");End();
        }
        void MapFinals()
        {
            Store("finals");var product=game.Product;product.HomeCareerButton.onClick.Invoke();Flush();
            Expect(product.MapScreen.activeInHierarchy&&product.MapButtons.Length==12&&product.MapButtons[0].interactable&&!product.MapButtons[9].interactable,
                "Native real home/map UI exposes12 correctly locked stations");Capture("map");
            // Prior completion METADATA fixture only; the three new skill goals are physically driven below.
            for(int i=0;i<9;i++){var level=product.Profile.Level(i);level.Completed=true;level.Stars=2;}
            for(int index=9;index<12;index++)
            {
                product.OpenMap();product.MapButtons[index].onClick.Invoke();Flush();
                Expect(product.StoryScreen.activeInHierarchy&&product.StoryBody.text.Length>0&&product.StoryGoal.text.Length>0,"Native unlocked final opens real short story/skill instructions: "+index);
                if(index==9)Capture("story");product.StoryStartButton.onClick.Invoke();Flush();var input=new FinalInput();int guard=120*180;
                while(game.Run.Phase!=RunPhase.Result&&guard-->0){if(game.Run.Phase==RunPhase.PowerChoice)game.powerButtons[(int)PowerKind.Double].onClick.Invoke();input.Drive(game.Run,index);Tick();}
                Expect(guard>0&&game.Run.Won&&game.Run.GoalCompleted&&game.Run.Paid&&product.LastSettlement.Applied&&product.LastSettlement.FirstClearReward==MetroProductCatalog.FirstClearReward(index),
                    "Native actual final skill/arrival/first-clear wins: "+index+" stage="+input.Stage+" "+game.Run.Reason);
                int wallet=product.Profile.Wallet;product.Complete(product.LastSummary);Flush();
                Expect(!product.LastSettlement.Applied&&product.Profile.Wallet==wallet&&new MetroProfileStore(Path.Combine(profileDirectory,"finals")).Load().Level(index).Completed,
                    "Native final result persists and repeated callback never double-pays: "+index);Capture("final-result-"+index);
            }
        }
        void Wardrobe()
        {
            string directory=Store("wardrobe",5000);var product=game.Product;product.HomeGarageButton.onClick.Invoke();product.GarageWardrobeButton.onClick.Invoke();Flush();
            var preview=product.WardrobePreview;var skin=MetroGhostController.FindSkin(game.presentation);var cosmetics=game.presentation.GetComponent<MetroRiderCosmetics>();
            Require(preview&&preview.Visible&&skin&&skin.bones.Length==13&&cosmetics,"Native wardrobe live rig/preview missing");string snapshot=product.Profile.ToJson();Mesh before=skin.sharedMesh;
            var skinColors=NativeSkinColors(skin);Require(skinColors.Length>=4,"Native approved skin material slots missing");
            var materialIds=skin.sharedMaterials.Select(material=>material.GetInstanceID()).ToArray();
            product.SelectWardrobeSlot(MetroWardrobeSlot.Head);product.WardrobePreviewButtons[1].onClick.Invoke();preview.RenderNow();
            Expect(product.Profile.ToJson()==snapshot&&skin.sharedMesh==before&&TexturePixels(preview.Texture)>300,"Native unowned helmet preview renders actual3D without changing profile/main mesh");Capture("wardrobe-preview");
            product.WardrobeEquipButtons[1].onClick.Invoke();Flush();
            Expect(product.Profile.Wallet==4650&&product.Profile.EquippedHead=="head-helmet"&&cosmetics.HelmetVisible&&skin.sharedMaterials.All(material=>material.shader.isSupported),
                "Native helmet buy/equip charges350once and packaged neon shader is supported");
            Expect(NativeSkinColors(skin).SequenceEqual(skinColors)&&skin.sharedMaterials.Select(material=>material.GetInstanceID()).SequenceEqual(materialIds),
                "Native wardrobe preserves approved skin/hair property blocks and original material instances");
            var original=cosmetics.OriginalMeshFor(skin);Require(skin.sharedMesh.vertexCount==original.vertexCount&&skin.sharedMesh.boneWeights.SequenceEqual(original.boneWeights)&&skin.sharedMesh.bindposes.SequenceEqual(original.bindposes),"Native wardrobe changed rig topology/weights");
            for(int slot=0;slot<original.subMeshCount;slot++)
            {bool cap=skin.sharedMaterials[slot].name.Replace("NEON rider ","").Replace(" (Instance)","")=="Cap_Sand";Require(cap?skin.sharedMesh.GetTriangles(slot).Length==0:skin.sharedMesh.GetTriangles(slot).SequenceEqual(original.GetTriangles(slot)),"Native helmet removed non-cap topology");}
            Expect(new MetroProfileStore(directory).Load().EquippedHead=="head-helmet","Native purchased helmet survives real disk reload");
            product.WardrobeBackButton.onClick.Invoke();game.StartProductRun(MetroProductCatalog.Career(game.route,0));Flush();var ghost=game.Ghost.LiveView;
            int indices=game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(renderer=>MetroGhostController.VisibleSourceRenderer(renderer,game.presentation.body)).Sum(renderer=>renderer.sharedMesh.triangles.Length)+
                game.presentation.body.GetComponentsInChildren<MeshFilter>(true).Where(filter=>MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),game.presentation.body)).Sum(filter=>filter.sharedMesh.triangles.Length);
            Expect(ghost&&ghost.Bones.Length==13&&ghost.GetComponentsInChildren<Renderer>(true).Length==2&&ghost.Skin.sharedMesh.isReadable&&ghost.Skin.sharedMesh.triangles.Length==indices,
                "Native current helmet enters readable two-renderer ghost with exact visible topology");End();
        }
        void Daily()
        {
            string directory=Store("daily");var product=game.Product;product.HomeDailyButton.onClick.Invoke();Flush();
            Expect(product.DailyScreen.activeInHierarchy&&product.DailyStatusLabel.text.Contains("3 / 3"),"Native UTC daily UI begins with three attempts");Capture("daily-menu");
            for(int attempt=1;attempt<=3;attempt++)
            {
                if(attempt==1)product.DailyStartButton.onClick.Invoke();else product.RetryButton.onClick.Invoke();Flush();
                Expect(game.Run.Mode==MetroMode.Daily&&game.Run.Phase==RunPhase.Running&&product.Profile.DailyAttempts==attempt&&game.Ghost.Recording==null&&game.Ghost.Reference==null,
                    "Native actual daily start/retry reserves one finite attempt without ghost: "+attempt);
                for(int i=0;i<120;i++){SeededSafe(game.Run);Tick();}End();
                Expect(product.LastSettlement.Applied&&product.LastSettlement.FirstClearReward==0,"Native daily abandon settles actual earned chips without career reward");
            }
            var exhausted=game.Run;product.RetryButton.onClick.Invoke();product.OpenDaily();Flush();
            Expect(game.Run==exhausted&&!product.DailyStartButton.interactable&&product.DailyStatusLabel.text.Contains("0 / 3")&&new MetroProfileStore(directory).Load().DailyAttempts==3&&
                !Directory.Exists(new MetroGhostStore(directory).DirectoryPath)&&!Directory.Exists(MetroGhostStore.ForCurrentContent(directory).DirectoryPath)&&
                !Directory.Exists(MetroGhostStore.ForRouteRevision(directory,3).DirectoryPath),"Native daily hard limit survives callback/reload and writes no career/endless ghost in any namespace");Capture("daily-exhausted");
        }
        void Highlight()
        {
            Store("highlight");StartWall();int guard=720;while((game.Run.WallRiding||!game.Run.Grounded)&&game.Run.Phase==RunPhase.Running&&guard-->0)Tick();To(game.Run.Distance+game.Run.CurrentSpeed*3.3f);End();
            var product=game.Product;var recording=game.Highlights;Expect(recording.Available&&recording.BestAction==MetroPulseAction.WallRideLanding&&recording.ClipCount<=81,"Native actual safe wall movement produces bounded recorded highlight");
            string profile=product.Profile.ToJson();float time=game.Run.Time,distance=game.Run.Distance;int score=game.Run.Score,events=0;Action<MetroRunEvent> count=_=>events++;game.Run.EventRaised+=count;
            try
            {
                product.ResultHighlightButton.onClick.Invoke();Flush();var replay=game.GetComponent<MetroHighlightView>();
                var replayLabel=product.HighlightScreen.transform.Find("Replay label")?.GetComponent<UnityEngine.UI.Text>();
                Expect(replay&&replay.Playing&&product.HighlightScreen.activeInHierarchy&&replayLabel&&replayLabel.text.Contains("TEKRAR")&&product.HighlightTitle.text.Length>0&&replay.Bones.Length==13&&replay.Rider.GetComponentsInChildren<MonoBehaviour>(true).Length==0&&replay.Rider.GetComponentsInChildren<AudioSource>(true).Length==0,
                    "Native explicit replay UI uses isolated thirteen-bone mesh clone without audio/gameplay scripts");
                int wallIndex=0;float maximumBank=-1;
                for(int sample=0;sample<recording.ClipCount;sample++)
                {float angle=Quaternion.Angle(recording.ClipSample(sample).Rider.Rotation,Quaternion.identity);if(angle>maximumBank){maximumBank=angle;wallIndex=sample;}}
                var wallPose=recording.ClipSample(wallIndex);var landingPose=recording.ClipSample(recording.ClipCount-1);
                Expect(maximumBank>50&&Quaternion.Angle(landingPose.Rider.Rotation,Quaternion.identity)<20,
                    "Native selected replay frames contain genuine banked wallride and recovered landing poses");
                replay.ApplySample(wallPose.Time);NativeReplayPose(replay,wallPose);replay.RenderNow();ulong a=TextureHash(replay.Texture);Capture("highlight-wall");
                replay.ApplySample(landingPose.Time);NativeReplayPose(replay,landingPose);replay.RenderNow();ulong b=TextureHash(replay.Texture);Capture("highlight-landing");
                Expect(a!=b&&TexturePixels(replay.Texture)>300,"Native two genuine recorded poses render different nonempty private GPU frames");
                for(int i=0;i<500;i++)replay.Tick(1f/60);product.CloseHighlight();Flush();
                Expect(!replay.Playing&&product.ResultScreen.activeInHierarchy&&game.Run.Time==time&&game.Run.Distance==distance&&game.Run.Score==score&&events==0&&product.Profile.ToJson()==profile,
                    "Native500 replay ticks/close preserve actual rules/events/profile and return to result without second payout");
            }
            finally{game.Run.EventRaised-=count;}
        }
        static void SeededSafe(MetroRun run)
        {
            int pattern=MetroChunkCatalog.PatternAt(run.Definition.Seed,(long)(run.Distance/120),run.Definition.RouteRevision);int lane=MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(run.Distance%120);FinalLane(run,lane);
            foreach(var item in run.Items){if(item.lane!=lane)continue;float ahead=item.z-run.Distance;
                if((item.kind==ItemKind.Tunnel||item.kind==ItemKind.Overhead)&&ahead<=3&&ahead>2)run.Duck();
                if((item.kind==ItemKind.Barrier||item.kind==ItemKind.LuggageCart)&&ahead<=4&&ahead>1)run.Jump();}
        }
        static Color32[] ReadTexture(RenderTexture texture)
        {
            var previous=RenderTexture.active;var image=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);
            try{RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();return image.GetPixels32();}
            finally{RenderTexture.active=previous;Object.Destroy(image);}
        }
        static int TexturePixels(RenderTexture texture)
        {var pixels=ReadTexture(texture);var bg=pixels[0];int n=0;for(int i=0;i<pixels.Length;i+=4)if(Math.Abs(pixels[i].r-bg.r)+Math.Abs(pixels[i].g-bg.g)+Math.Abs(pixels[i].b-bg.b)>25)n++;return n;}
        static ulong TextureHash(RenderTexture texture)
        {ulong hash=1469598103934665603;unchecked{var pixels=ReadTexture(texture);for(int i=0;i<pixels.Length;i+=11){hash=(hash^pixels[i].r)*1099511628211;hash=(hash^pixels[i].g)*1099511628211;hash=(hash^pixels[i].b)*1099511628211;}}return hash;}
        static Color[] NativeSkinColors(SkinnedMeshRenderer skin)
        {
            var colors=new List<Color>();var block=new MaterialPropertyBlock();
            for(int slot=0;slot<skin.sharedMaterials.Length;slot++)
            {string name=skin.sharedMaterials[slot].name.Replace("NEON rider ","").Replace(" (Instance)","");if(name!="Skin_Warm"&&name!="Hair_Chestnut")continue;
                skin.GetPropertyBlock(block,slot);foreach(string key in new[]{"_Color","_EmissionColor","_RimCyan","_RimMagenta"})colors.Add(block.GetColor(key));}
            return colors.ToArray();
        }
        static void NativeReplayPose(MetroHighlightView view,MetroRunHighlights.Sample sample)
        {
            Require(Vector3.Distance(view.Rider.localPosition,sample.Rider.Position)<.001f&&Quaternion.Angle(view.Rider.localRotation,sample.Rider.Rotation)<.1f&&
                Vector3.Distance(view.Body.localPosition,sample.Body.Position)<.001f&&Quaternion.Angle(view.Board.localRotation,sample.Board.Rotation)<.1f,"Native private view did not apply recorded rider/body/board pose");
            for(int i=0;i<13;i++)Require(Vector3.Distance(view.Bones[i].localPosition,sample.Bones[i].Position)<.001f&&Quaternion.Angle(view.Bones[i].localRotation,sample.Bones[i].Rotation)<.1f,
                "Native private view bone differs from actual recorded pose: "+i);
        }
        void Capture(string name)
        {
            Flush();var camera=game.presentation.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();
            var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float plane=canvas.planeDistance,aspect=camera.aspect;
            var old=camera.targetTexture;var active=RenderTexture.active;var target=new RenderTexture(430,860,24);var bitmap=new Texture2D(430,860,TextureFormat.RGB24,false);
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;camera.aspect=.5f;camera.targetTexture=target;Flush();camera.Render();RenderTexture.active=target;
                bitmap.ReadPixels(new Rect(0,0,430,860),0,0);bitmap.Apply();string path=Path.Combine(Path.GetDirectoryName(reportPath),"street-"+name+".png");Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,bitmap.EncodeToPNG());captures.Add(path);
            }
            finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.aspect=aspect;camera.targetTexture=old;RenderTexture.active=active;target.Release();Destroy(target);Destroy(bitmap);Flush();}
        }
        // Actual rule driver copied from the current S5 acceptance, no UnityEditor calls.
        static void FinalLane(MetroRun run,int lane)
        {if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target!=lane)run.Move(lane>run.Target?1:-1);}
        static void FinalSafe(MetroRun run)
        {
            var patterns=MetroProductCatalog.CareerPatterns(run.Definition.CareerIndex);
            int chunk=Math.Min(patterns.Count-1,(int)(run.Distance/MetroChunkCatalog.Length));
            int lane=MetroChunkCatalog.Descriptor(patterns[chunk]).SafeLaneAt(run.Distance%MetroChunkCatalog.Length);
            FinalLane(run,lane);
            foreach(var item in run.Items)
            {
                if(item.lane!=lane)continue;float ahead=item.z-run.Distance;
                if((item.kind==ItemKind.Tunnel||item.kind==ItemKind.Overhead)&&ahead<=run.CurrentSpeed*.20f&&ahead>run.CurrentSpeed*.20f-.6f)run.Duck();
                if((item.kind==ItemKind.Barrier||item.kind==ItemKind.LuggageCart)&&ahead<=run.CurrentSpeed*.30f&&ahead>.9f)run.Jump();
            }
        }
        sealed class FinalInput
        {
            public int Stage;
            public bool Caught;
            public void Drive(MetroRun run,int index)
            {
                if(index==9)Wall(run);
                else if(index==10)Manual(run);
                else Pulse(run);
            }
            void Wall(MetroRun run)
            {
                if(Stage==0)
                {
                    FinalLane(run,1);
                    if(run.Distance>=25&&run.Distance<28)run.Duck();
                    if(run.Distance>=33.8f){Require(run.Jump(),"Final-wall duck-to-jump rejected");Stage=1;}
                }
                else if(Stage==1)
                {
                    Caught|=run.WallRiding;
                    if(run.CleanWallRideLandings>0){Require(Caught&&run.WallRideDistance>=6,"Wall final lacked real >=6m ride");Stage=2;}
                    else Require(run.Distance<61,"Wall final missed catch/landing before next barrier");
                }
                else FinalSafe(run);
            }
            void Manual(MetroRun run)
            {
                if(Stage==0)
                {
                    FinalLane(run,-1);
                    if(run.Distance>=20){Require(run.Jump(),"Final-manual rail approach jump rejected");Stage=1;}
                }
                else if(Stage==1)
                {
                    Caught|=run.Grinding;
                    if(run.CleanGrindLandings>0){Require(Caught&&run.BeginManual(),"Final-manual real grind landing did not begin manual");Stage=2;}
                    else Require(run.Distance<60,"Manual final missed real grind landing");
                }
                else if(Stage==2)
                {if(run.CurrentManualDistance>=3.3f){run.EndManual();Stage=3;}}
                else if(Stage==3)
                {if(run.CleanManuals>0)Stage=4;else Require(run.Distance<65,"Manual final failed deferred release award");}
                else FinalSafe(run);
            }
            void Pulse(MetroRun run)
            {
                switch(Stage)
                {
                    case 0:
                        FinalLane(run,1);
                        if(run.Distance>=48){Require(run.Jump(),"Pulse final ramp-to-rail jump rejected");Stage=1;}
                        break;
                    case 1:
                        Caught|=run.Grinding;
                        if(run.Distance>=65){Require(Caught&&run.Grinding&&run.Jump(),"Pulse final did not jump from actual high rail");Stage=2;}
                        break;
                    case 2:
                        if(run.CleanGrindLandings>0){Require(run.Grounded&&run.BeginManual(),"Pulse final clean grind landing manual rejected");Stage=3;}
                        else Require(run.Distance<83,"Pulse final first real landing missed");
                        break;
                    case 3:
                        if(run.CurrentManualDistance>=3.3f){run.EndManual();Stage=4;}
                        break;
                    case 4:
                        if(run.Distance>=85.3f){Require(run.CleanManuals==1&&run.Jump(),"Pulse final upper-platform exit jump rejected");Stage=5;}
                        break;
                    case 5:
                        if(run.Grounded){Require(run.Surface<0&&run.BeginManual(),"Pulse final true platform-to-floor landing manual rejected");Stage=6;}
                        else Require(run.Distance<103,"Pulse final floor landing missed");
                        break;
                    case 6:
                        // The real105m power gate interrupts a held manual. Release
                        // deliberately before it; paused card time preserves Pulse.
                        if(run.Manualing&&run.Distance>=102.5f)run.EndManual();
                        if(run.CleanManuals>=2){Require(!run.Manualing&&run.LastManualExit==MetroManualExit.Release,"Pulse final second manual did not finish before the real card gate");Stage=7;}
                        break;
                    case 7:
                        FinalLane(run,-1);
                        if(run.Distance>=151.5f){Require(run.Target==-1&&Mathf.Abs(run.X+1)<.001f&&run.Jump(),"Pulse final second-chunk hazard jump rejected");Stage=8;}
                        break;
                    case 8:
                        if(run.Grounded){Require(run.PulseBest>=5,"Pulse final genuine series failed5-link target");Stage=9;}
                        else Require(run.Distance<168,"Pulse final last hazard landing missed");
                        break;
                    default:FinalSafe(run);break;
                }
            }
        }
    }
}
#endif
