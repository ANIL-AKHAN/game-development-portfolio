#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift
{
    // OFF-ASSETS native draft: no registration, mute, profile or I/O on normal boot.
    public sealed class MetroExpansionSmoke : MonoBehaviour
    {
        readonly List<string> checks=new List<string>(),errors=new List<string>(),captures=new List<string>();
        readonly List<string> pending=new List<string>();
        MetroGame game;MetroLivingStation living;string reportPath,profileDirectory;
        int expectedWallet=19,verifiedSettlements;float simulatedSeconds;
        [Serializable] sealed class Report
        {
            public string unityVersion,utc,platform,ProfileDirectory,scope;
            public bool success,batchMode,beforeSceneMuteApplied;
            public int verifiedSettlements,isolatedWallet;
            public float simulatedSeconds;
            public string[] checks,errors,pending,captures;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            // The batch and explicit opt-in checks precede every harness side effect.
            if(!Application.isBatchMode)return;
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"--metro-expansion-smoke-report");
            if(index<0||index+1>=args.Length)return;
            var target=UnityEngine.Object.FindAnyObjectByType<MetroGame>();if(target)target.QaMode=true;
            var harness=new GameObject("Expansion native acceptance").AddComponent<MetroExpansionSmoke>();
            harness.game=target;harness.reportPath=Path.GetFullPath(args[index+1]);
            Application.runInBackground=true;
        }
        IEnumerator Start()
        {
            Application.logMessageReceived+=Log;for(int i=0;i<4;i++)yield return null;
            try
            {
                Expect(game&&game.Product&&game.presentation&&Application.version=="1.5.0","Packaged approved1.5.0 game scene and product session load");
                Expect(Application.isBatchMode&&MetroAudioPolicy.BatchBeforeSceneLoadApplied&&AudioListener.volume==0,"Native batch audio is silent before scene and runtime sources");
                Expect(game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>().Any(s=>s.bones.Length==13&&s.sharedMesh&&s.sharedMesh.vertexCount>1000),"Packaged articulated approved13-bone model is present");
                profileDirectory=Path.Combine(Path.GetTempPath(),"MetroDrift-Expansion-QA-"+Guid.NewGuid().ToString("N"));
                game.Product.UseTestStore(profileDirectory,"{\"wallet\":19,\"best\":11}");
                living=game.presentation.GetComponent<MetroLivingStation>();
                TestGrind();TestMovingBody();TestBranch(false);TestBranch(true);TestLiving();TestGhost();
                Expect(errors.Count==0,"Packaged expansion smoke emitted no Unity error/exception/assertion");
            }
            catch(Exception exception){errors.Add(exception.ToString());}
            Application.logMessageReceived-=Log;
            bool success=errors.Count==0&&pending.Count==0;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath,JsonUtility.ToJson(new Report{unityVersion=Application.unityVersion,utc=DateTime.UtcNow.ToString("o"),
                    platform=Application.platform.ToString(),ProfileDirectory=profileDirectory,scope="Opt-in packaged Windows U1-U6 scene/rule smoke; code presence is not execution evidence",
                    success=success,batchMode=Application.isBatchMode,beforeSceneMuteApplied=MetroAudioPolicy.BatchBeforeSceneLoadApplied,
                    verifiedSettlements=verifiedSettlements,isolatedWallet=expectedWallet,simulatedSeconds=simulatedSeconds,
                    checks=checks.ToArray(),errors=errors.ToArray(),pending=pending.ToArray(),captures=captures.ToArray()},true));
            }
            catch(Exception exception){Debug.LogError("Expansion smoke report write failed: "+exception);success=false;}
            // Do not remove the GUID store before quit callbacks finish; coordinator cleans after process exit.
            Application.Quit(success?0:1);
        }
        MetroRunDefinition Fixture(RouteItem[] items,float[] powers=null,int family=0)=>new MetroRunDefinition(
            MetroProductCatalog.LevelId(0),"Native expansion fixture",MetroMode.Career,0,family,150,0,items,powers??Array.Empty<float>());
        void Begin(MetroRunDefinition definition){game.StartProductRun(definition);Flush();}
        void Tick(){float before=game.Run.Time;game.Advance(1f/120);simulatedSeconds+=Mathf.Max(0,game.Run.Time-before);Flush();}
        void To(float distance)
        {
            int guard=120*90;while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<distance&&guard-->0)Tick();
            Expect(guard>0&&game.Run.Phase==RunPhase.Running,"Real native Step reaches "+distance+"m without failure: "+game.Run.Reason);
        }
        void TestGrind()
        {
            Begin(Fixture(new[]{new RouteItem{kind=ItemKind.GrindRail,lane=0,z=20,length=24,height=.55f,instanceId=71001,templateIndex=-1}}));
            To(16.5f);Expect(game.Run.Jump(),"Native rail approach accepts a genuine jump");
            int guard=360;while(game.Run.Phase==RunPhase.Running&&!game.Run.Grinding&&guard-->0)Tick();
            Expect(game.Run.Grinding&&game.Run.GrindEntries==1&&game.Run.GrindBonusScore==0,"Native descending jump catches the real rail without early reward");
            Capture("grind");guard=600;while(game.Run.Phase==RunPhase.Running&&(game.Run.Grinding||!game.Run.Grounded)&&guard-->0)Tick();
            Expect(guard>0&&game.Run.CleanGrindLandings==1&&game.Run.GrindBonusScore==25&&game.Run.PulseBest>=1&&game.Run.PulseBonusScore>=10&&game.Run.Chips==0,
                "Native genuine rail-to-ground landing pays one score-only grind and Pulse action");
            int bonus=game.Run.GrindBonusScore;To(58);Expect(game.Run.GrindBonusScore==bonus&&game.Run.CleanGrindLandings==1,"Native grounded travel never repeats rail reward");Settle();
        }
        void TestMovingBody()
        {
            var item=new RouteItem{kind=ItemKind.MovingTrain,lane=0,z=40,height=2.8f,length=50,instanceId=91001,templateIndex=-1};
            Begin(Fixture(new[]{item}));var pose=MetroDynamicCatalog.Pose(game.Run,game.Run.Items.Single(),game.Run.Time);To(24);
            var current=MetroDynamicCatalog.Pose(game.Run,game.Run.Items.Single(),game.Run.Time);
            Expect(current.Z<pose.Z,"Packaged dynamic train advances in active time");
            var pooled=game.presentation.transform.Find("Pooled route views");var view=pooled.GetComponentsInChildren<MetroDynamicView>().Single(v=>v.BaseHeight>2);
            Expect(Mathf.Abs(view.transform.position.z-(current.Z-game.Run.Distance)*game.presentation.distanceScale)<.002f,"Packaged visible train agrees with collision pose");
            Capture("moving-train");int guard=120*15;while(game.Run.Phase==RunPhase.Running&&guard-->0)Tick();
            Expect(game.Run.Phase==RunPhase.Result&&game.Run.EndReason==MetroEndReason.Collision&&game.Run.Items.Single().hit,"Native real moving train contact ends the run");Settle();
            Begin(Fixture(new[]{item}));var safeItem=game.Run.Items.Single();Expect(game.Run.Move(1),"Native dynamic safe-lane input accepted");To(110);Expect(game.Run.Phase==RunPhase.Running&&!safeItem.hit,"Native safe lane survives moving train geometry");Settle();
        }
        void TestBranch(bool technical)
        {
            int revision=MetroProductCatalog.Endless(game.route,1).RouteRevision;
            int seed=1;while(seed<10000&&MetroChunkCatalog.PatternAt(seed,0,revision)!=9)seed++;
            Expect(seed<10000,"A reproducible packaged branch seed exists");
            Begin(new MetroRunDefinition("native-branch","Native branch",MetroMode.Endless,-1,0,float.PositiveInfinity,0,Array.Empty<RouteItem>(),Array.Empty<float>(),seed,200,240,game.route.firstSpeed,routeRevision:revision));
            Expect(game.Run.Move(technical?1:-1),"Native branch approach input accepted");To(60);
            Expect(game.Run.ActiveBranchPath==(technical?2:1)&&game.Run.ActiveBranchChunk==0,"Native branch locks stable chosen path identity");
            Expect(technical?game.Run.Y>.7f:game.Run.Y<.1f,"Native technical ramp and safe ground have different physical surfaces");
            if(technical)Expect(!game.Run.Move(-1),"Native technical branch prevents crossing the physical divider");
            Capture(technical?"branch-technical":"branch-safe");To(97);
            Expect(game.Run.ActiveBranchPath==0&&game.Run.LastBranchPath==(technical?2:1)&&game.Run.LastBranchChunk==0&&
                (technical?game.Run.TechnicalBranchesCompleted:game.Run.SafeBranchesCompleted)==1,"Native selected fork merges and records exactly once");Settle();
        }
        void TestLiving()
        {
            Expect(living&&living.Passengers.Length==6&&living.Trains.Length==2&&living.SourceCount==2&&living.Announcements.Length==3,"Packaged living station retains6NPC/2train/2source/3clip budgets");
            Expect(living.Passengers.All(p=>p.Root&&p.Root.GetComponentsInChildren<Collider>(true).Length==0)&&living.Trains.All(t=>t.Root&&t.Root.GetComponentsInChildren<Collider>(true).Length==0),"Packaged decorative actors have no colliders");
            foreach(var clip in living.Announcements){var samples=new float[clip.samples];Expect(clip&&clip.channels==1&&clip.GetData(samples,0)&&samples.Any(s=>Mathf.Abs(s)>.00001f),"Packaged announcement "+clip.name+" has genuine nonzero PCM");}
            // Controlled component callback fixture. This is not an OS-focus or device-input test.
            // A headless host may begin unfocused; establish a known foreground state before counting the next run's entry.
            living.SendMessage("OnApplicationFocus",true);living.SendMessage("OnApplicationPause",false);Flush();
            Expect(AudioListener.volume==0,"Controlled native foreground callback fixture preserves batch listener silence");
            int request=living.AnnouncementRequests;Begin(Fixture(Array.Empty<RouteItem>(),new[]{22f}));
            Expect(living.VisiblePassengers==6&&living.VisibleTrains==2&&living.AnnouncementRequests==request+1,"Packaged Kadikoy entry activates bounded actors and one announcement");
            var joint=living.Passengers[0].Joints.First(j=>j.Role=="ThighL");var rest=joint.Bone.localRotation;To(8);
            Expect(Quaternion.Angle(rest,joint.Bone.localRotation)>.1f,"Native passenger actually articulates during real simulation");
            game.Pause();Flush();float time=game.Run.Time;var roots=Roots();var bones=Bones();
            for(int i=0;i<120;i++)Tick();
            Expect(game.Run.Time==time&&roots.SequenceEqual(Roots())&&bones.SequenceEqual(Bones())&&living.AudioPaused,"Native pause freezes actors and sources");
            game.Action();for(int i=0;i<365;i++)Tick();while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<22.1f)Tick();
            Expect(game.Run.Phase==RunPhase.PowerChoice,"Native real checkpoint opens power cards");time=game.Run.Time;roots=Roots();bones=Bones();
            for(int i=0;i<120;i++)Tick();
            Expect(game.Run.Time==time&&roots.SequenceEqual(Roots())&&bones.SequenceEqual(Bones())&&living.AudioPaused,"Native card selection freezes living actors and sources");
            game.powerButtons[0].onClick.Invoke();Flush();var audio=game.GetComponent<MetroAudioFeedback>();float music=audio.MusicVolume,sfx=audio.SfxVolume;
            audio.SetVolumes(.3f,.6f,false);Flush();
            Expect(Mathf.Abs(living.AnnouncementSource.volume-.27f)<.0001f&&Mathf.Abs(living.TrainSource.volume-.036f)<.0001f,"Native announcements follow SFX while train bed follows Music");
            audio.SetVolumes(music,sfx,false);Flush();for(int i=0;i<200;i++)Flush();
            Expect(living.AnnouncementRequests==request+1&&AudioListener.volume==0,"Native repeated sync does not spam announcements and remains batch-muted");
            Capture("living-station");Settle();
        }
        Vector3[] Roots()=>living.Passengers.Select(p=>p.Root.localPosition).Concat(living.Trains.Select(t=>t.Root.localPosition)).ToArray();
        Quaternion[] Bones()=>living.Passengers.SelectMany(p=>p.Joints).Select(j=>j.Bone.localRotation).ToArray();
        void TestGhost()
        {
            var controller=game.Ghost;Expect(controller&&controller.UsesTestStore,"Native ghost uses the same explicitly isolated QA store");
            var template=controller.Template;var original=MetroGhostController.FindSkin(game.presentation);
            Expect(template&&template.Bones.Length==13&&template.Skin.bones.Length==13&&template.Skin.rootBone&&template.Skin.rootBone.IsChildOf(template.Body),"Native ghost owns its complete13-bone root/skin");
            Expect(template.Bones.All(bone=>bone&&bone.IsChildOf(template.Body)&&!original.bones.Contains(bone)),"Native ghost bones never alias actual player bones");
            Expect(template.GetComponentsInChildren<Renderer>(true).Length==2&&template.Skin.sharedMesh.subMeshCount==1&&
                template.BoardRenderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount==1&&template.Skin.sharedMaterial==template.BoardRenderer.sharedMaterial,
                "Native ghost has exactly two renderers sharing one material and one submesh each");
            Expect(template.Skin.sharedMaterial.shader.name=="MetroDrift/PersonalGhost"&&template.Skin.sharedMaterial.shader.isSupported&&template.Skin.sharedMaterial.color.a>0&&template.Skin.sharedMaterial.color.a<.5f,
                "Native ghost retains the packaged translucent shader variant");
            Expect(template.GetComponentsInChildren<Collider>(true).Length==0&&template.GetComponentsInChildren<Rigidbody>(true).Length==0&&
                template.GetComponentsInChildren<Joint>(true).Length==0&&template.GetComponentsInChildren<AudioSource>(true).Length==0&&
                template.GetComponentsInChildren<AudioListener>(true).Length==0&&template.GetComponentsInChildren<Animator>(true).Length==0&&
                template.GetComponentsInChildren<Animation>(true).Length==0&&template.GetComponentsInChildren<Light>(true).Length==0&&
                template.GetComponentsInChildren<MonoBehaviour>(true).All(component=>component==template),"Native ghost carries no gameplay, physics, animator or audio components");
            int revision=MetroProductCatalog.Endless(game.route,1).RouteRevision;
            int seed=1;while(seed<10000&&MetroChunkCatalog.PatternAt(seed,0,revision)!=9)seed++;
            Expect(seed>0&&seed<10000,"Native ghost uses an explicit reproducible Endless seed instead of a new random Home run");
            // Use the real catalog definition: custom QA definitions must never masquerade as compatible menu records.
            Begin(MetroProductCatalog.Endless(game.route,seed));Expect(game.Run.Move(-1),"Native recording takes the safe left branch");
            To(100);int score=game.Run.Score;float distance=game.Run.Distance;
            game.EndProductRun();Flush();
            Expect(controller.SavedNewBest&&controller.Recording.FinalScore==score&&controller.Recording.FinalDistance==distance&&controller.Recording.BoneNames.Length==13,
                "Native actual catalog run saves earned score and posed personal record after real ending");
            Settle();
            var reference=MetroGhostStore.ForDefinition(profileDirectory,game.Run.Definition).Load(MetroMode.Endless,-1);
            Expect(reference!=null&&reference.Seed==seed&&reference.DefinitionId==MetroProductCatalog.Endless(game.route,seed).Id&&reference.FinalScore==score&&reference.Frames.Count>1,
                "Native compatible Endless record reloads from a fresh bounded store instance");
            game.Product.OpenHome();game.Product.HomeGhostButton.onClick.Invoke();Flush();
            Expect(game.Product.GhostScreen.activeInHierarchy&&game.Product.GhostRaceButtons[0].interactable,"Native real Home record menu exposes the saved Endless slot");Capture("ghost-menu");
            game.Product.StartGhostRace(0);Flush();
            Expect(controller.Reference!=null&&game.Run.Definition.Seed==seed&&game.Run.Definition.Id==reference.DefinitionId,"Native record menu restarts the nondefault compatible seed");
            Expect(game.Run.Move(1),"Native ghost race takes a separated right lane");To(20);
            var live=game.presentation.GetComponentsInChildren<MetroGhostView>(true).Single(view=>view!=controller.Template);
            Expect(controller.ComparisonAvailable&&controller.ScoreDelta==game.Run.Score-controller.Reference.ScoreAtDistance(game.Run.Distance),
                "Native live score delta uses actual same-distance earned scores");
            Expect(live.gameObject.activeInHierarchy&&!live.OverlappingPlayer,"Native separated ghost is visibly rendered before the branch decision");Capture("personal-ghost");
            game.Pause();Flush();int count=controller.Recording.Frames.Count;float time=game.Run.Time;Vector3 replayPosition=live.transform.position;
            for(int i=0;i<120;i++)Tick();
            Expect(game.Run.Time==time&&controller.Recording.Frames.Count==count&&live.transform.position==replayPosition,"Native pause freezes recording samples and actual replay avatar");
            game.Action();for(int i=0;i<365;i++)Tick();To(60);
            Expect(game.Run.ActiveBranchPath==2&&!live.gameObject.activeInHierarchy,"Native different physical branch hides the incompatible reference avatar");
            To(100);while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<105.1f)Tick();
            Expect(game.Run.Phase==RunPhase.PowerChoice,"Native ghost race reaches the real105m power checkpoint");time=game.Run.Time;count=controller.Recording.Frames.Count;
            for(int i=0;i<120;i++)Tick();
            Expect(game.Run.Time==time&&controller.Recording.Frames.Count==count&&!controller.ComparisonAvailable&&!live.gameObject.activeInHierarchy,
                "Native cards freeze recording and never invent comparison after the100m reference ends");
            game.powerButtons[0].onClick.Invoke();Flush();Settle();
        }
        void Settle()
        {
            int chips=game.Run.Chips;long issuedTicket=game.Product.Profile.IssuedSequence;
            if(game.Run.Phase!=RunPhase.Result)game.Run.Abort();game.Advance(0);Flush();
            expectedWallet+=chips;
            int diskWallet=new MetroProfileStore(profileDirectory).Load().Wallet;
            bool applied=game.Product.LastSettlement!=null&&game.Product.LastSettlement.Applied;
            Expect(game.Run.Paid&&game.Product.SaveConfirmed&&applied&&diskWallet==expectedWallet,
                "Native isolated result settles and reloads real wallet once; paid="+game.Run.Paid+" save="+game.Product.SaveConfirmed+
                " applied="+applied+" diskWallet="+diskWallet+" expectedWallet="+expectedWallet+
                " ticket="+issuedTicket+" settledSequence="+game.Product.Profile.SettledSequence+
                " definition="+game.Run.Definition.Id+" runId="+game.Run.Id);verifiedSettlements++;
            game.Advance(0);Expect(new MetroProfileStore(profileDirectory).Load().Wallet==expectedWallet,"Native repeated result observation does not double-pay");
        }
        void Flush(){game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();game.SendMessage("UpdateUI");Canvas.ForceUpdateCanvases();}
        void Expect(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);}
        void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
        void Capture(string suffix)
        {
            Flush();var camera=game.presentation.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();
            var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float plane=canvas.planeDistance,aspect=camera.aspect;
            var old=camera.targetTexture;var active=RenderTexture.active;var target=new RenderTexture(430,860,24);var bitmap=new Texture2D(430,860,TextureFormat.RGB24,false);
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;camera.aspect=.5f;
                camera.targetTexture=target;Flush();camera.Render();RenderTexture.active=target;bitmap.ReadPixels(new Rect(0,0,430,860),0,0);bitmap.Apply();
                string path=Path.Combine(Path.GetDirectoryName(reportPath),"expansion-"+suffix+".png");Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,bitmap.EncodeToPNG());captures.Add(path);
            }
            finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.aspect=aspect;camera.targetTexture=old;RenderTexture.active=active;target.Release();Destroy(target);Destroy(bitmap);Flush();}
        }
    }
}
#endif
