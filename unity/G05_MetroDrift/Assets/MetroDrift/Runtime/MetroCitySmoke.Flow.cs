// Opt-in packaged1.5 acceptance. Normal launch never creates this runner.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace MetroDrift
{
    public sealed partial class MetroCitySmoke
    {
        string flowPhotoRoot,flowProfileDirectory;

        // The parent runner must flatten this enumerator under its exception guard.
        // All stores remain private at quit; never RestoreDefaultStore here.
        IEnumerator FlowChecks()
        {
            var original=game.route;MetroRoute fixture=null;
            string photosBefore=FlowProtectedFiles(Path.Combine(Application.persistentDataPath,"MetroPhotos"));
            try
            {
                U(Application.isBatchMode&&game.QaMode&&AudioListener.volume==0,
                    "Native flow gates require explicit opt-in batch QA and silent listener");
                U(Screen.width>=320&&Screen.height>=568&&Screen.height>Screen.width,
                    "Native flow raster uses a real configured portrait Windows viewport, "+Screen.width+"x"+Screen.height+"; not a phone");
                End();fixture=Object.Instantiate(original);fixture.name="Native flow authored12m fixture";
                fixture.firstSpeed=fixture.secondSpeed=12;fixture.accelerationAt=float.MaxValue;game.route=fixture;
                var styles=FlowMoveStyles();while(styles.MoveNext())yield return styles.Current;
                var photo=FlowPhotos();while(photo.MoveNext())yield return photo.Current;
                var transfer=FlowTransfers();while(transfer.MoveNext())yield return transfer.Current;
                U(FlowProtectedFiles(Path.Combine(Application.persistentDataPath,"MetroPhotos"))==photosBefore,
                    "Native flow photo captures/albums leave normal photo SHA and mtime unchanged");
                U(AudioListener.volume==0,"Native style/photo/transfer events remain batch silent");
            }
            finally
            {
                if(game&&game.Product)
                {
                    game.Product.ClosePhotoMode();game.Product.PhotoMode.RestorePlayerStore();
                    End();game.route=original;game.StartRun();Flush();
                }
                if(fixture)Object.Destroy(fixture);
            }
        }

        IEnumerator FlowMoveStyles()
        {
            flowProfileDirectory=Store("E4-move-styles");var p=game.Product;var view=game.presentation;
            U(p.Profile.SelectedMoveStyle==MetroMoveStyleCatalog.Automatic,
                "Native legacy profile defaults missing movement style to automatic");
            string canonical=null;
            foreach(int index in new[]{1,2,3,0})
            {
                p.OpenGarage();Require(p.GarageMoveStyleButton.IsActive()&&p.GarageMoveStyleButton.IsInteractable(),"Native movement style entry inactive");
                p.GarageMoveStyleButton.onClick.Invoke();foreach(var frame in FlowFrames())yield return frame;
                var button=p.MoveStyleButtons[index];Require(button.IsActive()&&button.IsInteractable(),"Native intended style row unavailable");
                string live=FlowMotion(game.Run);button.onClick.Invoke();string id=MetroMoveStyleCatalog.Id(index);
                Require(p.MoveStylePreview&&p.MoveStylePreview.Board,"Native style preview not created");
                var previewStart=p.MoveStylePreview.Board.localRotation;
                foreach(var frame in FlowDelay(.35f))yield return frame;
                var skin=p.MoveStylePreview.Rider.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x=>x.bones.Length==13);
                U(p.MoveStyleScreen.activeInHierarchy&&p.Profile.SelectedMoveStyle==id&&
                    new MetroProfileStore(flowProfileDirectory).Load().SelectedMoveStyle==id&&
                    p.MoveStyleSelectedLabel.text.Contains(MetroMoveStyleCatalog.Title(index)),
                    "Native actual style row selects, labels and persists "+id);
                U(p.MoveStylePreview.Visible&&p.MoveStylePreview.Texture&&skin&&skin.sharedMesh.vertexCount>1000&&
                    p.MoveStylePreview.Rider!=view.rider&&p.MoveStylePreview.MaxFootError<.01f&&
                    Quaternion.Angle(previewStart,p.MoveStylePreview.Board.localRotation)>.01f&&FlowMotion(game.Run)==live,
                    "Native private13-bone actual-mesh preview animates planted feet without changing live rules: "+id);
                FlowCapture("style-"+id);
                p.MoveStyleBackButton.onClick.Invoke();p.UseTestStore(flowProfileDirectory);p.OpenGarage();
                U(p.Profile.SelectedMoveStyle==id,"Native profile reload retains selected style: "+id);
                var wall=new RouteItem{kind=ItemKind.WallRide,lane=1,z=28,height=.8f,length=32,instanceId=1900,templateIndex=-1};
                game.StartProductRun(FlowDefinition("Native style physical invariance",new[]{wall},1));
                game.Move(1);FlowTo(21,60);game.Jump();FlowUntil(()=>game.Run.WallRiding,60);FlowTo(36,60);
                int expected=MetroMoveStyleCatalog.Variant(id,(int)((wall.instanceId%3+game.Run.WallRideEntries%3)%3));
                U(view.WallStyleActive&&view.WallStyleVariant==expected&&view.WallStyleSupportError<.001f&&view.MaxFootError()<.01f,
                    "Native chosen "+id+" reaches the actual wall with mesh support and planted feet");
                string selected=p.Profile.SelectedMoveStyle;p.OpenMoveStyles();
                U(!p.CanChooseMoveStyle&&!p.MoveStyleScreen.activeInHierarchy&&!p.ChooseMoveStyle(MetroMoveStyleCatalog.Id((index+1)%4))&&
                    p.Profile.SelectedMoveStyle==selected,"Native active paid run rejects style menu and midrun selection: "+id);
                FlowUntil(()=>!game.Run.WallRiding,60);FlowUntil(()=>game.Run.Grounded,60);
                string actual=FlowMotion(game.Run);if(canonical==null)canonical=actual;
                U(actual==canonical&&game.Run.WallRideBonusScore==30&&game.Run.CleanTransfers==0,
                    "Native identical real wall inputs preserve canonical physics and scoring across style "+id);
                End();
            }
            p.OpenMoveStyles();string blocked=new MetroProfileStore(flowProfileDirectory).PrimaryPath+".tmp";
            Require(!File.Exists(blocked)&&!Directory.Exists(blocked)&&Path.GetDirectoryName(Path.GetFullPath(blocked))==Path.GetFullPath(flowProfileDirectory),
                "Native style obstruction escaped private store");
            string before=p.Profile.ToJson();Directory.CreateDirectory(blocked);
            try{p.MoveStyleButtons[1].onClick.Invoke();U(p.Profile.ToJson()==before&&new MetroProfileStore(flowProfileDirectory).Load().SelectedMoveStyle==MetroMoveStyleCatalog.Automatic,
                "Native actual style callback rolls back its selection on blocked profile IO");}
            finally{Directory.Delete(blocked);}
            completed.Add("move-styles");
        }

        IEnumerator FlowPhotos()
        {
            flowProfileDirectory=Store("E4-photo");var p=game.Product;var mode=p.PhotoMode;
            flowPhotoRoot=Path.Combine(Path.GetTempPath(),"MetroDrift-Photo-QA-"+Guid.NewGuid().ToString("N"));
            Require(mode.UseTestDirectory(flowPhotoRoot),"Native app photo QA root rejected");
            U(!Directory.Exists(Path.Combine(flowPhotoRoot,"MetroPhotos"))&&p.UsesTestStore,
                "Native photo root is lazy, app-private and isolated behind QaMode plus private profile");
            game.StartProductRun(FlowDefinition("Native genuine paused photo",Array.Empty<RouteItem>(),1));
            FlowTo(6,60);game.Jump();for(int i=0;i<8;i++)Tick(60);game.Pause();Flush();
            foreach(var frame in FlowFrames())yield return frame;
            var camera=game.presentation.followCamera;var position=camera.transform.position;var rotation=camera.transform.rotation;float fov=camera.fieldOfView;
            string frozen=FlowFrozen();Require(p.PhotoEntryButton.IsActive()&&p.PhotoEntryButton.IsInteractable(),"Native paused photo entry hidden");
            p.PhotoEntryButton.onClick.Invoke();foreach(var frame in FlowFrames())yield return frame;
            Require(mode.OwnsCurrentRun&&game.Run.Phase==RunPhase.Paused,"Native photo callback did not own paused run");
            var initial=camera.transform.position;p.PhotoYawRight.onClick.Invoke();p.PhotoZoomIn.onClick.Invoke();
            foreach(var frame in FlowFrames())yield return frame;
            U(Vector3.Distance(initial,camera.transform.position)>.2f&&mode.Yaw>0&&mode.Distance<6.8f&&FlowFrozen()==frozen,
                "Native actual photo orbit/zoom controls move only the frozen world camera");
            FlowInteractiveHud();p.PhotoResetButton.onClick.Invoke();foreach(var frame in FlowFrames())yield return frame;
            var off=FlowSavePhoto("photo-world");p.PhotoHudButton.onClick.Invoke();
            foreach(var frame in FlowDelay(.30f))yield return frame;
            FlowInteractiveHud();var on=FlowSavePhoto("photo-hud");
            U(FlowDifference(off,on,10)>100&&FlowFrozen()==frozen,
                "Native HUD export changes real PNG pixels while time, score, ticket, ghost and highlight stay frozen");
            FlowCapture("photo-camera");p.PhotoAlbumButton.onClick.Invoke();foreach(var frame in FlowFrames())yield return frame;
            U(p.PhotoAlbumScreen.activeInHierarchy&&p.PhotoEntries.Length==2&&p.PhotoAlbumImage.texture&&p.PhotoAlbumTextureCount==1,
                "Native actual album opens both app-owned photos with one decoded image");FlowCapture("photo-album");
            string ownedBefore=FlowProtectedFiles(mode.Store.DirectoryPath);string selected=p.PhotoEntries[p.AlbumIndex].Name;
            string selectedPath=Path.Combine(mode.Store.DirectoryPath,selected);p.PhotoDeleteButton.onClick.Invoke();
            foreach(var frame in FlowFrames())yield return frame;
            U(p.PhotoDeleteConfirmation.activeInHierarchy&&p.PendingPhotoDeleteName==selected&&File.Exists(selectedPath)&&
                !p.PhotoNextButton.interactable&&!p.PhotoPreviousButton.interactable&&!p.PhotoAlbumBackButton.interactable,
                "Native delete request freezes selected photo identity and requires explicit confirmation");
            FlowCapture("photo-delete-confirm");p.PhotoDeleteCancelButton.onClick.Invoke();
            U(FlowProtectedFiles(mode.Store.DirectoryPath)==ownedBefore&&p.PendingPhotoDeleteName==null,
                "Native actual delete cancel preserves all owned photo SHA and mtime");
            p.PhotoDeleteButton.onClick.Invoke();p.PhotoDeleteConfirmButton.onClick.Invoke();foreach(var frame in FlowFrames())yield return frame;
            U(!File.Exists(selectedPath)&&p.PhotoEntries.Length==1&&mode.Store.List().Length==1&&p.PhotoAlbumTextureCount==1,
                "Native actual delete confirmation removes only selected photo and refreshes bounded album");
            p.PhotoAlbumBackButton.onClick.Invoke();p.PhotoBackButton.onClick.Invoke();
            U(!mode.IsOpen&&game.Run.Phase==RunPhase.Paused&&Vector3.Distance(position,camera.transform.position)<.001f&&
                Quaternion.Angle(rotation,camera.transform.rotation)<.01f&&camera.fieldOfView==fov&&FlowFrozen()==frozen,
                "Native photo close restores exact paused camera and leaves canonical run/profile unchanged");
            string motion=FlowMotion(game.Run);game.actionButton.onClick.Invoke();FlowCountdown(motion,60);Tick(60);
            U(game.Run.Phase==RunPhase.Running&&game.Run.Time>0,"Native actual resume callback returns from countdown to normal running");
            End();mode.RestorePlayerStore();completed.Add("photo");
        }

        IEnumerator FlowTransfers()
        {
            flowProfileDirectory=Store("E4-transfer");var p=game.Product;var view=game.presentation;
            R(MetroProductCatalog.Endless(game.route,31).RouteRevision==3&&MetroDailyRoute.Create(game.route,MetroDailyRoute.DayKey(DateTime.UtcNow)).RouteRevision==2,
                "Packaged factory MODEL fixture chooses new Endless3 while retaining Daily2");
            var cue=view.GetComponent<MetroTransferCueView>();Require(cue,"Native transfer cue component missing");
            int originalCueCount=cue.CreatedRendererCount;
            foreach(int hz in new[]{30,60,120})foreach(int side in new[]{-1,1})
            {
                float origin=hz==60?120:0;var pair=FlowPair(side,origin);
                game.StartProductRun(FlowDefinition("Native actual linked transfer",pair,3));
                var events=new List<MetroRunEvent>();Action<MetroRunEvent> listener=events.Add;game.Run.EventRaised+=listener;
                try
                {
                    game.Move(side);if(origin>0)
                    {
                        FlowTo(origin-24,hz);
                        U(cue.VisiblePairs==1&&cue.PairAt(0)==pair[0].transferPairId&&pair[0].transferLaunchStart-game.Run.Distance>=59,
                            "Native real source/target guidance is already visible60m before linked launch, side"+side);
                        if(side<0){foreach(var frame in FlowFrames())yield return frame;FlowCapture("transfer-cue60m");}
                    }
                    FlowTo(origin+21,hz);game.Jump();FlowUntil(()=>game.Run.WallRiding,hz);FlowTo(origin+36,hz);
                    var feet=FlowFootAnchors();
                    U(cue.CreatedRendererCount==originalCueCount&&originalCueCount==12&&cue.CueRoot.GetComponentsInChildren<LineRenderer>(true).Length==12&&
                        cue.CueRoot.GetComponentsInChildren<Collider>(true).Length==0&&cue.VisiblePairs==1,
                        "Native actual transfer cues retain12 fixed lines and no gameplay colliders at "+hz+"Hz side"+side);
                    if(hz==60){foreach(var frame in FlowFrames())yield return frame;FlowFraming("wall side"+side);FlowCapture("transfer-wall-"+side);}
                    float sourceX=game.Run.X;int sourceTarget=game.Run.Target;
                    game.HoldManualBegin(Vector2.zero,false,1000);game.Jump();
                    Require(game.Run.TransferAirborne&&game.Run.TransferStarts==1&&game.Run.X==sourceX&&game.Run.Target==sourceTarget&&
                        !game.Run.TryCity180()&&!game.Run.BeginBoardslide(),
                        "Native wall Jump did not arm independently from steering");
                    game.Move(-side);Require(game.Run.Target==0,"Native explicit inward command failed");
                    FlowUntil(()=>game.Run.TransferProgress>=.45f,hz);
                    U(game.Run.TransferAirborne&&!game.Run.Grinding&&!game.Run.WallRiding&&game.Run.Y>.8f&&
                        view.TransferPoseEnvelope>.7f&&Quaternion.Angle(view.board.localRotation,Quaternion.identity)<35&&
                        FlowFootSupport(feet)<.02f&&view.MaxFootError()<.01f,
                        "Native actual ballistic gap uses controlled3D pop, planted deck anchors and no attached full flip at "+hz+"Hz side"+side);
                    if(hz==60){foreach(var frame in FlowFrames())yield return frame;FlowFraming("gap side"+side);FlowCapture("transfer-gap-"+side);}
                    if(hz==60&&side==1)
                    {
                        game.Pause();Flush();string frozen=FlowFrozen();string motion=FlowMotion(game.Run);
                        Require(p.PhotoMode.UseTestDirectory(flowPhotoRoot),"Native transfer photo root rejected");
                        p.PhotoEntryButton.onClick.Invoke();foreach(var frame in FlowFrames())yield return frame;
                        U(p.PhotoMode.OwnsCurrentRun&&game.Run.TransferAirborne&&FlowFrozen()==frozen,
                            "Native real transfer token, pose and physics freeze across photo entry and real frames");
                        p.PhotoYawRight.onClick.Invoke();foreach(var frame in FlowDelay(.30f))yield return frame;
                        FlowSavePhoto("transfer-paused-photo");FlowCapture("transfer-photo-camera");
                        U(FlowFrozen()==frozen,"Native transfer photo export/orbit cannot award score, tickets or highlights");
                        p.PhotoBackButton.onClick.Invoke();Require(game.Run.Phase==RunPhase.Paused&&game.Run.TransferActive,"Native transfer photo close lost frozen token");
                        game.actionButton.onClick.Invoke();FlowCountdown(motion,hz);p.PhotoMode.RestorePlayerStore();
                        game.HoldManualBegin(Vector2.zero,false,1000);
                    }
                    game.HoldManualUpdate(Vector2.zero,1000.4f);
                    FlowUntil(()=>game.Run.TransferRailAttached,hz);
                    U(game.Run.Grinding&&game.Run.GrindLane==0&&game.Run.TransferCatches==1&&FlowFootSupport(feet)<.02f&&
                        game.Run.TransferBonusScore==0&&game.Run.WallRideBonusScore==0&&game.Run.GrindBonusScore==0&&!game.Run.BeginBoardslide(),
                        "Native descending linked catch uses actual center rail, retains anchors and pays nothing early at "+hz+"Hz side"+side);
                    game.HoldManualUpdate(Vector2.zero,1001);
                    if(hz==60){foreach(var frame in FlowFrames())yield return frame;FlowFraming("catch side"+side);FlowCapture("transfer-catch-"+side);}
                    FlowUntil(()=>game.Run.CleanTransfers==1,hz);
                    U(game.Run.Grounded&&!game.Run.Grinding&&!game.Run.WallRiding&&game.Run.LastGrindExit==MetroGrindExit.RailEnd&&
                        game.Run.TransferBonusScore==60&&!game.Run.TransferActive&&game.Run.WallRideBonusScore==0&&game.Run.GrindBonusScore==0&&
                        events.Count(x=>x.Kind==MetroRunEventKind.TransferStarted)==1&&events.Count(x=>x.Kind==MetroRunEventKind.TransferCaught)==1&&
                        events.Count(x=>x.Kind==MetroRunEventKind.TransferLanded)==1&&events.All(x=>x.Kind!=MetroRunEventKind.WallRideLanded&&x.Kind!=MetroRunEventKind.GrindLanded)&&
                        events.Count(x=>x.Kind==MetroRunEventKind.PulseChanged)==1&&game.Run.PulseLastAction==MetroPulseAction.TransferLanding,
                        "Native real rail end and clean floor commit one60/onePulse without wall30+grind25 at "+hz+"Hz side"+side);
                    int target=game.Run.Target;game.HoldManualUpdate(new Vector2(300,300),1010);
                    U(game.Run.Target==target&&!game.Run.Boardsliding&&!game.Run.Manualing&&game.Run.BoardslideEntries==0&&game.Run.ManualEntries==0,
                        "Native hold accepted before/during transfer cannot carry into slide/manual or synthesize a stale lane swipe at "+hz+"Hz side"+side);
                    game.HoldManualEnd(true);
                    if(hz==60){foreach(var frame in FlowFrames())yield return frame;FlowFraming("floor side"+side);FlowCapture("transfer-floor-"+side);}
                    for(int i=0;i<hz;i++)Tick(hz);
                    U(game.Run.CleanTransfers==1&&game.Run.TransferBonusScore==60&&cue.CreatedRendererCount==originalCueCount,
                        "Native repeated real post-floor steps cannot repay transfer or grow cue pool at "+hz+"Hz side"+side);
                }
                finally{game.Run.EventRaised-=listener;End();}
            }
            completed.Add("transfer");
        }

        static MetroRunDefinition FlowDefinition(string title,RouteItem[] items,int revision)=>new MetroRunDefinition(
            MetroProductCatalog.LevelId(0),title,MetroMode.Career,0,0,340,0,items,Array.Empty<float>(),routeRevision:revision);
        static RouteItem[] FlowPair(int side,float origin)=>new[]{
            new RouteItem{kind=ItemKind.WallRide,lane=side,z=origin+28,height=.8f,length=32,instanceId=1900,templateIndex=-1,transferPairId=1900,transferLaunchStart=origin+36,transferLaunchEnd=origin+54},
            new RouteItem{kind=ItemKind.GrindRail,lane=0,z=origin+38,height=.55f,length=44,instanceId=1901,templateIndex=-1,transferPairId=1900,transferLaunchStart=origin+36,transferLaunchEnd=origin+54}};
        void FlowUntil(Func<bool> condition,int hz,int seconds=30)
        {int guard=hz*seconds;while(!condition()&&game.Run.Phase==RunPhase.Running&&guard-->0){Tick(hz);Require(game.presentation.MaxFootError()<.01f,"Native actual step foot IK error exceeded.01m");}Require(condition()&&guard>0,"Native flow stalled at "+game.Run.Distance+": "+game.Run.Reason);}
        void FlowTo(float distance,int hz)=>FlowUntil(()=>game.Run.Distance>=distance,hz);
        void FlowCountdown(string motion,int hz)
        {Require(game.Run.Phase==RunPhase.Countdown,"Native actual Resume button missed countdown");int guard=hz*4;while(game.Run.Phase==RunPhase.Countdown&&guard-->0){Tick(hz);Require(FlowMotion(game.Run)==motion,"Native countdown moved frozen physics/token");}U(guard>0&&game.Run.Phase==RunPhase.Running,"Native three-second countdown resumes without advancing active physics clock");}
        static IEnumerable FlowFrames(int count=3)
        {int first=Time.frameCount;while(Time.frameCount<first+count)yield return null;yield return new WaitForEndOfFrame();Require(Time.frameCount>=first+count,"Native real frames did not advance");}
        static IEnumerable FlowDelay(float seconds)
        {float began=Time.unscaledTime;while(Time.unscaledTime-began<seconds)yield return null;yield return new WaitForEndOfFrame();}
        static string FlowProtectedFiles(string directory)=>!Directory.Exists(directory)?"absent":Files(directory)+"\nMTIME\n"+
            string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal).Select(x=>Path.GetRelativePath(directory,x)+":"+File.GetLastWriteTimeUtc(x).Ticks));
        static string FlowMotion(MetroRun run)=>string.Join("|",run.Time,run.Distance,run.X,run.Y,run.VelocityY,run.Grounded,run.Target,run.Score,run.Chips,
            run.Jumps,run.Tricks,run.Landings,run.WallRideEntries,run.CleanWallRideLandings,run.WallRideBonusScore,run.GrindEntries,run.CleanGrindLandings,run.GrindBonusScore,
            run.PulseChain,run.PulseBonusScore,run.TransferState,run.TransferPairId,run.TransferSourceWallId,run.TransferTargetRailId,run.TransferSourceLane,
            run.TransferLaunchTime,run.TransferLaunchDistance,run.TransferProgress,run.TransferStarts,run.TransferCatches,run.CleanTransfers,run.TransferBonusScore);
        string FlowFrozen()=>game.Run.Id+"|"+game.Run.Phase+"|"+FlowMotion(game.Run)+"|"+game.Product.Profile.ToJson()+"|"+Ticket(game.Product)+"|"+
            FlowProtectedFiles(flowProfileDirectory)+"|"+FlowProtectedFiles(game.Ghost.StoreDirectoryPath)+"|"+
            (game.Ghost.Recording==null?"none":game.Ghost.Recording.Frames.Count+":"+game.Ghost.Recording.Scores.Count)+"|"+
            game.Highlights.RecentCount+":"+game.Highlights.ClipCount+":"+game.Highlights.MarkerCount;
        Vector3[] FlowFootAnchors()=>new[]{"FootL","FootR"}.Select(name=>game.presentation.board.InverseTransformPoint(
            game.presentation.body.GetComponentsInChildren<Transform>(true).Single(x=>x.name==name).position)).ToArray();
        float FlowFootSupport(Vector3[] anchors)
        {var feet=new[]{"FootL","FootR"}.Select(name=>game.presentation.body.GetComponentsInChildren<Transform>(true).Single(x=>x.name==name)).ToArray();float worst=0;for(int i=0;i<feet.Length;i++)worst=Mathf.Max(worst,Vector3.Distance(feet[i].position,game.presentation.board.TransformPoint(anchors[i])));return worst;}

        void FlowInteractiveHud()
        {
            var p=game.Product;
            U(!game.scoreText.gameObject.activeInHierarchy&&!game.chipsText.gameObject.activeInHierarchy&&
                !game.journeyText.gameObject.activeInHierarchy&&!game.powerText.gameObject.activeInHierarchy&&
                !game.pauseButton.gameObject.activeInHierarchy&&(!game.stationText||!game.stationText.gameObject.activeInHierarchy)&&
                (!game.pickupText||!game.pickupText.gameObject.activeInHierarchy)&&
                p.PhotoHudButton.GetComponentInChildren<Text>().text.Contains("PNG HUD"),
                "Native interactive photo toolbar stays clear of gameplay HUD; PNG HUD is an explicit export setting");
        }
        Color32[] FlowSavePhoto(string label)
        {
            var p=game.Product;Require(p.PhotoSaveButton.IsActive()&&p.PhotoSaveButton.IsInteractable(),"Native real photo save button unavailable");
            int before=p.PhotoMode.Store.List().Length;var saved=new FlowCameraSnapshot(this);
            p.PhotoSaveButton.onClick.Invoke();saved.Check("actual PNG save "+label);
            U(p.PhotoMode.Store.List().Length==before+1&&!p.PhotoMode.Busy&&p.PhotoMode.CaptureBufferCount==2,
                "Native actual PNG callback adds one photo and retains two reusable capture buffers: "+label);
            string path=p.PhotoMode.LastSavedPath;var actual=FlowPng(path,720,1280);
            string evidence=Path.Combine(Path.GetDirectoryName(reportPath),"city-flow-"+label+".png");File.Copy(path,evidence,true);images.Add(evidence);
            var reference=FlowWorldReference(p.PhotoMode.HudVisible);
            U(FlowDifference(actual,reference,10)<actual.Length/50,
                "Native saved PNG matches independently rendered world/export HUD with only its own controls excluded: "+label);
            FlowInteractiveHud();return actual;
        }
        Color32[] FlowPng(string path,int width,int height)
        {
            Require(File.Exists(path),"Native PNG was not written");var bytes=File.ReadAllBytes(path);var signature=new byte[]{137,80,78,71,13,10,26,10};
            Require(bytes.Length>=64&&bytes.Length<=MetroPhotoStore.MaxBytes&&signature.Select((value,index)=>bytes[index]==value).All(x=>x),"Native PNG signature/size invalid");
            int Integer(int offset)=>bytes[offset]<<24|bytes[offset+1]<<16|bytes[offset+2]<<8|bytes[offset+3];
            Require(Integer(16)==width&&Integer(20)==height,"Native PNG IHDR dimensions mismatch");
            var image=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                Require(ImageConversion.LoadImage(image,bytes)&&image.width==width&&image.height==height,"Native PNG decode failed");
                var pixels=image.GetPixels32();int min=255,max=0,cyan=0,magenta=0,light=0;
                for(int i=0;i<pixels.Length;i+=7)
                {var p=pixels[i];min=Math.Min(min,Math.Min(p.r,Math.Min(p.g,p.b)));max=Math.Max(max,Math.Max(p.r,Math.Max(p.g,p.b)));if(p.g>80&&p.b>90&&p.r+25<p.b)cyan++;if(p.r>70&&p.b>50&&p.g+20<p.r)magenta++;if(p.r>95&&p.g>95&&p.b>95)light++;}
                U(max-min>70&&cyan>30&&magenta>20&&light>20,
                    "Native decoded "+width+"x"+height+" PNG contains actual lit cyan/magenta world and light rider pixels");
                return pixels;
            }
            finally{Object.Destroy(image);}
        }
        static int FlowDifference(Color32[] a,Color32[] b,int threshold)
        {Require(a.Length==b.Length,"Native image comparison dimensions differ");int count=0;for(int i=0;i<a.Length;i++)if(Math.Max(Math.Abs(a[i].r-b[i].r),Math.Max(Math.Abs(a[i].g-b[i].g),Math.Abs(a[i].b-b[i].b)))>threshold)count++;return count;}
        static RenderTexture FlowTarget(int width,int height)
        {
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            try
            {
                var descriptor=target.descriptor;descriptor.msaaSamples=Mathf.Max(1,QualitySettings.antiAliasing);
                target.antiAliasing=Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));target.Create();return target;
            }
            catch{target.Release();Object.Destroy(target);throw;}
        }

        // Standalone-only end-of-frame raster. Deliberately no Flush/RenderPhotoUI:
        // a capture cannot repair a bad runtime camera/layout ordering before proof.
        void FlowCapture(string name)
        {
            var camera=game.presentation.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();
            var oldMode=canvas.renderMode;var oldOwner=canvas.worldCamera;float plane=canvas.planeDistance,aspect=camera.aspect;
            var previous=camera.targetTexture;var active=RenderTexture.active;bool srgb=GL.sRGBWrite,msaa=camera.allowMSAA;
            RenderTexture target=null;Texture2D pixels=null;
            try
            {
                target=FlowTarget(Screen.width,Screen.height);pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                camera.targetTexture=target;camera.aspect=target.width/(float)target.height;camera.allowMSAA=true;
                Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
                string path=Path.Combine(Path.GetDirectoryName(reportPath),"city-flow-"+name+".png");
                Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,pixels.EncodeToPNG());images.Add(path);
                var sample=pixels.GetPixels32();int low=255,high=0;for(int i=0;i<sample.Length;i+=29){low=Math.Min(low,Math.Min(sample[i].r,Math.Min(sample[i].g,sample[i].b)));high=Math.Max(high,Math.Max(sample[i].r,Math.Max(sample[i].g,sample[i].b)));}
                U(high-low>50,"Native actual display-sRGB Windows raster is nonblank: "+name+" "+target.width+"x"+target.height);
            }
            finally
            {
                canvas.renderMode=oldMode;canvas.worldCamera=oldOwner;canvas.planeDistance=plane;
                camera.targetTexture=previous;camera.aspect=aspect;camera.allowMSAA=msaa;RenderTexture.active=active;GL.sRGBWrite=srgb;
                if(target){target.Release();Object.Destroy(target);}if(pixels)Object.Destroy(pixels);
            }
        }

        // Independent UI-only reference. Reflection invokes only the existing HUD
        // visibility setter, never phase, coordinates, power, token or score fields.
        Color32[] FlowWorldReference(bool hud)
        {
            var p=game.Product;var camera=game.presentation.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();
            RenderTexture target=null;Texture2D pixels=null;
            var previous=camera.targetTexture;var active=RenderTexture.active;var oldMode=canvas.renderMode;var oldOwner=canvas.worldCamera;
            float plane=canvas.planeDistance,aspect=camera.aspect;bool srgb=GL.sRGBWrite,msaa=camera.allowMSAA,controls=p.PhotoScreen.activeSelf;
            var setter=typeof(MetroProductSession).GetMethod("SetGameplayHud",BindingFlags.Instance|BindingFlags.NonPublic);
            Require(setter!=null,"Native independent photo reference cannot find HUD visibility setter");
            try
            {
                target=FlowTarget(720,1280);pixels=new Texture2D(720,1280,TextureFormat.RGB24,false);
                p.PhotoScreen.SetActive(false);setter.Invoke(p,new object[]{hud});camera.targetTexture=target;camera.aspect=720f/1280;camera.allowMSAA=true;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,720,1280),0,0);pixels.Apply();return pixels.GetPixels32();
            }
            finally
            {
                setter.Invoke(p,new object[]{false});p.PhotoScreen.SetActive(controls);camera.targetTexture=previous;camera.aspect=aspect;camera.allowMSAA=msaa;
                canvas.renderMode=oldMode;canvas.worldCamera=oldOwner;canvas.planeDistance=plane;RenderTexture.active=active;GL.sRGBWrite=srgb;
                if(target){target.Release();Object.Destroy(target);}if(pixels)Object.Destroy(pixels);
            }
        }
        sealed class FlowCameraSnapshot
        {
            readonly MetroCitySmoke owner;readonly Camera camera;readonly Canvas canvas;
            readonly Vector3 position;readonly Quaternion rotation;readonly float fov,aspect,plane;readonly bool hdr,msaa,srgb,enabled;
            readonly int mask;readonly Rect rect;readonly RenderTexture target,active;readonly RenderMode mode;readonly Camera canvasOwner;
            readonly GameObject[] children;readonly bool[] visible;
            public FlowCameraSnapshot(MetroCitySmoke value)
            {
                owner=value;camera=value.game.presentation.followCamera;canvas=value.game.safeArea.GetComponentInParent<Canvas>();
                position=camera.transform.position;rotation=camera.transform.rotation;fov=camera.fieldOfView;aspect=camera.aspect;hdr=camera.allowHDR;msaa=camera.allowMSAA;
                mask=camera.cullingMask;rect=camera.rect;target=camera.targetTexture;active=RenderTexture.active;srgb=GL.sRGBWrite;
                mode=canvas.renderMode;canvasOwner=canvas.worldCamera;plane=canvas.planeDistance;enabled=canvas.enabled;
                children=canvas.GetComponentsInChildren<Transform>(true).Select(x=>x.gameObject).ToArray();visible=children.Select(x=>x.activeSelf).ToArray();
            }
            public void Check(string label)
            {
                owner.U(Vector3.Distance(position,camera.transform.position)<.0001f&&Quaternion.Angle(rotation,camera.transform.rotation)<.01f&&fov==camera.fieldOfView&&
                    aspect==camera.aspect&&hdr==camera.allowHDR&&msaa==camera.allowMSAA&&mask==camera.cullingMask&&rect==camera.rect&&target==camera.targetTexture&&
                    active==RenderTexture.active&&srgb==GL.sRGBWrite&&mode==canvas.renderMode&&canvasOwner==canvas.worldCamera&&plane==canvas.planeDistance&&enabled==canvas.enabled&&
                    children.Select((x,i)=>x&&x.activeSelf==visible[i]).All(x=>x),
                    "Native full camera/Canvas/RT/GL/descendant visibility restored after "+label);
            }
        }
        void FlowFraming(string label)
        {
            var view=game.presentation;var camera=view.followCamera;int count=0;bool skinFound=false,deckFound=false;
            void Point(Vector3 world,string name)
            {
                var point=camera.WorldToViewportPoint(world);
                Require(point.z>camera.nearClipPlane+.001f&&point.z<camera.farClipPlane-.001f&&point.x>.002f&&point.x<.998f&&point.y>.002f&&point.y<.998f,
                    "Native actual triangle-indexed geometry clipped at "+label+" "+name+": "+point);count++;
            }
            foreach(var renderer in view.rider.GetComponentsInChildren<Renderer>(true))
            {
                if(!MetroGhostController.VisibleSourceRenderer(renderer,view.rider))continue;
                if(renderer is SkinnedMeshRenderer skin)
                {
                    var mesh=skin.sharedMesh;Require(mesh&&mesh.isReadable,"Native visible skin lacks readable source geometry");
                    var vertices=mesh.vertices;var weights=mesh.boneWeights;var bind=mesh.bindposes;
                    var matrices=skin.bones.Select((bone,i)=>bone.localToWorldMatrix*bind[i]).ToArray();
                    var used=new HashSet<int>();for(int sub=0;sub<mesh.subMeshCount;sub++)foreach(int index in mesh.GetTriangles(sub))used.Add(index);
                    foreach(int index in used)
                    {var w=weights[index];var v=vertices[index];Point(matrices[w.boneIndex0].MultiplyPoint3x4(v)*w.weight0+matrices[w.boneIndex1].MultiplyPoint3x4(v)*w.weight1+matrices[w.boneIndex2].MultiplyPoint3x4(v)*w.weight2+matrices[w.boneIndex3].MultiplyPoint3x4(v)*w.weight3,renderer.name);}
                    skinFound|=skin.bones.Length==13&&used.Count>1000;
                }
                else
                {
                    var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                    var mesh=filter.sharedMesh;Require(mesh.isReadable,"Native visible mesh lacks readable source geometry");
                    var vertices=mesh.vertices;var used=new HashSet<int>();for(int sub=0;sub<mesh.subMeshCount;sub++)foreach(int index in mesh.GetTriangles(sub))used.Add(index);
                    foreach(int index in used)Point(filter.transform.TransformPoint(vertices[index]),renderer.name);
                    deckFound|=filter.transform==view.board||filter.transform.IsChildOf(view.board);
                }
            }
            U(count>1000&&skinFound&&deckFound&&view.MaxFootError()<.01f,
                "Native complete visible13-bone rider and PULSE deck indexed geometry stay inside real camera at "+label);
        }
    }
}
#endif
