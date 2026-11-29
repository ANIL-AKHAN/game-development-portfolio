using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static partial class MetroCityChecks
    {
        static void CityStep(MetroGame game,int hz)
        {
            game.Advance(1f/hz);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            Require(game.Run.Phase!=RunPhase.Result,"P4 controlled city motion ended unexpectedly: "+game.Run.Reason);
            float error=game.presentation.MaxFootError();
            Require(!float.IsNaN(error)&&error<.012f,"P4 actual thirteen-bone/PULSE contact error="+error);
        }
        static void CityUntil(MetroGame game,float distance,int hz)
        {
            int guard=hz*20;
            while(game.Run.Distance<distance&&game.Run.Phase==RunPhase.Running&&guard-->0)CityStep(game,hz);
            Require(guard>0&&game.Run.Phase==RunPhase.Running,"P4 approach timed out or unexpectedly paused");
        }
        static void CityStart(MetroGame game,bool high,int lane=0,float[] powers=null)
        {
            RouteItem item=high?MetroCityTrickRules.Platform(game.route,lane):MetroCityTrickRules.Rail();
            var definition=new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P4 scene contextual input",MetroMode.Career,
                0,0,140,0,new[]{item},powers??Array.Empty<float>());
            game.StartProductRun(definition);game.presentation.Sync(game.Run);
            if(lane!=0){TrainingSwipe(game,lane,0);CityUntil(game,8,120);}
        }
        static void CityHighEntry(MetroGame game,int hz,bool cards=false)
        {
            var platform=game.Run.Items.First(item=>item.kind==ItemKind.Platform);
            CityUntil(game,platform.z+platform.length-4,hz);TrainingSwipe(game,0,1);
            Require(!game.Run.Grounded&&game.Run.Jumps==1,"P4 actual first up swipe did not jump from ramp");
            while(game.Run.JumpElapsed<.14f)CityStep(game,hz);
            float y=game.Run.Y,velocity=game.Run.VelocityY;TrainingSwipe(game,0,1);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            Require(game.Run.City180Active&&game.Run.City180Entries==1&&game.Run.Jumps==1&&game.Run.Y==y&&game.Run.VelocityY==velocity,
                "P4 second real upward swipe did not enter180 without changing flight");
            TrainingSwipe(game,0,1);TrainingSwipe(game,0,1);
            Require(game.Run.City180Entries==1&&game.Run.Jumps==1,"P4 upward swipe spam duplicated jump/180");
        }
        static void CityTricksScene(MetroGame game)
        {
            var view=game.presentation;float aspect=view.followCamera.aspect;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P4-"+Guid.NewGuid().ToString("N"));
            try
            {
                game.Product.UseTestStore(directory,"{\"wallet\":5000,\"best\":11}");game.Product.OpenHome();
                Require(MetroGhostController.FindSkin(view).bones.Length==13,"P4 original real thirteen-bone rig missing");
                foreach(int hz in new[]{30,60,120})
                foreach(float frameAspect in new[]{9f/16,9f/19.5f,9f/22,3f/4})
                {
                    view.followCamera.aspect=frameAspect;CityStart(game,true);CityHighEntry(game,hz);
                    bool capture=hz==120&&Mathf.Abs(frameAspect-9f/19.5f)<.001f;
                    if(capture)CaptureHud(game,"p4-180-entry.png");
                    float began=game.Run.Time;
                    while(game.Run.Time<began+.18f){CityStep(game,hz);VisibleBounds(view);}
                    Require(game.Run.City180Active&&Quaternion.Angle(Quaternion.identity,view.rider.rotation)>40,
                        "P4 real mid180 root did not visibly turn");
                    if(capture)CaptureHud(game,"p4-180-middle.png");
                    while(game.Run.City180Active&&game.Run.City180Progress<.999f)CityStep(game,hz);
                    Require(game.Run.City180Active&&!game.Run.Grounded&&Quaternion.Angle(Quaternion.identity,view.rider.rotation)>170,
                        "P4 actual catch pose did not reach full180 before ground contact");
                    if(capture)CaptureHud(game,"p4-180-catch.png");
                    while(!game.Run.Grounded)CityStep(game,hz);
                    Require(game.Run.CleanCity180s==1&&game.Run.CitySwitchStance&&game.Run.CityTrickBonusScore==35&&
                        Quaternion.Angle(Quaternion.identity,view.rider.rotation)>170,"P4 clean landing snapped switch stance back or missed one35bonus");
                    VisibleBounds(view);if(capture)CaptureHud(game,"p4-180-landing-switch.png");
                    CityUntil(game,110,hz);game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
                    if(capture)CityReplay(game,true);
                    Check(true,"P4 actual second up swipe, entry/middle/catch/clean landing switch pose, planted feet/framing at "+hz+"Hz aspect "+frameAspect);
                    CityStart(game,false);CityUntil(game,27.2f,hz);TrainingSwipe(game,0,1);
                    while(!game.Run.Grinding)CityStep(game,hz);
                    var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float clock=1000+game.Run.Time;
                    game.HoldManualBegin(point,true,clock);game.HoldManualUpdate(point,clock+.4f);
                    Require(!game.Run.Boardsliding,"P4 UI-blocked hold entered boardslide");game.HoldManualEnd(true);
                    clock=1100+game.Run.Time;float holdGame=game.Run.Time;game.HoldManualBegin(point,false,clock);
                    while(game.Run.Time<holdGame+.219f){game.HoldManualUpdate(point,clock+game.Run.Time-holdGame);CityStep(game,hz);}
                    Require(!game.Run.Boardsliding,"P4 boardslide entered before actual220ms hold");
                    int guard=hz;
                    while(!game.Run.Boardsliding&&guard-->0){game.HoldManualUpdate(point,clock+game.Run.Time-holdGame);CityStep(game,hz);}
                    Require(guard>0&&game.Run.BoardslideEntries==1,"P4 real hold wrapper did not enter boardslide once");
                    for(int i=0;i<Mathf.CeilToInt(hz*.18f);i++)CityStep(game,hz);
                    Require(Mathf.Abs(Mathf.DeltaAngle(view.board.localEulerAngles.y,90))<1,
                        "P4 actual held board did not reach perpendicular90degree rail stance");VisibleBounds(view);
                    if(capture)
                    {
                        CaptureHud(game,"p4-boardslide-active.png");
                        Inspection(game,"p4-boardslide-contact-quarter.png",()=>
                        {var camera=view.followCamera;var center=view.board.position+Vector3.up*.25f;camera.transform.position=center+new Vector3(-2.8f,1,-1.8f);camera.transform.LookAt(center);});
                    }
                    while(game.Run.CleanBoardslides==0)
                    {game.HoldManualUpdate(point,clock+game.Run.Time-holdGame);CityStep(game,hz);}
                    Require(game.Run.CleanBoardslides==1&&game.Run.CleanGrindLandings==1&&game.Run.CityTrickBonusScore==30,
                        "P4 actual held rail exit/landing did not give one30bonus");
                    for(int i=0;i<hz/3;i++){game.HoldManualUpdate(point,clock+game.Run.Time-holdGame);CityStep(game,hz);}
                    Require(!game.Run.Manualing&&game.Run.ManualEntries==0,"P4 held boardslide pointer auto-started manual after landing");
                    if(capture)CaptureHud(game,"p4-boardslide-clean-landing.png");
                    CityUntil(game,110,hz);game.EndProductRun();view.Sync(game.Run);game.SyncGhostAfterPresentation();
                    if(capture)CityReplay(game,false);
                    Check(true,"P4 UI-excluded220ms hold, actual90degree board/contact, one clean30/grind reward and no inherited automatic manual at "+hz+"Hz aspect "+frameAspect);
                }
                CityPauseCard(game);CityHoldCancellation(game);CityHoldCard(game);CityHalfTurnCancellation(game);
                Check(new MetroProfileStore(directory).Load().Wallet==5000,"P4 skill score did not inflate chip currency in controlled no-coin routes");
            }
            finally{view.followCamera.aspect=aspect;game.Product.RestoreDefaultStore();game.StartRun();}
        }
        static void CityReplay(MetroGame game,bool turn)
        {
            var clip=game.Highlights;Require(clip&&clip.Available,"P4 actual clean contextual move produced no real pose highlight");
            var sample=Enumerable.Range(0,clip.ClipCount).Select(clip.ClipSample).OrderByDescending(value=>value.Rider.Position.y).FirstOrDefault(value=>turn?
                Quaternion.Angle(Quaternion.identity,value.Rider.Rotation)>45&&Quaternion.Angle(Quaternion.identity,value.Rider.Rotation)<170:
                Mathf.Abs(Mathf.DeltaAngle(value.Board.Rotation.eulerAngles.y,90))<1);
            Require(sample!=null,"P4 highlight omitted actual "+(turn?"mid180 rider":"perpendicular board")+" orientation");
            string profile=game.Product.Profile.ToJson();int score=game.Run.Score,bonus=game.Run.CityTrickBonusScore;
            game.Product.ResultHighlightButton.onClick.Invoke();var replay=game.Product.HighlightView;
            Require(replay&&replay.Playing&&replay.Bones.Length==13,"P4 real replay UI did not open actual rig");
            replay.ApplySample(sample.Time);
            Require(Quaternion.Angle(replay.Rider.localRotation,sample.Rider.Rotation)<.02f&&Quaternion.Angle(replay.Board.localRotation,sample.Board.Rotation)<.02f,
                "P4 replay reinterpreted rather than applying recorded rider/deck orientation");
            replay.RenderNow();CaptureReplayTarget(replay,turn?"p4-replay-180-high-middle.png":"p4-replay-boardslide-middle.png",turn?"high middle180":"middle boardslide");
            var landing=Enumerable.Range(0,clip.ClipCount).Select(clip.ClipSample)
                .FirstOrDefault(value=>value.Time>sample.Time&&Mathf.Abs(value.Rider.Position.y)<.03f&&
                    (turn?Quaternion.Angle(Quaternion.identity,value.Rider.Rotation)>170:
                        Mathf.Abs(Mathf.DeltaAngle(value.Board.Rotation.eulerAngles.y,0))<5));
            Require(landing!=null,"P4 actual replay clip lacks recorded "+(turn?"switch":"boardslide")+" ground landing pose");
            replay.ApplySample(landing.Time);replay.RenderNow();CaptureReplayTarget(replay,turn?"p4-replay-180-switch-landing.png":"p4-replay-boardslide-landing.png",turn?"switch ground landing":"boardslide ground landing");
            replay.ApplySample(sample.Time);replay.RenderNow();CaptureHud(game,turn?"p4-highlight-180.png":"p4-highlight-boardslide.png");
            for(int i=0;i<100;i++)replay.ApplySample(Mathf.Lerp(clip.StartTime,clip.EndTime,i/99f));
            game.Product.HighlightCloseButton.onClick.Invoke();
            Check(game.Run.Score==score&&game.Run.CityTrickBonusScore==bonus&&game.Product.Profile.ToJson()==profile,
                "P4 actual recorded "+(turn?"180":"boardslide")+" replay preserves orientation and never re-awards gameplay/profile rewards");
        }
        static void CheckReplayGeometry(MetroHighlightView replay,string stage)
        {
            var camera=replay.ReplayCamera;
            Require(camera&&replay.Texture&&replay.Texture.width==512&&replay.Texture.height==768&&
                Mathf.Abs(camera.aspect-512f/768)<.0001f,"P4 replay does not use its actual512x768 portrait projection");
            int count=0;
            var worldMin=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var worldMax=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            var viewportMin=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var viewportMax=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            foreach(var renderer in replay.Rider.GetComponentsInChildren<Renderer>(true))
            {
                if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
                Vector3[] world;int[] visible;
                if(renderer is SkinnedMeshRenderer skin)
                {world=MetroChecks.SkinnedWorldVertices(skin).ToArray();visible=skin.sharedMesh.triangles.Distinct().ToArray();}
                else
                {
                    var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                    Require(filter.sharedMesh.isReadable,"P4 replay board/actor mesh unreadable: "+renderer.name);
                    world=filter.sharedMesh.vertices.Select(vertex=>renderer.transform.TransformPoint(vertex)).ToArray();
                    visible=filter.sharedMesh.triangles.Distinct().ToArray();
                }
                foreach(int index in visible)
                {
                    Vector3 point=camera.WorldToViewportPoint(world[index]);count++;
                    worldMin=Vector3.Min(worldMin,world[index]);worldMax=Vector3.Max(worldMax,world[index]);
                    viewportMin=Vector3.Min(viewportMin,point);viewportMax=Vector3.Max(viewportMax,point);
                    Require(point.z>camera.nearClipPlane&&point.z<camera.farClipPlane&&point.x>=.02f&&point.x<=.98f&&point.y>=.02f&&point.y<=.98f,
                        "P4 actual replay actor/deck vertex clipped in "+stage+": "+renderer.name+" viewport="+point+
                        " near="+camera.nearClipPlane+" far="+camera.farClipPlane+" "+ReplayDetails(replay));
                }
            }
            CheckReplayExtent(stage,count,worldMin,worldMax,viewportMin,viewportMax,replay.Texture.width,replay.Texture.height);
            Check(count>1000,"P4 actual replay clone skinned/board triangles fully fit .02-.98 viewport and near/far planes in "+stage+" vertices="+count+"; floor excluded");
        }
        static void CheckReplayExtent(string stage,int count,Vector3 worldMin,Vector3 worldMax,Vector3 min,Vector3 max,int width,int height)
        {
            Checks.Add("Actual replay triangle extent "+stage+" vertices="+count+" worldCenter="+((worldMin+worldMax)*.5f)+
                " worldSize="+(worldMax-worldMin)+" viewportMin="+min.ToString("F6")+" viewportMax="+max.ToString("F6")+
                " occupiedPixels="+new Vector2((max.x-min.x)*width,(max.y-min.y)*height).ToString("F3"));
            Require(max.x-min.x>=.20f&&max.y-min.y>=.40f,
                "P4 actual replay actor/deck is too small to read in "+stage+": occupiedPixels="+
                new Vector2((max.x-min.x)*width,(max.y-min.y)*height).ToString("F3")+
                " minimumPixels="+new Vector2(width*.20f,height*.40f)+"; floor is not counted");
        }
        static void CaptureReplayTarget(MetroHighlightView replay,string name,string stage)
        {
            var rt=replay.Texture;var previous=RenderTexture.active;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();
                var pixels=texture.GetPixels32();int min=255,max=0;
                for(int i=0;i<pixels.Length;i+=131){min=Math.Min(min,pixels[i].r);max=Math.Max(max,pixels[i].r);}
                Directory.CreateDirectory(Output);File.WriteAllBytes(Path.Combine(Output,name),texture.EncodeToPNG());Images.Add(name);
                // Always preserve the actual failing pixels, then distinguish bad
                // framing from a lighting/culling/material/render-target failure.
                CheckReplayGeometry(replay,stage);
                Require(max-min>30,"P4 actual replay target rendered blank: "+name+" min="+min+" max="+max+" "+ReplayDetails(replay));
            }
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(texture);}
        }
        static string ReplayDetails(MetroHighlightView replay)
        {
            var camera=replay.ReplayCamera;
            var all=replay.Rider.GetComponentsInChildren<Renderer>(true);
            var active=all.Where(renderer=>renderer.enabled&&renderer.gameObject.activeInHierarchy).ToArray();
            string renderers=string.Join(" | ",active.Select(renderer=>
                renderer.name+" enabled="+renderer.enabled+" active="+renderer.gameObject.activeInHierarchy+" layer="+renderer.gameObject.layer+
                " boundsCenter="+renderer.bounds.center+" boundsSize="+renderer.bounds.size+
                " shaders="+string.Join(",",renderer.sharedMaterials.Where(material=>material).Select(material=>material.shader?material.shader.name:"missing"))));
            return "cameraPos="+camera.transform.position+" cameraEuler="+camera.transform.eulerAngles+" FOV="+camera.fieldOfView+
                " aspect="+camera.aspect+" near="+camera.nearClipPlane+" far="+camera.farClipPlane+" mask="+camera.cullingMask+
                " cameraActive="+camera.gameObject.activeInHierarchy+" targetCreated="+(replay.Texture&&replay.Texture.IsCreated())+
                " riderWorld="+replay.Rider.position+" activeRenderers="+active.Length+" allRenderers="+all.Length+" renderers=["+renderers+"]";
        }
        static void CityReplayOnly(MetroGame game)
        {
            float aspect=game.presentation.followCamera.aspect;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P4-Replay-"+Guid.NewGuid().ToString("N"));
            try
            {
                game.Product.UseTestStore(directory,"{\"wallet\":5000,\"best\":11}");game.Product.OpenHome();game.presentation.followCamera.aspect=9f/19.5f;
                CityStart(game,true);CityHighEntry(game,120);
                while(!game.Run.Grounded)CityStep(game,120);
                Require(game.Run.CleanCity180s==1,"P4 replay-only fixture did not earn actual180 landing");
                CityUntil(game,110,120);game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();CityReplay(game,true);
                CityStart(game,false);CityUntil(game,27.2f,120);TrainingSwipe(game,0,1);while(!game.Run.Grinding)CityStep(game,120);
                var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float began=game.Run.Time,clock=1000+began;
                game.HoldManualBegin(point,false,clock);
                while(game.Run.CleanBoardslides==0)
                {game.HoldManualUpdate(point,clock+game.Run.Time-began);CityStep(game,120);}
                CityUntil(game,110,120);game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();CityReplay(game,false);
                Check(new MetroProfileStore(directory).Load().Wallet==5000,"P4 isolated replay-only real routes do not turn skill score into chip currency");
            }
            finally{game.presentation.followCamera.aspect=aspect;game.Product.RestoreDefaultStore();game.StartRun();}
        }
        static void CityPauseCard(MetroGame game)
        {
            CityStart(game,true,powers:new[]{62.5f});CityHighEntry(game,120);
            float entered=game.Run.Time;
            while(game.Run.Time<entered+.18f)CityStep(game,120);
            Require(game.Run.City180Active&&game.Run.City180Progress>=.3f&&game.Run.City180Progress<=.7f,
                "P4 pause fixture did not reach a genuine middle180 pose: progress="+game.Run.City180Progress);
            game.Pause();var view=game.presentation;float time=game.Run.Time,progress=game.Run.City180Progress;Quaternion rotation=view.rider.rotation;
            for(int i=0;i<50;i++)CityStep(game,120);
            Require(game.Run.Time==time&&game.Run.City180Active&&game.Run.City180Progress==progress&&Quaternion.Angle(rotation,view.rider.rotation)<.02f,
                "P4 actual pause advanced or snapped active180 pose: "+CityPauseDetails(game,time,progress,rotation));
            game.actionButton.onClick.Invoke();while(game.Run.Phase==RunPhase.Countdown)CityStep(game,120);
            game.SendMessage("OnApplicationFocus",false,SendMessageOptions.RequireReceiver);
            Require(game.Run.Phase==RunPhase.Paused,"P4 software focus loss did not pause active180");
            for(int i=0;i<50;i++)CityStep(game,120);
            Require(game.Run.Time==time&&game.Run.City180Active&&Quaternion.Angle(rotation,view.rider.rotation)<.02f,
                "P4 focus pause snapped or advanced active180: "+CityPauseDetails(game,time,progress,rotation));
            game.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);game.actionButton.onClick.Invoke();
            while(game.Run.Phase==RunPhase.Countdown)CityStep(game,120);
            while(game.Run.Phase==RunPhase.Running)CityStep(game,120);
            Require(game.Run.Phase==RunPhase.PowerChoice&&game.Run.City180Active,"P4 real card checkpoint did not freeze active180");
            time=game.Run.Time;progress=game.Run.City180Progress;rotation=view.rider.rotation;
            for(int i=0;i<50;i++)CityStep(game,120);
            Require(game.Run.Time==time&&game.Run.City180Active&&game.Run.City180Progress==progress&&Quaternion.Angle(rotation,view.rider.rotation)<.02f,
                "P4 card pause advanced or snapped180: "+CityPauseDetails(game,time,progress,rotation));
            game.powerButtons[0].onClick.Invoke();while(!game.Run.Grounded)CityStep(game,120);
            Check(game.Run.CleanCity180s==1&&game.Run.CitySwitchStance,"P4 real pause/countdown/card resumes180 into one clean switch landing");game.EndProductRun();
        }
        static string CityPauseDetails(MetroGame game,float expectedTime,float expectedProgress,Quaternion expectedRotation)
        {
            var run=game.Run;
            return "phase="+run.Phase+" active="+run.City180Active+" time="+run.Time+" expectedTime="+expectedTime+
                " progress="+run.City180Progress+" expectedProgress="+expectedProgress+
                " rotationAngle="+Quaternion.Angle(expectedRotation,game.presentation.rider.rotation)+
                " actualEuler="+game.presentation.rider.eulerAngles+" entries="+run.City180Entries+
                " clean="+run.CleanCity180s+" bonus="+run.CityTrickBonusScore+" grounded="+run.Grounded;
        }
        static void CityHoldCancellation(MetroGame game)
        {
            foreach(string reason in new[]{"pointer","pause","focus","swipe"})
            {
                CityStart(game,false);CityUntil(game,27.2f,120);TrainingSwipe(game,0,1);while(!game.Run.Grinding)CityStep(game,120);
                var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float started=game.Run.Time,clock=1000+started;
                game.HoldManualBegin(point,false,clock);
                while(!game.Run.Boardsliding){game.HoldManualUpdate(point,clock+game.Run.Time-started);CityStep(game,120);}
                while(game.Run.CurrentBoardslideDistance<3.3f)CityStep(game,120);
                var before=game.presentation.board.localRotation;
                if(reason=="pointer")game.HoldManualEnd(true);
                else if(reason=="pause")game.Pause();
                else if(reason=="focus")game.SendMessage("OnApplicationFocus",false,SendMessageOptions.RequireReceiver);
                else game.HoldManualUpdate(point+Vector2.right*Screen.width*.25f,2000);
                game.presentation.Sync(game.Run);
                Require(!game.Run.Boardsliding&&game.Run.CleanBoardslides==0&&Quaternion.Angle(before,game.presentation.board.localRotation)<.02f,
                    "P4 cancellation paid or snapped90degree board without simulation time: "+reason);
                if(game.Run.Phase==RunPhase.Paused)
                {
                    for(int i=0;i<60;i++)CityStep(game,120);
                    Require(Quaternion.Angle(before,game.presentation.board.localRotation)<.02f,"P4 paused cancel advanced board recovery");
                    game.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);game.actionButton.onClick.Invoke();
                    while(game.Run.Phase==RunPhase.Countdown)CityStep(game,120);
                }
                var previous=game.presentation.board.localRotation;CityStep(game,120);
                Require(Quaternion.Angle(previous,game.presentation.board.localRotation)<30,"P4 recovery snapped the board in one resumed frame");
                CityUntil(game,90,120);
                Check(game.Run.CleanBoardslides==0&&game.Run.CityTrickBonusScore==0,
                    "P4 actual "+reason+" cancelled qualified held slide without bonus; zero-time freeze and resumed recovery remain continuous");
                game.EndProductRun();
            }
        }
        static void CityHoldCard(MetroGame game)
        {
            CityStart(game,false,powers:new[]{42f});CityUntil(game,27.2f,120);TrainingSwipe(game,0,1);
            while(!game.Run.Grinding)CityStep(game,120);
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float began=game.Run.Time,clock=1000+began;
            game.HoldManualBegin(point,false,clock);
            while(game.Run.Phase==RunPhase.Running)
            {game.HoldManualUpdate(point,clock+game.Run.Time-began);CityStep(game,120);}
            Require(game.Run.Phase==RunPhase.PowerChoice&&game.Run.BoardslideEntries==1&&!game.Run.Boardsliding&&game.Run.CleanBoardslides==0,
                "P4 actual card boundary did not cancel held boardslide intent");
            float time=game.Run.Time;var board=game.presentation.board.localRotation;
            for(int i=0;i<50;i++)CityStep(game,120);
            Require(game.Run.Time==time&&Quaternion.Angle(board,game.presentation.board.localRotation)<.02f,
                "P4 card pause advanced cancelled boardslide recovery without simulation time");
            game.powerButtons[0].onClick.Invoke();CityUntil(game,90,120);
            Check(game.Run.CleanBoardslides==0&&game.Run.CityTrickBonusScore==0&&!game.Run.Manualing,
                "P4 actual card selection cancels held boardslide without bonus/automatic manual and preserves zero-time board pose");
            game.EndProductRun();
        }
        static void CityHalfTurnCancellation(MetroGame game)
        {
            CityStart(game,true);CityHighEntry(game,120);float began=game.Run.Time;
            while(game.Run.Time<began+.18f)CityStep(game,120);
            Require(game.Run.City180Active,"P4 half-turn cancellation did not reach active180");
            var view=game.presentation;Quaternion before=view.rider.rotation;
            TrainingSwipe(game,1,0);view.Sync(game.Run);
            Require(!game.Run.City180Active&&game.Run.Target==1&&Quaternion.Angle(before,view.rider.rotation)<.02f,
                "P4 genuine lateral swipe did not cancel180 or snapped its pose at zero dt");
            game.Pause();float time=game.Run.Time;Quaternion paused=view.rider.rotation;
            for(int i=0;i<60;i++)CityStep(game,120);
            Require(game.Run.Time==time&&Quaternion.Angle(paused,view.rider.rotation)<.02f,
                "P4 paused half-turn cancellation advanced its recovery");
            game.actionButton.onClick.Invoke();while(game.Run.Phase==RunPhase.Countdown)CityStep(game,120);
            Quaternion previous=view.rider.rotation;
            for(int i=0;i<36;i++)
            {
                CityStep(game,120);
                Require(Quaternion.Angle(previous,view.rider.rotation)<30,"P4 resumed half180 recovery snapped in one frame");
                previous=view.rider.rotation;
            }
            Require(Quaternion.Angle(Quaternion.identity,view.rider.rotation)<3,
                "P4 half180 recovery did not return to normal stance after actual .30s and completed lane movement");
            while(!game.Run.Grounded)CityStep(game,120);
            Check(game.Run.CleanCity180s==0&&game.Run.CityTrickBonusScore==0&&!game.Run.CitySwitchStance,
                "P4 actual lateral-swipe half180 cancellation freezes while paused, recovers continuously and earns no city bonus/switch stance");
            game.EndProductRun();
        }
    }
}
