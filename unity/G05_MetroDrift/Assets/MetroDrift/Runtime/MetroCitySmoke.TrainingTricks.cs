#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
namespace MetroDrift
{
    public sealed partial class MetroCitySmoke
    {
        void Training()
        {
            string directory=Store("P3-normal-isolation");var product=game.Product;
            // Exercise a recovered Daily reservation without owning a live session ticket.
            int day=MetroDailyRoute.DayKey(DateTime.UtcNow);product.Profile.ReserveDaily(MetroDailyRoute.Create(game.route,day),"native-recovered-reservation",day);
            var disk=new MetroProfileStore(directory);disk.Save(product.Profile);product.UseTestStore(directory);product.OpenHome();
            string profile=product.Profile.ToJson(),files=Files(directory),legacy=PlayerPrefs.GetString("MetroDrift.Unity.v1",null);long ticket=Ticket(product);
            game.QaMode=false;
            try
            {
                product.HomeTrainingButton.onClick.Invoke();U(product.TrainingScreen.activeInHierarchy&&product.TrainingLessonButtons.Length==6,"Actual school menu exposes six lessons");Capture("school-menu");
                for(int lesson=0;lesson<6;lesson++)
                {
                    if(lesson>0)product.TrainingSchoolButton.onClick.Invoke();product.TrainingLessonButtons[lesson].onClick.Invoke();
                    Require(game.Run.Mode==MetroMode.Training,"Actual lesson callback did not start Training");
                    var input=new LessonInput();int guard=120*16;
                    while(game.Run.Phase!=RunPhase.Result&&guard-->0){input.Drive(game,lesson);Tick();}
                    U(guard>0&&game.Run.Paid&&product.TrainingSucceeded&&MetroTrainingCatalog.Succeeded(game.Run,lesson)&&product.TrainingResultScreen.activeInHierarchy,
                        "Actual software input completes physical lesson and local nonfinancial result: "+lesson);
                    U(!game.QaMode&&product.Profile.ToJson()==profile&&Files(directory)==files&&Ticket(product)==ticket&&PlayerPrefs.GetString("MetroDrift.Unity.v1",null)==legacy&&
                        game.Ghost.Recording==null&&game.Ghost.Reference==null&&game.Highlights.RecentCount==0,
                        "QaMode=false lesson preserves complete profile/fileSHA/ticket/daily reservation/legacy preferences and ghost/replay isolation: "+lesson);
                    if(lesson==5)Capture("school-chain-result");
                }
                product.TrainingRetryButton.onClick.Invoke();End();
                U(!product.TrainingSucceeded&&product.Profile.ToJson()==profile&&Files(directory)==files,"Actual lesson Retry then abort remains financially isolated");
                completed.Add("training");
            }
            finally{game.QaMode=true;}
        }
        sealed class LessonInput
        {
            bool first,wall,last,hold,released;float time,clock;readonly Vector2 point=new Vector2(Screen.width*.5f,Screen.height*.4f);
            public void Drive(MetroGame game,int lesson)
            {
                var run=game.Run;int lane=lesson==3||lesson==5?1:0;
                if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target!=lane)Swipe(game,lane>run.Target?1:-1,0);
                if(lesson==0&&!first&&run.Distance>=34){Swipe(game,0,1);first=true;}
                if((lesson==1||lesson==5)&&run.Ducks==0&&run.Distance>=(lesson==1?29:25))Swipe(game,0,-1);
                if((lesson==2||lesson==4)&&!first&&run.Distance>=27.2f){Swipe(game,0,1);first=true;}
                if(lesson==3&&!wall&&run.Distance>=30.2f){Swipe(game,0,1);wall=true;}
                if(lesson==5&&!wall&&run.Distance>=33.8f){Swipe(game,0,1);wall=true;}
                if(lesson==4||lesson==5)
                {
                    if(!hold&&run.ManualAvailable){hold=true;time=run.Time;clock=1000+time;game.HoldManualBegin(point,false,clock);}
                    if(hold&&!released){game.HoldManualUpdate(point,clock+run.Time-time);if(run.Manualing&&run.CurrentManualDistance>=3.3f){game.HoldManualEnd();released=true;}}
                }
                if(lesson==5&&!last&&run.Distance>=72){Swipe(game,0,1);last=true;}
            }
        }
        void ContextTricks()
        {
            Store("P4-context-input");var source=game.route.items.FindIndex(item=>item.kind==ItemKind.Platform);var platform=game.route.items[source].Copy();
            platform.templateIndex=source;platform.instanceId=1480001;
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native controlled180",MetroMode.Career,0,0,140,0,new[]{platform},Array.Empty<float>()));
            To(platform.z+platform.length-4);Swipe(game,0,1);while(game.Run.JumpElapsed<.14f)Tick();
            float y=game.Run.Y,velocity=game.Run.VelocityY;int jumps=game.Run.Jumps;Swipe(game,0,1);Flush();
            U(game.Run.City180Active&&game.Run.City180Entries==1&&game.Run.Jumps==jumps&&game.Run.Y==y&&game.Run.VelocityY==velocity,
                "Native explicit second up swipe enters contextual180 without second jump/height");
            for(int i=0;i<22;i++)Tick();
            var actualSkin=MetroGhostController.FindSkin(game.presentation);
            U(actualSkin&&actualSkin.bones.Length==13&&actualSkin.sharedMesh.isReadable&&game.presentation.MaxFootError()<.012f,
                "Native actual thirteen-bone/PULSE model keeps reachable foot contact during controlled180");Capture("180-middle");
            int guard=720;while(!game.Run.Grounded&&game.Run.Phase==RunPhase.Running&&guard-->0)Tick();
            U(guard>0&&game.Run.CleanCity180s==1&&game.Run.CitySwitchStance&&game.Run.CityTrickBonusScore==35&&Quaternion.Angle(game.presentation.rider.rotation,Quaternion.identity)>170,
                "Native genuine controlled180 clean landing retains switch stance and pays35 once");To(110);EndP4AndVerify();ReplayCity(true);
            var rail=new RouteItem{kind=ItemKind.GrindRail,lane=0,z=32,height=.55f,length=24,instanceId=1480002,templateIndex=-1};
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native held boardslide",MetroMode.Career,0,0,140,0,new[]{rail},Array.Empty<float>()));
            To(27.2f);Swipe(game,0,1);guard=720;while(!game.Run.Grinding&&game.Run.Phase==RunPhase.Running&&guard-->0)Tick();To(game.Run.Distance+.2f);
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float clock=1000+game.Run.Time;
            game.HoldManualBegin(point,false,clock);game.HoldManualUpdate(point,clock+.221f);Flush();
            U(game.Run.Boardsliding&&!game.Run.Manualing&&game.Run.BoardslideEntries==1,"Native hold on actual rail selects boardslide instead of manual");
            for(int i=0;i<30;i++)Tick();Capture("boardslide-middle");
            while(game.Run.Phase==RunPhase.Running&&(game.Run.Grinding||!game.Run.Grounded)&&guard-->0)Tick();
            U(guard>0&&game.Run.CleanBoardslides==1&&game.Run.CityTrickBonusScore==30&&game.Run.CleanGrindLandings==1,"Native actual rail-end/landing commits separate boardslide30 once");
            int bonus=game.Run.CityTrickBonusScore;To(100);U(game.Run.CityTrickBonusScore==bonus,"Native repeated grounded steps cannot farm contextual trick score");EndP4AndVerify();ReplayCity(false);completed.Add("context");
        }
        void EndP4AndVerify()
        {
            var profile=game.Product.Profile;float flow=profile.CityState("city-flow-01").Progress,tech=profile.CityState("city-tech-01").Progress;
            float distance=game.Run.Distance;int grinds=game.Run.CleanGrindLandings;End();
            U(game.Product.LastSummary.RunId==game.Run.Id&&profile.CityAppliedSequence==profile.SettledSequence&&
                Mathf.Abs(profile.CityState("city-flow-01").Progress-Mathf.Min(1200,flow+distance))<.01f&&
                Mathf.Abs(profile.CityState("city-tech-01").Progress-Mathf.Min(3,tech+grinds))<.001f,
                "Actual P4 scene result advances only first-open P5 targets from genuine distance/grind summary once (not MODEL fixture)");
        }
        void ReplayCity(bool turn)
        {
            var clip=game.Highlights;Require(clip&&clip.Available,"Contextual move produced no actual highlight");
            var middle=Enumerable.Range(0,clip.ClipCount).Select(clip.ClipSample).FirstOrDefault(sample=>turn?
                Quaternion.Angle(Quaternion.identity,sample.Rider.Rotation)>45&&Quaternion.Angle(Quaternion.identity,sample.Rider.Rotation)<170:
                Mathf.Abs(Mathf.DeltaAngle(sample.Board.Rotation.eulerAngles.y,90))<1);
            Require(middle!=null,"Actual clip lacks contextual intermediate pose");
            string profile=game.Product.Profile.ToJson();int score=game.Run.Score,bonus=game.Run.CityTrickBonusScore,events=0;Action<MetroRunEvent> count=_=>events++;game.Run.EventRaised+=count;
            try
            {
                game.Product.ResultHighlightButton.onClick.Invoke();var replay=game.Product.HighlightView;replay.ApplySample(middle.Time);replay.RenderNow();
                U(replay.Playing&&replay.Bones.Length==13&&Quaternion.Angle(replay.Rider.localRotation,middle.Rider.Rotation)<.1f&&Quaternion.Angle(replay.Board.localRotation,middle.Board.Rotation)<.1f,
                    "Native private13-bone replay applies exact recorded "+(turn?"180":"boardslide")+" orientation");
                Capture(turn?"180-replay":"boardslide-replay",replay.Texture);
                for(int i=0;i<500;i++)replay.Tick(1f/60);game.Product.HighlightCloseButton.onClick.Invoke();Flush();
                U(events==0&&game.Run.Score==score&&game.Run.CityTrickBonusScore==bonus&&game.Product.Profile.ToJson()==profile,
                    "Native contextual replay500ticks/Close does not step rules, emit actions or pay again");
            }
            finally{game.Run.EventRaised-=count;}
        }
    }
}
#endif
