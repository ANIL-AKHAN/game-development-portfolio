#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MetroDrift
{
    public sealed partial class MetroCitySmoke
    {
        void Clarity()
        {
            Store("N3-clarity-real-input");
            var view=game.presentation;
            var fx=view.SkateEffects;
            var finish=view.followCamera.GetComponent<MetroImageFinish>();
            U(finish&&Mathf.Abs(finish.detail-.28f)<.0001f,
                "Native saved camera has bounded0.28 detail finishing, not a thumbnail/upscaled mockup");
            U(fx&&MetroSkateEffects.CategoryCount==8,
                "Native movement-effects component exposes eight bounded effect families");
            // Explicit component focus callback fixture. This is background native
            // rendering, not a claim that an OS window or a phone gained focus.
            fx.SendMessage("OnApplicationFocus",true);
            fx.SendMessage("OnApplicationPause",false);
            int rendererCount=0;bool captured=false;
            var observed=new HashSet<int>();
            for(int lane=-1;lane<=1;lane+=2)
            {
                observed.Clear();
                for(int variant=0;variant<3;variant++)
                {
                    var wall=new RouteItem{kind=ItemKind.WallRide,lane=lane,z=32,height=.8f,length=24,
                        instanceId=1491000+variant,templateIndex=-1};
                    var definition=new MetroRunDefinition(MetroProductCatalog.LevelId(0),
                        "Native artistic wall contact",MetroMode.Career,0,0,140,0,
                        new[]{wall},Array.Empty<float>());
                    game.StartProductRun(definition);
                    game.Move(lane);Flush();
                    int guard=60*25;
                    while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<30.2f&&guard-->0)Tick(60);
                    Require(guard>0&&game.Run.Phase==RunPhase.Running,"Native wall approach failed");
                    game.Jump();Tick(60);
                    while(game.Run.Phase==RunPhase.Running&&!game.Run.WallRiding&&guard-->0)Tick(60);
                    Require(guard>0&&game.Run.WallRiding,"Native real jump did not catch the authored wall");
                    int expected=(int)((wall.instanceId%3+game.Run.WallRideEntries%3)%3);
                    U(view.WallStyleActive&&view.WallStyleVariant==expected&&
                        view.WallStyleSourceVertexCount>1000,
                        "Native real contact selects deterministic mesh-anchored wall style, lane"+lane+" variant"+expected);
                    observed.Add(view.WallStyleVariant);
                    float foot=0,anchor=0;int samples=0;bool held=false;
                    while(game.Run.Phase==RunPhase.Running&&game.Run.WallRiding&&guard-->0)
                    {
                        Tick(60);
                        if(!game.Run.WallRiding)break;
                        foot=Mathf.Max(foot,view.MaxFootError());
                        anchor=Mathf.Max(anchor,view.WallStyleSupportError);
                        samples++;
                        if(!held&&game.Run.CurrentWallRideDistance>=5)
                        {
                            held=true;
                            U((fx.VisibleKinds&MetroSkateEffectKind.WallContact)!=0&&ClarityVisibleLines(fx)>0,
                                "Native actual LineRenderer wall-contact accents are visible, lane"+lane+" variant"+expected);
                            if(rendererCount==0)rendererCount=fx.RendererCount;
                            U(fx.RendererCount==MetroSkateEffects.PoolSize&&fx.RendererCount==rendererCount&&
                                fx.EffectRoot.GetComponentsInChildren<LineRenderer>(true).Length==rendererCount,
                                "Native movement-effect pool stays exactly22 owned renderers, lane"+lane+" variant"+expected);
                            string state=ClarityRuleState(game.Run);int events=0;
                            Action<MetroRunEvent> listener=_=>events++;game.Run.EventRaised+=listener;
                            var rotation=fx.EffectRoot.rotation;
                            var deck=view.board.localRotation;
                            try
                            {
                                for(int i=0;i<30;i++)Flush();
                                U(events==0&&ClarityRuleState(game.Run)==state&&
                                    Quaternion.Angle(deck,view.board.localRotation)<.001f&&
                                    Quaternion.Angle(rotation,fx.EffectRoot.rotation)<.001f,
                                    "Native repeated presentation Sync preserves canonical time/position/score/events and does not compound style, lane"+lane+" variant"+expected);
                            }
                            finally{game.Run.EventRaised-=listener;}
                            if(!captured)
                            {
                                Capture("clarity-wall-contact");
                                float time=game.Run.Time;var euler=view.WallStyleEuler;
                                game.Pause();
                                U(game.Run.Phase==RunPhase.Paused&&fx.ActiveRendererCount==0&&ClarityVisibleLines(fx)==0,
                                    "Native Pause synchronously clears movement lines before another frame/Sync");
                                game.Action();
                                while(game.Run.Phase==RunPhase.Countdown&&guard-->0)
                                {
                                    Tick(60);
                                    Require(game.Run.Time==time&&Vector3.Distance(view.WallStyleEuler,euler)<.0001f,
                                        "Countdown advanced simulation or wall pose");
                                }
                                Require(guard>0&&game.Run.Phase==RunPhase.Running,"Native wall resume countdown failed");
                                Tick(60);
                                U(game.Run.WallRiding&&view.WallStyleActive&&
                                    (fx.VisibleKinds&MetroSkateEffectKind.WallContact)!=0&&ClarityVisibleLines(fx)>0&&fx.RendererCount==rendererCount,
                                    "Native countdown freezes simulation/style; resume restores real contact without another pool");
                            }
                        }
                    }
                    U(guard>0&&held&&samples>=20&&foot<.01f&&anchor<.001f,
                        "Native sixty-Hz wall contact holds actual feet<0.01m and support<0.001m, lane"+lane+" variant"+expected);
                    U(game.Run.LastWallRideExit==MetroWallrideExit.WallEnd&&!game.Run.Grounded&&
                        !view.WallStyleActive&&(fx.VisibleKinds&MetroSkateEffectKind.WallExit)!=0,
                        "Native wall end naturally releases to airborne baseline and its own exit accent, lane"+lane+" variant"+expected);
                    if(!captured)Capture("clarity-wall-exit-air");
                    while(game.Run.Phase==RunPhase.Running&&!game.Run.Grounded&&guard-->0)Tick(60);
                    Require(guard>0&&game.Run.Grounded,"Native natural wall exit failed to land");
                    Tick(60);
                    U(game.Run.CleanWallRideLandings==1&&game.Run.WallRideBonusScore==30&&
                        game.Run.CityTrickBonusScore==0&&(fx.VisibleKinds&MetroSkateEffectKind.Landing)!=0&&ClarityVisibleLines(fx)>0,
                        "Native real wall exit landing pays original30 once and renders touchdown ring, lane"+lane+" variant"+expected);
                    if(!captured){Capture("clarity-landing");captured=true;}
                    End();
                    U(fx.ActiveRendererCount==0&&ClarityVisibleLines(fx)==0,
                        "Native actual result/abort removes movement accents, lane"+lane+" variant"+expected);
                }
                U(observed.Count==3,"Native genuine contacts exercise all three artistic wall styles on lane"+lane);
            }

            // Separate real jump/carve run, with no patched distance, grounded
            // flags, counters, private fields or rendering-only fake action.
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),
                "Native clarity jump and carve",MetroMode.Career,0,0,140,0,
                Array.Empty<RouteItem>(),Array.Empty<float>()));
            Flush();
            U(!view.WallStyleActive&&fx.RendererCount==rendererCount&&fx.TakeoffBursts==0&&fx.LandingBursts==0,
                "Native new run resets wall style and transient counters while retaining the fixed pool");
            game.Move(1);Tick(60);
            U((fx.VisibleKinds&MetroSkateEffectKind.Carve)!=0&&ClarityVisibleLines(fx)>0,
                "Native real lane movement emits readable carve ribbons");
            int jumpGuard=60*10;
            while(Mathf.Abs(game.Run.X-game.Run.Target)>.001f&&jumpGuard-->0)Tick(60);
            game.Jump();Tick(60);Tick(60);
            U((fx.VisibleKinds&MetroSkateEffectKind.Takeoff)!=0&&ClarityVisibleLines(fx)>0&&fx.TakeoffBursts==1,
                "Native explicit real jump emits a single visible takeoff event");
            while(!game.Run.Grounded&&game.Run.Phase==RunPhase.Running&&jumpGuard-->0)Tick(60);
            Tick(60);
            U(jumpGuard>0&&fx.LandingBursts==1&&(fx.VisibleKinds&MetroSkateEffectKind.Landing)!=0,
                "Native genuine jump landing emits one touchdown event without scene instantiation");
            End();
            completed.Add("clarity");
        }

        static int ClarityVisibleLines(MetroSkateEffects fx)
        {
            if(!fx||!fx.EffectRoot)return 0;
            int visible=0;
            foreach(var line in fx.EffectRoot.GetComponentsInChildren<LineRenderer>(true))
            {
                if(!line.enabled||!line.gameObject.activeInHierarchy||line.widthMultiplier<=.00001f||line.startColor.a<=.00001f)continue;
                Require(line.positionCount>=3,"Native active movement line is empty");
                for(int i=0;i<line.positionCount;i++)
                {
                    Vector3 p=line.GetPosition(i);
                    Require(!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&
                        !float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z),
                        "Native movement line contains nonfinite coordinates");
                }
                visible++;
            }
            return visible;
        }

        static string ClarityRuleState(MetroRun run)=>string.Join("|",run.Time,run.Distance,run.X,run.Y,
            run.VelocityY,run.Score,run.Chips,run.Jumps,run.Landings,run.CleanWallRideLandings,
            run.WallRideEntries,run.WallRideId,run.CurrentWallRideDistance,run.Phase,run.WallRideBonusScore,run.CityTrickBonusScore);
    }
}
#endif
