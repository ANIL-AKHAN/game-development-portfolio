using System;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static partial class MetroClarityChecks
    {
        static RouteItem Wall(int lane,int variant)=>new RouteItem{kind=ItemKind.WallRide,lane=lane,z=20,height=.8f,length=24,
            instanceId=990000+(variant+2)%3,templateIndex=-1};
        static void WallEntry(MetroGame game,int hz,int lane,int variant)
        {
            Fresh(game,new[]{Wall(lane,variant)});Swipe(game,lane,0);To(game,20-game.Run.CurrentSpeed*.15f,hz);Swipe(game,0,1);
            int guard=hz*3;while(!game.Run.WallRiding&&game.Run.Phase==RunPhase.Running&&guard-->0)Step(game,hz);
            Require(guard>0&&game.Run.WallRiding&&game.Run.WallRideEntries==1,"Real descending jump missed requested wall");
        }
        static void WallStyles(MetroGame game)
        {
            var view=game.presentation;
            foreach(int hz in new[]{30,60,120})foreach(int lane in new[]{-1,1})foreach(int variant in new[]{0,1,2})
            {
                WallEntry(game,hz,lane,variant);int guard=hz*5;int sample=0;Vector3[] poses=new Vector3[3];
                float[] distances={2.2f,5.8f,10.7f};
                while(sample<3&&game.Run.WallRiding&&guard-->0)
                {
                    Step(game,hz);
                    Require(view.WallStyleActive&&view.WallStyleVariant==variant&&view.WallStyleSupportError<.001f&&
                        view.WallStyleEuler.magnitude<15,"Actual artistic contact/variant exceeded stable support budget");
                    if(game.Run.CurrentWallRideDistance<distances[sample])continue;
                    poses[sample]=view.WallStyleEuler;
                    if(hz==60&&(lane==1||sample==1))Capture(game,"n3-wall-"+variant+"-"+(lane<0?"left":"right")+"-"+sample+".png");
                    if(sample==1)
                    {
                        float time=game.Run.Time,z=game.Run.Distance,score=game.Run.Score;var position=view.board.position;var rotation=view.board.rotation;
                        for(int i=0;i<20;i++)view.Sync(game.Run);
                        Require(game.Run.Time==time&&game.Run.Distance==z&&game.Run.Score==score&&Vector3.Distance(position,view.board.position)<.0001f&&
                            Quaternion.Angle(rotation,view.board.rotation)<.02f,"Repeated same-time Sync changed wall support/pose or canonical score");
                        if(hz==60&&lane==1)
                        {
                            var normal=view.WallStyleEuler;view.ReducedCameraMotion=true;view.Sync(game.Run);
                            Require(view.WallStyleEuler.magnitude<=normal.magnitude*.301f,"Reduced motion failed to attenuate artistic wall gesture");
                            view.ReducedCameraMotion=false;view.Sync(game.Run);
                            game.Pause();time=game.Run.Time;rotation=view.board.rotation;
                            for(int i=0;i<30;i++){game.Advance(1f/hz);view.Sync(game.Run);}
                            Require(game.Run.Time==time&&Quaternion.Angle(rotation,view.board.rotation)<.02f&&view.MaxFootError()<.01f,
                                "Paused real wall style consumed time or broke planted foot contact");
                            Require(view.GetComponent<MetroSkateEffects>().ActiveRendererCount==0,"Paused wall left movement accents active");
                            game.actionButton.onClick.Invoke();int resume=hz*4;
                            while(game.Run.Phase==RunPhase.Countdown&&resume-->0)Step(game,hz);
                            Require(game.Run.Phase==RunPhase.Running,"Pause action did not return through actual resume countdown");
                        }
                    }
                    sample++;
                }
                Require(sample==3&&poses.Any(p=>p.magnitude>1)&&Vector3.Distance(poses[0],poses[2])>.01f,
                    "Three nonalias actual wall samples did not show artistic motion");
                guard=hz*6;while((game.Run.WallRiding||!game.Run.Grounded)&&guard-->0)Step(game,hz);
                Check(guard>0&&game.Run.CleanWallRideLandings==1&&game.Run.WallRideBonusScore==30&&!view.WallStyleActive&&view.MaxFootError()<.01f,
                    "Real "+hz+"Hz "+(lane<0?"left":"right")+" wall variant"+variant+" retained support/IK, neutral recovery and one clean30-point landing");
            }
            Fresh(game);Check(!view.WallStyleActive&&view.WallStyleVariant==-1&&view.WallStyleEnvelope==0,"New run clears artistic contact identity and envelope");
        }
        static void EffectScenarios(MetroGame game)
        {
            var view=game.presentation;var fx=view.GetComponent<MetroSkateEffects>();
            Fresh(game);To(game,5);Swipe(game,1,0);for(int i=0;i<8;i++)Step(game,120);
            Check((fx.VisibleKinds&MetroSkateEffectKind.Carve)!=0,"Actual lane swipe produces a low skateboard carve accent");Capture(game,"n2-carve.png");
            Swipe(game,0,1);for(int i=0;i<14;i++)Step(game,120);
            Check((fx.VisibleKinds&MetroSkateEffectKind.Takeoff)!=0&&fx.TakeoffBursts==1,"Actual jump produces one short takeoff accent");Capture(game,"n2-takeoff.png");
            int guard=480;while(!game.Run.Grounded&&guard-->0)Step(game,120);for(int i=0;i<8;i++)Step(game,120);
            Check(guard>0&&(fx.VisibleKinds&MetroSkateEffectKind.Landing)!=0&&fx.LandingBursts==1,"Actual floor catch produces one landing contact pulse");Capture(game,"n2-landing.png");
            var identities=fx.EffectRoot.GetComponentsInChildren<LineRenderer>(true).Select(x=>x.GetInstanceID()).ToArray();
            for(int iteration=0;iteration<12;iteration++)
            {
                for(int i=0;i<80;i++)Step(game,120);
                if(game.Run.Grounded)Swipe(game,0,1);
                for(int i=0;i<50;i++)Step(game,120);
                // Stay inside the controlled180m fixture by starting a fresh paid run when needed.
                if(game.Run.Distance>150)Fresh(game);
            }
            Check(identities.SequenceEqual(fx.EffectRoot.GetComponentsInChildren<LineRenderer>(true).Select(x=>x.GetInstanceID())),
                "Repeated real jumps/landings reuse exactly the same22 renderer instances");
            WallEntry(game,120,1,2);for(int i=0;i<24;i++)Step(game,120);
            Check((fx.VisibleKinds&MetroSkateEffectKind.WallContact)!=0,"Actual attached wall contact produces skateboard contact spray");Capture(game,"n2-wall-contact.png");
            guard=720;while(game.Run.WallRiding&&guard-->0)Step(game,120);for(int i=0;i<12;i++)Step(game,120);
            Check(guard>0&&(fx.VisibleKinds&MetroSkateEffectKind.WallExit)!=0&&fx.WallExitBursts==1,"Actual natural wall exit produces one short exit sweep");Capture(game,"n2-wall-exit.png");
            RailEffects(game);HighEffects(game);LifecycleEffects(game);
            Check((int)observed==255,"All eight effect families were observed after real corresponding movement/contact states; mask="+(int)observed);
        }
        static void RailEffects(MetroGame game)
        {
            var fx=game.presentation.GetComponent<MetroSkateEffects>();Fresh(game,new[]{MetroCityTrickRules.Rail()});To(game,27.2f);Swipe(game,0,1);
            int guard=480;while(!game.Run.Grinding&&guard-->0)Step(game,120);for(int i=0;i<14;i++)Step(game,120);
            Check(guard>0&&(fx.VisibleKinds&MetroSkateEffectKind.Grind)!=0,"Actual descending rail catch produces grind sparks");Capture(game,"n2-grind.png");
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float begin=game.Run.Time,clock=1000;
            game.HoldManualBegin(point,false,clock);guard=120;
            while(!game.Run.Boardsliding&&guard-->0){game.HoldManualUpdate(point,clock+game.Run.Time-begin);Step(game,120);}
            for(int i=0;i<18;i++){game.HoldManualUpdate(point,clock+game.Run.Time-begin);Step(game,120);}
            Check(guard>0&&(fx.VisibleKinds&MetroSkateEffectKind.Boardslide)!=0&&game.Run.BoardslideEntries==1,"Actual220ms held rail stance produces twin boardslide streaks");Capture(game,"n2-boardslide.png");
            int normal=fx.ActiveRendererCount;fx.ReducedEffects=true;fx.Sync(game.Run,game.presentation);
            Check(fx.ActiveRendererCount>0&&fx.ActiveRendererCount<normal,"Reduced-effects mode keeps action identity with fewer actual visible renderers");
            Capture(game,"n2-boardslide-reduced.png");fx.ReducedEffects=false;fx.Sync(game.Run,game.presentation);game.HoldManualEnd(true);
        }
        static void HighEffects(MetroGame game)
        {
            var platform=MetroCityTrickRules.Platform(game.route);Fresh(game,new[]{platform});To(game,platform.z+platform.length-4);Swipe(game,0,1);
            while(game.Run.JumpElapsed<.14f)Step(game,120);Swipe(game,0,1);for(int i=0;i<14;i++)Step(game,120);
            var fx=game.presentation.GetComponent<MetroSkateEffects>();
            Check(game.Run.City180Active&&(fx.VisibleKinds&MetroSkateEffectKind.City180)!=0,"Actual second upward input from high platform produces the180 helix accent");Capture(game,"n2-city180.png");
        }
        static void LifecycleEffects(MetroGame game)
        {
            var fx=game.presentation.GetComponent<MetroSkateEffects>();
            for(int i=0;i<40;i++)fx.Sync(game.Run,game.presentation);
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<1000;i++)fx.Sync(game.Run,game.presentation);
            long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Check(allocated==0,"Warmed1000 actual effect Sync calls allocate zero managed bytes; allocation="+allocated);
            game.Pause();game.presentation.Sync(game.Run);
            Check(fx.ActiveRendererCount==0&&fx.VisibleKinds==MetroSkateEffectKind.None,"Pause immediately hides event/contact accents");
            Fresh(game,powers:new[]{8f});To(game,7.8f);Swipe(game,0,1);int guard=240;
            while(game.Run.Phase==RunPhase.Running&&guard-->0)Step(game,120);
            game.presentation.Sync(game.Run);
            Check(guard>0&&game.Run.Phase==RunPhase.PowerChoice&&fx.ActiveRendererCount==0,"Actual power checkpoint/card phase clears movement accents");
            Require(game.Run.SelectPower(PowerKind.Magnet),"Actual card selection rejected");game.presentation.Sync(game.Run);
            Check(fx.TakeoffBursts<=1&&(fx.VisibleKinds&MetroSkateEffectKind.Takeoff)==0,"Returning from card selection does not replay an old jump burst");
            game.EndProductRun();game.presentation.Sync(game.Run);Check(fx.ActiveRendererCount==0,"Real abort/result hides movement accents");
            Fresh(game);Check(fx.TakeoffBursts==0&&fx.LandingBursts==0&&fx.WallExitBursts==0,"New run clears burst counters without stale event playback");
            Swipe(game,0,1);for(int i=0;i<15;i++)Step(game,120);
            fx.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);fx.Sync(game.Run,game.presentation);
            Check(fx.ActiveRendererCount==0,"Application background callback immediately suppresses all movement renderers");
            fx.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);fx.Sync(game.Run,game.presentation);
            Check((fx.VisibleKinds&MetroSkateEffectKind.Takeoff)==0,"Foreground callback baselines history without replaying the old burst");
            fx.enabled=false;Check(fx.ActiveRendererCount==0,"Disabling the component immediately hides its pool");fx.enabled=true;fx.Sync(game.Run,game.presentation);
        }
    }
}
