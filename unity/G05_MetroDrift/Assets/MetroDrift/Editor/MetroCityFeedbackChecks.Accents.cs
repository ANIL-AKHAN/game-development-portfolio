using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace MetroDrift.Editor
{
    public static partial class MetroCityFeedbackChecks
    {
        static MetroRunDefinition AccentFixture(MetroGame game,bool high)
        {
            int index=game.route.items.FindIndex(item=>item.kind==ItemKind.Platform);
            var item=high?game.route.items[index].Copy():new RouteItem{kind=ItemKind.GrindRail,lane=0,z=32,height=.55f,length=24,templateIndex=-1};
            item.instanceId=1470701;item.lane=0;if(high)item.templateIndex=index;
            return new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P7 actual accent entry",MetroMode.Career,0,0,140,0,new[]{item},Array.Empty<float>());
        }
        static void Accent180Entry(MetroGame game,MetroCityFeedback feedback)
        {
            game.StartProductRun(AccentFixture(game,true));feedback.Sync(game.Run);
            var platform=game.Run.Items.First(item=>item.kind==ItemKind.Platform);int guard=2400;
            while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<platform.z+platform.length-4&&guard-->0)AudioTick(game,feedback);
            Require(guard>0&&game.Run.Grounded,"P7 actual high-ramp approach failed");game.Jump();
            while(game.Run.JumpElapsed<.14f&&game.Run.Phase==RunPhase.Running&&guard-->0)AudioTick(game,feedback);
            int plays=feedback.AccentPlayRequests;game.Jump();feedback.Sync(game.Run);
            Require(guard>0&&game.Run.City180Active&&game.Run.City180Entries==1&&feedback.AccentPlayRequests==plays+1,
                "Real second upward input did not produce exactly one actual accent.Play call");
        }
        static IEnumerable<string> AccentScene(MetroGame game,MetroCityFeedback feedback)
        {
            var checks=new List<string>();game.EndProductRun();
            Accent180Entry(game,feedback);int plays=feedback.AccentPlayRequests;var source=feedback.AccentSource;
            Require(source&&source.clip&&source==feedback.OwnedSources.Single(value=>!value.loop),"Accent is not the one real owned non-loop source");
            for(int i=0;i<400;i++)feedback.Sync(game.Run);
            Require(feedback.AccentPlayRequests==plays&&OwnedSources(game).Length==4,"Repeated same-pose Sync replayed180 accent or grew sources");
            game.EndProductRun();game.StartProductRun(AudioFixture());feedback.Sync(game.Run);
            Require(feedback.AccentPlayRequests==plays&&!source.isPlaying,"New ordinary run replayed stale180 count or left accent active");game.EndProductRun();
            game.StartProductRun(AccentFixture(game,false));feedback.Sync(game.Run);int guard=2400;
            while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<27.2f&&guard-->0)AudioTick(game,feedback);game.Jump();
            while(game.Run.Phase==RunPhase.Running&&!game.Run.Grinding&&guard-->0)AudioTick(game,feedback);
            Require(guard>0&&game.Run.Grinding,"P7 actual boardslide accent fixture missed rail");
            float until=game.Run.Distance+.2f;while(game.Run.Distance<until)AudioTick(game,feedback);
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float clock=1000+game.Run.Time;
            plays=feedback.AccentPlayRequests;game.HoldManualBegin(point,false,clock);game.HoldManualUpdate(point,clock+.221f);feedback.Sync(game.Run);
            Require(game.Run.Boardsliding&&game.Run.BoardslideEntries==1&&feedback.AccentPlayRequests==plays+1,
                "Real held boardslide acceptance did not produce exactly one actual accent.Play");
            plays=feedback.AccentPlayRequests;for(int i=0;i<400;i++)feedback.Sync(game.Run);
            Require(feedback.AccentPlayRequests==plays&&feedback.AccentSource==source&&feedback.OwnedSources.Count==4,"Boardslide Sync repeated accent request or added voice");
            game.HoldManualEnd(true);game.EndProductRun();feedback.Sync(game.Run);
            Require(!source.isPlaying&&feedback.AccentPlayRequests==plays,"Cancelling held slide/ending run replayed accent");
            checks.Add("Actual high-ramp second-up and actual rail220ms hold each call the single owned accent.Play exactly once;400 repeated Syncs and new-run/cancel add no stale accents");
            return checks;
        }
    }
}
