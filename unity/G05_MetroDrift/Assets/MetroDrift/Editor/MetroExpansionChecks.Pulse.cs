using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroExpansionChecks
    {
        static RouteItem PulseBarrier(float z,long id,int template=-1)=>new RouteItem{kind=ItemKind.Barrier,lane=0,z=z,height=.65f,instanceId=id,templateIndex=template};
        static MetroRunDefinition PulseDefinition(RouteItem[] items,float[] powers=null)=>new MetroRunDefinition(
            MetroProductCatalog.LevelId(0),"QA seri",MetroMode.Career,0,0,300,0,items.OrderBy(item=>item.z).ToArray(),powers??Array.Empty<float>());
        static MetroRun PulseRun(MetroRoute route,RouteItem[] items=null,float[] powers=null)=>new MetroRun(route,PulseDefinition(items??Array.Empty<RouteItem>(),powers)){Phase=RunPhase.Running};
        static void PulseHazardJump(MetroRun run,float hazard,int hz)
        {
            StepTo(run,hazard-run.CurrentSpeed*.28f,hz);Require(run.Jump(),"Pulse hazard approach jump rejected at "+run.Distance);
            int guard=hz*3;
            while(run.Phase==RunPhase.Running&&!run.Grounded&&guard-->0)run.Step(1f/hz);
            Require(run.Phase==RunPhase.Running&&run.Grounded,"Pulse hazard jump did not land: "+run.Reason);
        }
        static void CheckPulseLandingCollision(MetroRoute route,bool shield)
        {
            // A zero-height test obstacle is touched only at floor contact, so the
            // landing event and collision genuinely occur in the same Step.
            var run=PulseRun(route,new[]{PulseBarrier(20,82001),new RouteItem{kind=ItemKind.Block,lane=0,z=25.6f,height=0,instanceId=82002}},shield?new[]{10f}:null);
            if(shield){StepTo(run,11,120);Require(run.SelectPower(PowerKind.Shield),"Pulse collision shield setup failed");}
            StepTo(run,20-run.CurrentSpeed*.28f,120);Require(run.Jump(),"Pulse collision jump rejected");
            int guard=360;bool collided=false;
            while(run.Phase==RunPhase.Running&&guard-->0)
            {
                int previous=run.PulseBonusScore;run.Step(1f/120);
                if(run.Phase==RunPhase.Result||run.ShieldBlocks>0)
                {
                    collided=true;
                    Require(run.Grounded&&run.Tricks==1&&run.PulseBonusScore==previous&&run.PulseBonusScore==10&&run.PulseChain==0,
                        "A same-Step obstacle landing awarded a queued Pulse trick or retained its chain: shield="+shield+" z="+run.Distance+" bonus="+run.PulseBonusScore);
                    break;
                }
            }
            Require(collided&&(shield?run.Phase==RunPhase.Running:run.EndReason==MetroEndReason.Collision),"Pulse landing collision was not actually exercised");
        }
        public static IEnumerable<string> U2Rules(MetroRoute source)
        {
            var checks=new List<string>();MetroRunSummary persisted=null;
            foreach(float speed in new[]{12f,15f,18f})
            {
                var route=Object.Instantiate(source);route.firstSpeed=route.secondSpeed=speed;
                try
                {
                    foreach(int hz in new[]{30,60,120})
                    {
                        string context=speed+"m/s "+hz+"Hz";
                        var empty=PulseRun(route);
                        for(int jump=0;jump<3;jump++)
                        {
                            Require(empty.Jump(),"Empty jump setup rejected");
                            int guard=hz*3;while(!empty.Grounded&&empty.Phase==RunPhase.Running&&guard-->0)empty.Step(1f/hz);
                        }
                        Require(empty.Tricks==3&&empty.PulseChain==0&&empty.PulseBonusScore==0,"Empty-ground jump spam earned Pulse credit: "+context);
                        var barriers=new[]{PulseBarrier(20,81001),PulseBarrier(50,81002),PulseBarrier(80,81003),PulseBarrier(110,81004)};
                        var run=PulseRun(route,barriers);
                        foreach(var barrier in barriers)PulseHazardJump(run,barrier.z,hz);
                        Require(run.HazardClears==4&&run.Tricks==4&&run.PulseChain==8&&run.PulseBest==8&&run.PulseMultiplier==4&&run.PulseBonusScore==200&&run.Chips==0,
                            "Actual eight-event Pulse chain/tier/score diverged: "+context+" chain="+run.PulseChain+" best="+run.PulseBest+" tier="+run.PulseMultiplier+" score="+run.PulseBonusScore);
                        int awarded=run.PulseBonusScore;
                        foreach(var phase in new[]{RunPhase.Paused,RunPhase.Countdown,RunPhase.PowerChoice})
                        {
                            run.Phase=phase;float time=run.Time,left=run.PulseTimeRemaining;run.Step(10);
                            Require(run.Time==time&&run.PulseTimeRemaining==left&&run.PulseChain==8,"A stopped phase consumed the Pulse window: "+phase+" "+context);
                        }
                        run.Phase=RunPhase.Running;
                        for(int i=0;i<Mathf.CeilToInt(5.25f*hz);i++)run.Step(1f/hz);
                        Require(run.PulseChain==0&&run.PulseMultiplier==1&&run.PulseTimeRemaining==0&&run.PulseBest==8&&run.PulseBonusScore==awarded,
                            "Active-time timeout did not reset the chain while preserving earned score/best: "+context);
                        run.Abort();persisted=run.CreateSummary();
                        checks.Add("Actual hazard/trick series reaches eight events and capped4x/200score at "+context+"; empty jumps, stopped phases and active timeout behave correctly");
                    }
                }
                finally{Object.DestroyImmediate(route);}
            }

            var stable=PulseRun(source,new[]{new RouteItem{kind=ItemKind.Coin,lane=0,z=12,instanceId=83001},new RouteItem{kind=ItemKind.Platform,lane=0,z=20,height=.55f,length=100,ramp=8,instanceId=83002}});
            StepTo(stable,21.7f,120);Require(stable.Grounded&&stable.Surface>=0,"Same-platform index-shift setup failed");
            Require(stable.Jump(),"Same-platform ramp jump setup failed");
            int platformGuard=360;while(!stable.Grounded&&stable.Phase==RunPhase.Running&&platformGuard-->0)stable.Step(1f/120);
            Require(stable.Grounded&&stable.Tricks==1&&stable.PulseBonusScore==0&&stable.PulseChain==0&&!stable.Items.Any(item=>item.instanceId==83001),
                "A removed item changed the platform array index and invented a new-platform Pulse award");
            var changed=PulseRun(source,new[]{new RouteItem{kind=ItemKind.Platform,lane=0,z=20,height=.55f,length=65,ramp=.01f,instanceId=83003}});
            StepTo(changed,17,120);changed.Jump();platformGuard=360;
            while(!changed.Grounded&&changed.Phase==RunPhase.Running&&platformGuard-->0)changed.Step(1f/120);
            Require(changed.Grounded&&changed.Surface>=0&&changed.PulseChain==1&&changed.PulseBonusScore==10,"A real ground-to-platform trick landing did not qualify");
            int previousBonus=changed.PulseBonusScore;changed.Jump();platformGuard=360;
            while(!changed.Grounded&&changed.Phase==RunPhase.Running&&platformGuard-->0)changed.Step(1f/120);
            Require(changed.Tricks==2&&changed.PulseBonusScore==previousBonus&&changed.PulseChain==1,"A same-roof repeated jump farmed Pulse score");
            checks.Add("Real new-platform landing qualifies; same-platform spam and active-window index shifts do not");

            var grind=GrindRun(source);CatchRail(grind,120,"Pulse grind");FinishLanding(grind,120,"Pulse grind");
            Require(grind.GrindBonusScore==25&&grind.PulseChain==1&&grind.PulseBonusScore==10&&grind.Chips==0,"Clean grind and Pulse score were conflated or duplicated");
            checks.Add("A genuine clean grind supplies one Pulse action while retaining its separate25score-only landing bonus");
            var collisionRoute=Object.Instantiate(source);collisionRoute.firstSpeed=collisionRoute.secondSpeed=12;
            try{CheckPulseLandingCollision(collisionRoute,false);CheckPulseLandingCollision(collisionRoute,true);}
            finally{Object.DestroyImmediate(collisionRoute);}
            checks.Add("Fatal and shield-blocked collisions in the actual landing Step cancel queued Pulse landing awards and reset the chain");

            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new MetroProfileStore(directory);var profile=store.Load("{\"wallet\":19,\"best\":11}");long ticket=profile.BeginRun(persisted.RunId);
                Require(profile.Settle(persisted,ticket).Applied,"Pulse summary did not settle to the profile");store.Save(profile);
                var restored=new MetroProfileStore(directory).Load();
                Require(restored.Wallet==19&&restored.Level(0).BestScore==persisted.Score&&!restored.Settle(persisted,ticket).Applied,"Pulse score changed chips or paid twice across real disk reload");
                var summary=JsonUtility.FromJson<MetroRunSummary>(JsonUtility.ToJson(persisted));
                Require(summary.PulseBest==8&&summary.PulseBonusScore==200,"Pulse summary statistics failed serialization");
            }
            finally{CleanupExpansionProfile(directory);}
            checks.Add("Actual earned Pulse best/score serialize and settle once through an isolated real profile without currency inflation");
            return checks;
        }

        public static IEnumerable<string> U2Scene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");
                int template=game.route.items.FindIndex(item=>item.kind==ItemKind.Barrier);
                Require(template>=0,"Existing barrier view template is missing");
                var definition=PulseDefinition(new[]{PulseBarrier(20,84001,template),PulseBarrier(50,84002,template)},new[]{70f});
                game.StartProductRun(definition);var audio=game.GetComponent<MetroAudioFeedback>();Require(audio,"Actual scene audio component is missing");
                audio.Sync(game.Run);int powerRequests=audio.RequestCount(MetroSound.Power);
                foreach(float hazard in new[]{20f,50f})
                {
                    while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<hazard-game.Run.CurrentSpeed*.28f){game.Advance(1f/120);audio.Sync(game.Run);}
                    UpwardSoftwareSwipe(game);int guard=360;
                    while(game.Run.Phase==RunPhase.Running&&!game.Run.Grounded&&guard-->0){game.Advance(1f/120);game.presentation.Sync(game.Run);audio.Sync(game.Run);}
                    Require(game.Run.Grounded&&game.Run.Phase==RunPhase.Running,"Actual scene Pulse hazard jump failed: "+game.Run.Reason);
                }
                Require(game.Run.PulseChain==4&&game.Run.PulseMultiplier==2&&game.Run.PulseBonusScore==60,"Actual scene actions did not reach tier2 Pulse credit");
                Require(audio.RequestCount(MetroSound.Power)==powerRequests+1,"Pulse tier increase did not request exactly one actual audio cue");
                audio.Sync(game.Run);Require(audio.RequestCount(MetroSound.Power)==powerRequests+1,"Repeated observation replayed the Pulse tier cue");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Pulse cue broke batch silence");
                game.SendMessage("UpdateUI");
                Require(!MetroCityChecks.ContextLabel(game,"PULSE").text.Contains("×2"),
                    "Pulse feedback is missing or confused with the chip×2 power");
                Require(game.safeArea.GetComponentsInChildren<UnityEngine.UI.Text>().Count(text=>text.text.Contains("PULSE"))==1,
                    "More than one active Pulse context row covers the playfield");
                Require(product.ExpansionMeter&&!product.ExpansionMeter.gameObject.activeInHierarchy,"P5 old Pulse bar covers the new single context surface");
                float windowRemaining=game.Run.PulseTimeRemaining;
                for(int i=0;i<12;i++){game.Advance(1f/120);audio.Sync(game.Run);}
                game.SendMessage("UpdateUI");
                Require(game.Run.PulseTimeRemaining<windowRemaining&&MetroCityChecks.ContextLabel(game,"PULSE").gameObject.activeInHierarchy,
                    "Actual Pulse link-window clock did not shrink while its single contextual feedback remains visible");
                capture("u2-pulse-series.png");
                game.Pause();float remaining=game.Run.PulseTimeRemaining,time=game.Run.Time;
                for(int i=0;i<120;i++)game.Advance(1f/120);
                Require(game.Run.PulseChain==4&&game.Run.Time==time&&game.Run.PulseTimeRemaining==remaining,"Actual pause consumed Pulse time");
                game.actionButton.onClick.Invoke();for(int i=0;i<365;i++)game.Advance(1f/120);
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<70.1f)game.Advance(1f/120);
                Require(game.Run.Phase==RunPhase.PowerChoice&&game.Run.PulseChain==4,"Actual power gate lost the live Pulse chain");
                remaining=game.Run.PulseTimeRemaining;time=game.Run.Time;for(int i=0;i<120;i++)game.Advance(1f/120);
                Require(game.Run.Time==time&&game.Run.PulseTimeRemaining==remaining,"Actual power-card phase consumed Pulse time");
                game.powerButtons[0].onClick.Invoke();game.EndProductRun();
                var saved=new MetroProfileStore(directory).Load();
                Require(product.LastSummary.PulseBest==4&&product.LastSummary.PulseBonusScore==60&&saved.Wallet==19,"Actual scene settlement lost Pulse statistics or converted score to currency");
                checks.Add("Actual scene swipes build Pulse tier2 with one HUD row and one silent-batch audio cue; pause/card clocks and real disk settlement preserve it");
            }
            finally{product.RestoreDefaultStore();game.StartRun();CleanupExpansionProfile(directory);}
            return checks;
        }
    }
}
