// P6 real Play acceptance: actual rules, serialized geometry and isolated stores.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroCityChecks
 {
  static void CityRoutesScene(MetroGame game)
  {
   var view=game.presentation;var pieces=view.GetComponent<MetroCitySetpieceView>();
   Require(pieces,"P6 serialized setpiece component missing");
   float aspect=view.followCamera.aspect;bool qa=game.QaMode;
   string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P6-"+Guid.NewGuid().ToString("N"));
   try
   {
    game.QaMode=true;game.Product.UseTestStore(directory,"{\"wallet\":0,\"best\":0}");
    game.Product.OpenHome();
    Require(pieces.Templates.Length==3&&pieces.Templates.All(x=>x),"P6 exact three serialized templates required");
    foreach(var template in pieces.Templates)
    {
     Require(!template.GetComponentsInChildren<Collider>(true).Any(),"P6 decoration acquired collision surface");
     Require(!template.GetComponentsInChildren<AudioSource>(true).Any(),"P6 decoration unexpectedly emits audio");
     Require(!template.GetComponentsInChildren<MonoBehaviour>(true).Any(),"P6 decoration contains runtime scripts");
     Require(template.GetComponentsInChildren<MeshFilter>(true).All(f=>f.sharedMesh&&f.sharedMesh.vertexCount>0),"P6 actual mesh data missing");
    }
    for(int type=0;type<3;type++)
    {
     int seed=CitySeedFor(10+type);CityRouteStart(game,seed,2);
     while(game.Run.Distance<36)CityRouteStep(game,60);
     Require(pieces.CreatedRoots==9&&pieces.ActiveRoots>0&&pieces.ActiveRoots<=3,"Actual serialized9-root pool budget");
     Require(pieces.Root(0,type).gameObject.activeInHierarchy,"Expected first setpiece is not active");
     long lookup=pieces.CatalogLookups;
     int[] ids=Enumerable.Range(0,9).Select(i=>pieces.Root(i/3,i%3).GetInstanceID()).ToArray();
     int meshCount=Resources.FindObjectsOfTypeAll<Mesh>().Length,materialCount=Resources.FindObjectsOfTypeAll<Material>().Length;
     for(int i=0;i<10;i++)pieces.Sync(game.Run,view);
     long allocated=GC.GetAllocatedBytesForCurrentThread();
     for(int i=0;i<400;i++)pieces.Sync(game.Run,view);
     Require(GC.GetAllocatedBytesForCurrentThread()==allocated,"Warmed standalone setpiece Sync allocated managed memory");
     Require(pieces.CatalogLookups==lookup&&pieces.CacheCapacity==3,"400 steady Sync calls repeated catalog/shuffle lookup");
     Require(Resources.FindObjectsOfTypeAll<Mesh>().Length==meshCount&&Resources.FindObjectsOfTypeAll<Material>().Length==materialCount,
      "Steady presentation Sync created mesh/material");
     var p=pieces.Root(0,type).position;float d=game.Run.Distance;
     CityRouteStep(game,60);
     Require(pieces.CatalogLookups==lookup&&Mathf.Abs((pieces.Root(0,type).position.z-p.z)+(game.Run.Distance-d)*view.distanceScale)<.001f,
      "Setpiece transform drift or unnecessary same-window lookup");
     float pausedDistance=game.Run.Distance;game.Pause();var positions=ids.Select(id=>FindCityRoot(pieces,id).position).ToArray();
     for(int i=0;i<30;i++){game.Advance(1f/60);view.Sync(game.Run);}
     Require(game.Run.Distance==pausedDistance,"Pause advanced real route distance");
     for(int i=0;i<9;i++)Require(FindCityRoot(pieces,ids[i]).position==positions[i],"Paused decoration moved");
     pieces.enabled=false;for(int i=0;i<120;i++){view.Sync(game.Run);pieces.Sync(game.Run,view);}
     Require(pieces.ActiveRoots==0&&ids.All(id=>!FindCityRoot(pieces,id).gameObject.activeSelf),"Disabled component reopened from external Sync");
     pieces.enabled=true;view.Sync(game.Run);
     Require(pieces.CreatedRoots==9&&ids.All(id=>FindCityRoot(pieces,id)),"Re-enable recreated pooled roots");
     // Inactive GameObject case is distinct from disabled component.
     pieces.gameObject.SetActive(false);for(int i=0;i<120;i++){view.Sync(game.Run);pieces.Sync(game.Run,view);}
     Require(pieces.ActiveRoots==0,"Inactive GameObject reopened decoration via direct Sync");pieces.gameObject.SetActive(true);view.Sync(game.Run);
     Require(pieces.CreatedRoots==9,"Inactive/active transition grew9-root pool");
     Check(true,"P6 setpiece "+type+" actual nine roots, three cache slots,400 steady Sync, pause, disabled/inactive direct-call safety");
     // New real run restores normal running input, no phase/position writes.
     foreach(float ratio in new[]{9f/16,9f/19.5f,9f/22,3f/4})
     foreach(int lane in new[]{-1,0,1})
     {
      CityRouteStart(game,seed,2);view.followCamera.aspect=ratio;
      // First24m is an actual hazard-free approach in all new variants.
      while(game.Run.Distance<12)
      {
       if(game.Run.Target!=lane&&Mathf.Abs(game.Run.X-game.Run.Target)<=.001f)
        Require(game.Run.Move(Math.Sign(lane-game.Run.Target)),"Real setpiece lane approach rejected");
       game.Advance(1f/60);view.Sync(game.Run);game.SyncGhostAfterPresentation();
      }
      VisibleBounds(view);CityDecorOcclusion(view,pieces);
      if(lane==0&&Mathf.Abs(ratio-9f/19.5f)<.001f)Capture(view.followCamera,"p6-setpiece-"+type+"-gameplay.png");
     }
    }
    // Global resources require real render frames for lazy initialization and
    // deferred Destroy. The separate asynchronous memory gate owns400 seams.
    CityContextFrames(game);
    CityRouteStart(game,12345,1);view.Sync(game.Run);Require(pieces.ActiveRoots==0,"Legacy rev1 unexpectedly rendered city decoration");
    Check(true,"P6 explicit rev1 replay route remains undecorated");
    CityUpperRouteFrames(game);
    CityGhostNamespaces(game,directory);
   }
   finally{view.followCamera.aspect=aspect;game.QaMode=qa;}
  }
  static void CityContextFrames(MetroGame game)
  {
   var view=game.presentation;var outdoor=view.GetComponent<MetroOutdoorStation>();
   Require(outdoor,"Actual outdoor station component is required");
   for(int type=0;type<3;type++)
   {
    long chunk=type+1;int pattern=10+type,seed=CitySeedFor(pattern,chunk);
    CityRouteStart(game,seed,2);view.followCamera.aspect=9f/19.5f;
    while(game.Run.Distance<chunk*120+12)CityRouteStep(game,120);
    var platform=game.Run.Items.First(i=>i.kind==ItemKind.Platform&&i.z>=chunk*120+24&&i.z<chunk*120+96);
    if(game.Run.Target!=platform.lane)TrainingSwipe(game,Math.Sign(platform.lane-game.Run.Target),0);
    while(game.Run.Distance<platform.z+platform.ramp+2)CityStep(game,120);
    var expected=(MetroOutdoorStation.Environment)(type+1);
    Require(MetroOutdoorStation.EnvironmentAt(game.Run,game.Run.Distance)==expected,
     "Real setpiece context differs from promised environment at distance="+game.Run.Distance);
    Require(game.Run.Grounded&&Mathf.Abs(game.Run.Y-1.05f)<.01f,"Actual contextual technical route did not climb real1.05m platform");
    var rows=outdoor.Rows.Where(row=>row.Active==expected&&row.OutdoorRoots[(int)expected-1]&&
     row.OutdoorRoots[(int)expected-1].activeInHierarchy).ToArray();
    Require(rows.Length>0,"Environment enum changed but actual outdoor render roots are absent");
    Require(rows.SelectMany(row=>row.OutdoorRoots[(int)expected-1].GetComponentsInChildren<Renderer>())
     .Any(r=>r.enabled&&r.gameObject.activeInHierarchy),"Context has no actual enabled outdoor geometry");
    VisibleBounds(view);CityDecorOcclusion(view,view.GetComponent<MetroCitySetpieceView>());
    string prefix="p6-context-"+expected+"-chunk"+chunk;
    Capture(view.followCamera,prefix+"-upper-surface.png");
    while(game.Run.Grounded)CityStep(game,120);
    Require(game.Run.Distance>platform.z+platform.length&&game.Run.Y>0&&game.Run.Y<1.05f,
     "Contextual natural drop did not leave real support edge");
    VisibleBounds(view);Capture(view.followCamera,prefix+"-natural-drop.png");
    while(!game.Run.Grounded)CityStep(game,120);
    Require(game.Run.Y<.01f&&game.Run.ShieldBlocks==0,"Contextual route did not naturally land cleanly");
    VisibleBounds(view);Capture(view.followCamera,prefix+"-ground-landing.png");
    Check(true,"P6 actual setpiece"+type+" pattern"+pattern+" seed"+seed+" chunk"+chunk+
     " environment="+expected+" distance="+game.Run.Distance+" actualOutdoorRows="+
     string.Join(",",rows.Select(row=>row.AbsoluteModule+":"+row.Active))+" real ramp/drop/landing; earlier chunk0 PNG is mesh-only");
   }
  }
  static void CityUpperRouteFrames(MetroGame game)
  {
   foreach(int pattern in Enumerable.Range(10,6))foreach(int variant in new[]{0,1})
   foreach(float aspect in new[]{9f/16,9f/19.5f,9f/22,3f/4})
   {
    var items=MetroCityChunks.Create(game.route,pattern,0,variant);var platform=items.FirstOrDefault(i=>i.kind==ItemKind.Platform);
    var rail=items.FirstOrDefault(i=>i.kind==ItemKind.GrindRail);
    var support=platform??rail;Require(support!=null,"Real technical support missing");
    game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P6 genuine technical route",MetroMode.Career,
     0,0,140,0,items,Array.Empty<float>(),routeRevision:2));
    game.presentation.followCamera.aspect=aspect;
    TrainingSwipe(game,support.lane,0);CityUntil(game,8,120);
    bool capture=Mathf.Abs(aspect-9f/19.5f)<.001f;
    string prefix="p6-upper-"+pattern+"-variant"+variant;
    if(platform!=null)
    {
     CityUntil(game,platform.z+platform.ramp+1,120);
     Require(game.Run.Grounded&&Mathf.Abs(game.Run.Y-1.05f)<.01f,"Real upper frame is not on1.05m surface");
     VisibleBounds(game.presentation);if(capture)Capture(game.presentation.followCamera,prefix+"-surface.png");
     CityUntil(game,platform.z+platform.length-4,120);TrainingSwipe(game,0,1);
     while(game.Run.JumpElapsed<.14f)CityStep(game,120);TrainingSwipe(game,0,1);
     Require(game.Run.City180Active&&game.Run.City180Entries==1,"Upper platform did not accept real second-up180");
     for(int i=0;i<22;i++)CityStep(game,120);
     VisibleBounds(game.presentation);if(capture)Capture(game.presentation.followCamera,prefix+"-180-middle.png");
     while(!game.Run.Grounded)CityStep(game,120);
     Require(game.Run.CleanCity180s==1&&game.Run.CitySwitchStance&&game.Run.CityTrickBonusScore==35,
      "Upper path180 did not land once in switch stance");
     VisibleBounds(game.presentation);if(capture)Capture(game.presentation.followCamera,prefix+"-landing-switch.png");
    }
    else
    {
     CityUntil(game,rail.z-4.8f,120);TrainingSwipe(game,0,1);int guard=1200;
     while(!game.Run.Grinding&&guard-->0)CityStep(game,120);
     Require(guard>0&&Mathf.Abs(game.Run.Y-rail.height)<.02f,"Actual pattern13 rail catch did not reach0.55m");
     var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float clock=1000+game.Run.Time,begin=game.Run.Time;
     game.HoldManualBegin(point,false,clock);
     while(!game.Run.Boardsliding&&guard-->0)
     {game.HoldManualUpdate(point,clock+game.Run.Time-begin);CityStep(game,120);}
     Require(guard>0&&game.Run.BoardslideEntries==1,"Actual pattern13 hold failed220ms boardslide");
     for(int i=0;i<22;i++){game.HoldManualUpdate(point,clock+game.Run.Time-begin);CityStep(game,120);}
     Require(Mathf.Abs(Mathf.DeltaAngle(game.presentation.board.localEulerAngles.y,90))<1,"Real ray board not perpendicular");
     VisibleBounds(game.presentation);if(capture)Capture(game.presentation.followCamera,prefix+"-boardslide90.png");
     while(game.Run.CleanBoardslides==0&&guard-->0)
     {game.HoldManualUpdate(point,clock+game.Run.Time-begin);CityStep(game,120);}
     Require(guard>0&&game.Run.CleanBoardslides==1&&game.Run.CleanGrindLandings==1&&game.Run.CityTrickBonusScore==30,
      "Pattern13 clean boardslide paid incorrectly or duplicated original pipeline");
     game.HoldManualEnd();VisibleBounds(game.presentation);if(capture)Capture(game.presentation.followCamera,prefix+"-rail-landing.png");
    }
    Check(true,"P6 actual upper technical route "+pattern+" variant"+variant+" P4 pose/one bonus/real foot IK/viewport aspect"+aspect);
   }
  }
  static HashSet<long> CityWindow(float distance)
  {
   var window=new HashSet<long>();long first=(long)Math.Floor(Math.Max(0,distance-MetroRouteStream.Behind)/120),last=(long)Math.Floor((distance+125)/120);
   for(long c=first;c<=last;c++)window.Add(c);return window;
  }
  static Transform FindCityRoot(MetroCitySetpieceView p,int id)
  {for(int s=0;s<3;s++)for(int t=0;t<3;t++)if(p.Root(s,t).GetInstanceID()==id)return p.Root(s,t);return null;}
  static int CitySeedFor(int pattern,long chunk=0)
  {for(int seed=0;seed<100000;seed++)if(MetroChunkCatalog.PatternAt(seed,chunk,2)==pattern)return seed;throw new InvalidOperationException("Cannot find actual seeded setpiece");}
  static void CityRouteStart(MetroGame game,int seed,int revision)
  {game.StartProductRun(MetroCityRouteRules.Definition(seed,50000,revision));game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}
  static void CityRouteStep(MetroGame game,int hz)
  {
   MetroCityRouteRules.Drive(game.Run);game.Advance(1f/hz);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
   Require(game.Run.Phase==RunPhase.Running,"P6 actual route ended unexpectedly: "+game.Run.Reason);
   Require(game.Run.Items.Count<=96,"P6 actual active route item budget exceeded");
  }
  static void CityDecorOcclusion(MetroPresentation view,MetroCitySetpieceView pieces)
  {
   var camera=view.followCamera;
   // Probe actual visible rider/deck vertices against actual visible decoration
   // triangles. No collider assumption and no decoration floor proxy.
   var targets=new List<Vector3>();
   foreach(var renderer in view.rider.GetComponentsInChildren<Renderer>())
   {
    if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
    if(renderer is SkinnedMeshRenderer skin)targets.AddRange(MetroChecks.SkinnedWorldVertices(skin));
    else{var f=renderer.GetComponent<MeshFilter>();if(f&&f.sharedMesh)targets.AddRange(f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)));}
   }
   foreach(var target in targets.Where((_,index)=>index%31==0))
   for(int slot=0;slot<3;slot++)for(int type=0;type<3;type++)
   foreach(var f in pieces.Root(slot,type).GetComponentsInChildren<MeshFilter>())
   {
    var renderer=f.GetComponent<Renderer>();if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
    var v=f.sharedMesh.vertices;var tri=f.sharedMesh.triangles;
    for(int n=0;n<tri.Length;n+=3)
     Require(!CitySegmentTriangle(camera.transform.position,target,f.transform.TransformPoint(v[tri[n]]),f.transform.TransformPoint(v[tri[n+1]]),f.transform.TransformPoint(v[tri[n+2]])),
      "P6 actual decoration triangle obscures sampled rider/deck geometry: "+f.name);
   }
  }
  static bool CitySegmentTriangle(Vector3 origin,Vector3 end,Vector3 a,Vector3 b,Vector3 c)
  {
   Vector3 dir=end-origin,e1=b-a,e2=c-a,p=Vector3.Cross(dir,e2);float determinant=Vector3.Dot(e1,p);
   if(Mathf.Abs(determinant)<.000001f)return false;float inverse=1/determinant;
   Vector3 t=origin-a;float u=Vector3.Dot(t,p)*inverse;if(u<0||u>1)return false;
   Vector3 q=Vector3.Cross(t,e1);float v=Vector3.Dot(dir,q)*inverse;if(v<0||u+v>1)return false;
   float distance=Vector3.Dot(e2,q)*inverse;return distance>.0001f&&distance<.9999f;
  }
  static string CitySha(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)));}
  static void CityGhostNamespaces(MetroGame game,string directory)
  {
   // Explicit approved factory is the only namespace adapter point.
   var legacy=new MetroGhostStore(directory);var current=MetroGhostStore.ForCurrentContent(directory);
   Require(legacy.NamespaceRevision==1&&current.NamespaceRevision==2&&legacy.DirectoryPath!=current.DirectoryPath,"Ghost namespace contract");
   Directory.CreateDirectory(legacy.DirectoryPath);
   string oldPath=legacy.SlotPath(MetroMode.Endless,-1);
   // A preserved old opaque byte payload tests file retention. It is deliberately
   // not called a valid playable ghost; valid real recording below is separate.
   File.WriteAllBytes(oldPath,new byte[]{0x4d,0x44,0x47,0x48,1,3,0,7});string hash=CitySha(oldPath);
   Require(current.Load(MetroMode.Endless,-1)==null&&!Directory.Exists(current.DirectoryPath),"Current reader fell back or created a directory");
   CityRouteStart(game,123,2);for(int i=0;i<120;i++)CityRouteStep(game,60);
   var skin=MetroGhostController.FindSkin(game.presentation);string fp2=MetroGhostFingerprint.Build(game.Run,game.presentation,skin);
   var rev1=new MetroRun(game.route,MetroCityRouteRules.Definition(123,50000,1));
   Require(fp2!=MetroGhostFingerprint.Build(rev1,game.presentation,skin),"Fingerprint omits explicit route revision");
   string oldBackup=oldPath+".bak";File.Copy(oldPath,oldBackup,true);
   string backupHash=CitySha(oldBackup);DateTime oldTime=File.GetLastWriteTimeUtc(oldPath),bakTime=File.GetLastWriteTimeUtc(oldBackup);
   Require(game.Ghost,"Actual configured recorder missing");
   game.Ghost.ConfigureDirectory(directory,true);
   Require(game.Ghost.StoreDirectoryPath==current.DirectoryPath,"Production controller retained legacy namespace");
   int seed=CitySeedFor(10);
   foreach(int end in new[]{60,84})
   {
    CityRouteStart(game,seed,2);
    while(game.Run.Distance<end)CityRouteStep(game,60);
    game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
    Require(game.Ghost.SavedNewBest&&game.Ghost.Recording!=null&&game.Ghost.Recording.Frames.Count>3,
     "Real recorder poses did not save to current namespace");
    Require(File.Exists(oldPath)&&CitySha(oldPath)==hash&&File.GetLastWriteTimeUtc(oldPath)==oldTime&&
     File.Exists(oldBackup)&&CitySha(oldBackup)==backupHash&&File.GetLastWriteTimeUtc(oldBackup)==bakTime,
     "Current recorder changed legacy primary/backup bytes or write times");
   }
   string path=current.SlotPath(MetroMode.Endless,-1);
   var saved=current.Load(MetroMode.Endless,-1);
   Require(saved!=null&&saved.FinalDistance>=84&&saved.Frames.Count>3,"Fresh current reader failed to decode actual poses");
   Require(current.Load(MetroMode.Endless,-1,"incompatible-revision-fingerprint")==null,"Incompatible ghost was accepted");
   Require(File.Exists(path+".bak"),"Second real recording failed to retain current backup");
   File.WriteAllBytes(path,new byte[]{1,2,3});
   Require(current.Load(MetroMode.Endless,-1)!=null,"Current corrupted primary did not fall back to current backup");
   Require(CitySha(oldPath)==hash&&CitySha(oldBackup)==backupHash&&File.GetLastWriteTimeUtc(oldPath)==oldTime&&
    File.GetLastWriteTimeUtc(oldBackup)==bakTime,"Current fallback touched legacy namespace");
   // Actual Daily reserve/settle writes its profile transaction normally. Only
   // the two ghost namespaces must retain every file hash and write time.
   var legacyBefore=CityGhostFiles(legacy.DirectoryPath);var currentBefore=CityGhostFiles(current.DirectoryPath);
   var clock=new DateTime(2026,11,27,12,0,0,DateTimeKind.Utc);int day=MetroDailyRoute.DayKey(clock);
   int attempts=game.Product.Profile.DailyDay==day?game.Product.Profile.DailyAttempts:0;
   game.Product.OpenHome();var previous=game.Run;game.Product.StartDaily(clock);
   Require(game.Run!=previous&&game.Run.Mode==MetroMode.Daily&&game.Run.Phase==RunPhase.Running&&
    game.Product.Profile.DailyAttempts==attempts+1&&game.Product.Profile.DailyReservedTicket>0&&
    game.Product.Profile.DailyReservedRunId==game.Run.Id&&game.Product.Profile.DailyReservedDay==day,
    "P6 actual Daily callback failed to reserve and publish a genuine run");
   Require(game.Ghost.Recording==null&&game.Ghost.Reference==null&&(!game.Ghost.LiveView||!game.Ghost.LiveView.gameObject.activeSelf),
    "P6 real Daily retained ghost recording/reference/view");
   for(int i=0;i<120;i++){MetroCityRouteRules.Drive(game.Run);game.Advance(1f/60);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}
   game.EndProductRun();game.SyncGhostAfterPresentation();
   Require(game.Product.LastSummary.Mode==MetroMode.Daily&&game.Product.LastSettlement.Applied&&
    game.Product.Profile.DailyAttempts==attempts+1,"P6 genuine Daily did not settle its reserved attempt once");
   Require(legacyBefore==CityGhostFiles(legacy.DirectoryPath)&&currentBefore==CityGhostFiles(current.DirectoryPath)&&
    game.Ghost.Recording==null&&game.Ghost.Reference==null,"Daily wrote/recorded ghost files in a ghost namespace");
   Check(true,"P6 actual current recorder/save/update/backup fallback, legacy primary+backup SHA/mtime retention, revision fingerprint and Daily no-write");
  }
  static string CityGhostFiles(string directory)
  {
   if(!Directory.Exists(directory))return "missing";
   return "exists\n"+string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories)
    .OrderBy(path=>path,StringComparer.Ordinal).Select(path=>Path.GetRelativePath(directory,path)+":"+
     CitySha(path)+":"+File.GetLastWriteTimeUtc(path).Ticks));
  }
 }
}
