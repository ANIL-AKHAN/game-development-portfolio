using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // OFF-ASSETS S8. Public UI/API must be integrated before promotion.
    public static partial class MetroStreetChecks
    {
        static MetroRunDefinition HighlightDefinition(RouteItem[] items,float length=140)=>new MetroRunDefinition(
            MetroProductCatalog.LevelId(0),"QA genuine highlight",MetroMode.Career,0,0,length,0,items,Array.Empty<float>());
        static void HighlightPose(MetroGame game)
        {game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}
        static ulong HighlightPixels(MetroHighlightView replay)
        {
            replay.RenderNow();var texture=replay.Texture;var previous=RenderTexture.active;
            var image=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();
                ulong hash=1469598103934665603;
                unchecked{var pixels=image.GetPixels32();for(int i=0;i<pixels.Length;i+=11){hash=(hash^pixels[i].r)*1099511628211;hash=(hash^pixels[i].g)*1099511628211;hash=(hash^pixels[i].b)*1099511628211;}}
                return hash;
            }
            finally{RenderTexture.active=previous;Object.DestroyImmediate(image);}
        }
        static void MatchHighlightPose(MetroHighlightView replay,MetroRunHighlights.Sample sample)
        {
            Require(Vector3.Distance(replay.Rider.localPosition,sample.Rider.Position)<.001f&&Quaternion.Angle(replay.Rider.localRotation,sample.Rider.Rotation)<.1f&&
                Vector3.Distance(replay.Body.localPosition,sample.Body.Position)<.001f&&Quaternion.Angle(replay.Board.localRotation,sample.Board.Rotation)<.1f,
                "Replay did not apply actual recorded rider/body/board local pose");
            Require(replay.Bones.Length==13,"Replay lost original thirteen-bone rig");
            for(int i=0;i<13;i++)Require(Vector3.Distance(replay.Bones[i].localPosition,sample.Bones[i].Position)<.001f&&
                Quaternion.Angle(replay.Bones[i].localRotation,sample.Bones[i].Rotation)<.1f,"Replay bone differs from exact real sample: "+i);
        }
        public static IEnumerable<string> HighlightsScene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Highlights-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");product.OpenHome();
                game.StartProductRun(HighlightDefinition(Array.Empty<RouteItem>()));
                Require(game.Highlights&&game.Highlights.RecentCount<=1,"Highlight recorder missing or retained previous run samples");
                HighlightPose(game);int beforeGap=game.Highlights.RecentCount;
                for(int step=0;step<120;step++)game.Advance(1f/120);HighlightPose(game);
                Require(game.Highlights.RecentCount==beforeGap+1,"One actual presented pose after a one-second gap backfilled duplicate12Hz samples");
                Require(game.Run.Jump(),"Empty-jump highlight fixture rejected");
                while(!game.Run.Grounded&&game.Run.Phase==RunPhase.Running)SceneAdvance(game);
                game.EndProductRun();HighlightPose(game);
                Require(game.Highlights.MarkerCount==0&&!game.Highlights.Available,"Raw empty Land created a fake successful highlight");

                var baseline=WallRun(game.route);CatchWall(baseline,120,"highlight fatal baseline");WallLand(baseline,120,"highlight fatal baseline");
                int blockTemplate=game.route.items.FindIndex(item=>item.kind==ItemKind.Block);
                var block=new RouteItem{kind=ItemKind.Block,lane=1,z=baseline.Distance,height=0,instanceId=931001,templateIndex=blockTemplate};
                game.StartProductRun(HighlightDefinition(new[]{Wall(),block}));
                FinalLane(game.Run,1);
                while(game.Run.Distance<20-game.Run.CurrentSpeed*.15f&&game.Run.Phase==RunPhase.Running){FinalLane(game.Run,1);SceneAdvance(game);}
                Require(game.Run.Jump(),"Highlight landing collision jump rejected");int fatalGuard=120*8;
                while(game.Run.Phase==RunPhase.Running&&fatalGuard-->0)SceneAdvance(game);
                Require(game.Run.EndReason==MetroEndReason.Collision&&game.Run.Grounded&&game.Run.CleanWallRideLandings==0&&game.Highlights.MarkerCount==0&&!game.Highlights.Available,
                    "Same-Step raw landing/fatal collision produced a clean highlight");
                checks.Add("Actual empty landing and genuine wall landing collided in the same Step produce no successful highlight");

                // Real simulation exceeds ten minutes. Eighty genuine obstacle landings
                // fill the marker ring; a later higher-ranked wall landing must win.
                var items=new List<RouteItem>();int barrierTemplate=game.route.items.FindIndex(item=>item.kind==ItemKind.Barrier);
                for(int i=0;i<80;i++)items.Add(new RouteItem{kind=ItemKind.Barrier,lane=1,z=20+i*25,height=.65f,instanceId=932000+i,templateIndex=barrierTemplate});
                items.Add(new RouteItem{kind=ItemKind.WallRide,lane=1,z=9300,height=.8f,length=24,instanceId=933001,templateIndex=-1});
                game.StartProductRun(HighlightDefinition(items.ToArray(),10000));int nextBarrier=0;bool wallJump=false,caught=false;
                int guard=60*800,frames=0;float markerTime=-1;
                while(game.Run.Phase==RunPhase.Running&&guard-->0)
                {
                    FinalLane(game.Run,1);
                    if(nextBarrier<80&&game.Run.Distance>=items[nextBarrier].z-game.Run.CurrentSpeed*.28f)
                    {Require(game.Run.Jump(),"Late highlight actual hazard jump rejected: "+nextBarrier);nextBarrier++;}
                    if(!wallJump&&game.Run.Distance>=9300-game.Run.CurrentSpeed*.15f)
                    {Require(game.Run.Jump(),"Late highlight wall jump rejected");wallJump=true;}
                    game.Advance(1f/60);frames++;caught|=game.Run.WallRiding;
                    if(frames%5==0||game.Run.CleanWallRideLandings>0)HighlightPose(game);
                    if(game.Run.CleanWallRideLandings>0&&markerTime<0)markerTime=game.Run.Time;
                    if(markerTime>0&&game.Run.Time>=markerTime+3.2f)break;
                    Require(game.Highlights.RecentCount<=145&&game.Highlights.MarkerCount<=64&&game.Highlights.ClipCount<=81,"Highlight ring/marker/clip capacity grew beyond contract");
                }
                Require(guard>0&&game.Run.Phase==RunPhase.Running&&game.Run.Time>600&&caught&&game.Run.CleanWallRideLandings==1&&game.Run.Tricks>=80,
                    "Long real highlight fixture did not complete all genuine skills: z="+game.Run.Distance+" "+game.Run.Reason);
                game.EndProductRun();HighlightPose(game);var recording=game.Highlights;
                Require(recording.Available&&recording.MarkerCount==64&&recording.RecentCount<=145&&recording.ClipCount>=2&&recording.ClipCount<=81&&
                    recording.BestAction==MetroPulseAction.WallRideLanding&&recording.StartTime>590&&recording.StartTime>=markerTime-3.15f&&recording.EndTime<=markerTime+3.02f,
                    "Recorder failed recent bounded best clip after600 active seconds");
                for(int i=1;i<recording.ClipCount;i++)Require(recording.ClipSample(i).Time>recording.ClipSample(i-1).Time&&
                    recording.ClipSample(i).Bones.Length==13,"Replay timestamps are duplicated/backfilled or rig count changed");
                int recent=recording.RecentCount,clip=recording.ClipCount;for(int i=0;i<100;i++)HighlightPose(game);
                Require(recording.RecentCount==recent&&recording.ClipCount==clip,"Repeated/final Sync fabricated replay samples");
                checks.Add("Real80 obstacle skills plus a wall skill after600s retain only145 recent poses/64 markers/81 clip samples and select genuine recent wall landing without backfilled timestamps");

                game.SendMessage("UpdateUI");Require(product.ResultHighlightButton.interactable,"Actual result did not offer available highlight");
                string profile=product.Profile.ToJson();float time=game.Run.Time,distance=game.Run.Distance;int score=game.Run.Score,events=0;
                long issued=product.Profile.IssuedSequence,settled=product.Profile.SettledSequence;
                Action<MetroRunEvent> countEvent=_=>events++;game.Run.EventRaised+=countEvent;
                try
                {
                    product.ResultHighlightButton.onClick.Invoke();var replay=game.GetComponent<MetroHighlightView>();
                    Require(replay&&replay.Playing&&product.HighlightScreen.activeInHierarchy&&product.HighlightImage.texture==replay.Texture&&product.HighlightScreen.transform.Find("Replay label").GetComponent<UnityEngine.UI.Text>().text.Contains("TEKRAR")&&product.HighlightTitle.text.Length>0,
                        "Actual result replay callback did not open explicitly labeled private render view");
                    Require(replay.Rider.GetComponentsInChildren<MonoBehaviour>(true).Length==0&&replay.Rider.GetComponentsInChildren<AudioSource>(true).Length==0&&
                        replay.Rider.GetComponentsInChildren<AudioListener>(true).Length==0&&replay.ReplayCamera.cullingMask==(1<<replay.ReplayLayer),
                        "Replay clone ran gameplay/audio scripts or camera is not isolated");
                    int a=0,b=recording.ClipCount-1;
                    replay.ApplySample(recording.ClipSample(a).Time);MatchHighlightPose(replay,recording.ClipSample(a));ulong imageA=HighlightPixels(replay);
                    replay.ApplySample(recording.ClipSample(b).Time);MatchHighlightPose(replay,recording.ClipSample(b));ulong imageB=HighlightPixels(replay);
                    Require(imageA!=imageB,"Two actual recorded poses rendered identical replay images");
                    capture("s8-highlight-replay.png");
                    int wall=Enumerable.Range(0,recording.ClipCount).OrderByDescending(index=>Quaternion.Angle(recording.ClipSample(index).Rider.Rotation,Quaternion.identity)).First();
                    Require(Quaternion.Angle(recording.ClipSample(wall).Rider.Rotation,Quaternion.identity)>50,"Actual replay has no recorded wall-bank pose for visual acceptance");
                    replay.ApplySample(recording.ClipSample(wall).Time);replay.RenderNow();capture("s8-highlight-wall.png");
                    replay.ApplySample(recording.ClipSample(b).Time);replay.RenderNow();capture("s8-highlight-landing.png");
                    for(int i=0;i<500;i++)replay.Tick(1f/60);
                    Require(game.Run.Time==time&&game.Run.Distance==distance&&game.Run.Score==score&&events==0&&product.Profile.IssuedSequence==issued&&
                        product.Profile.SettledSequence==settled&&product.Profile.ToJson()==profile,"Replay advanced rules/events/profile/settlement");
                    product.CloseHighlight();
                    Require(!replay.Playing&&!product.HighlightScreen.activeInHierarchy&&product.ResultScreen.activeInHierarchy&&product.Profile.ToJson()==profile,
                        "Close failed Result→Replay→Result or changed reward state");
                    checks.Add("Actual replay applies exact recorded13-bone/rider/body/board poses and renders two different images;500 ticks/Close leave simulation, events, profile and settlement unchanged");
                }
                finally{game.Run.EventRaised-=countEvent;}
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Replay broke batch silence");
                checks.Add("Private replay clones contain no audio/gameplay scripts; explicit TEKRAR UI is separate from result and batch remains silent (no video export claim)");
            }
            finally{product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
