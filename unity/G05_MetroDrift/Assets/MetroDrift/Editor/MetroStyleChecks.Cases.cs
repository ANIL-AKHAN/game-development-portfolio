using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static partial class MetroStyleChecks
    {
        static string WithoutStyle(MetroProfileV2 profile)=>profile.ToJson().Replace("\"SelectedMoveStyle\": \""+profile.SelectedMoveStyle+"\"","\"SelectedMoveStyle\": \"<cosmetic>\"");
        static void MigrationRules()
        {
            const string old="{\"Version\":2,\"Wallet\":731,\"LegacyBest\":9,\"EndlessBest\":88,\"EndlessDistance\":12,\"IssuedSequence\":7,\"SettledSequence\":7,\"Levels\":[]}";
            var profile=MetroProfileV2.FromJson(old,null);
            Check(profile.SelectedMoveStyle=="auto"&&profile.Wallet==731&&profile.IssuedSequence==7&&profile.SettledSequence==7,
                "Legacy1.4 profile missing the style field loads Automatic without changing wallet or settled ticket");
            foreach(var id in new[]{"future-style","",null})
            {
                string current=id==null?old.Replace("\"Levels\":[]","\"SelectedMoveStyle\":null,\"Levels\":[]"):
                    old.Replace("\"Levels\":[]","\"SelectedMoveStyle\":\""+id+"\",\"Levels\":[]");
                profile=MetroProfileV2.FromJson(current,null);
                Check(profile.SelectedMoveStyle=="auto"&&profile.Wallet==731&&profile.LegacyBest==9,
                    "Unknown/empty/null persisted style normalizes safely to Automatic: "+(id??"null"));
            }
            profile=MetroProfileV2.FromJson(old,null);string before=WithoutStyle(profile);
            Check(!profile.SelectMoveStyle("../../outside")&&WithoutStyle(profile)==before,
                "Invalid public style selection is rejected without mutation");
            for(int i=0;i<4;i++)
            {
                string id=MetroMoveStyleCatalog.Id(i);profile.SelectMoveStyle(id);
                var loaded=MetroProfileV2.FromJson(profile.ToJson(),null);
                Check(loaded.SelectedMoveStyle==id&&WithoutStyle(loaded)==before,"Every stable style ID roundtrips without economic/progression change: "+id);
            }
        }
        static void UiPersistence()
        {
            var product=game.Product;var preview=product.MoveStylePreview;
            string economy=WithoutStyle(product.Profile);
            var liveRider=game.presentation.rider.localToWorldMatrix;var liveBoard=game.presentation.board.localToWorldMatrix;
            var realSkin=preview.Rider.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x=>x.bones.Length==13);
            Check(realSkin&&preview.Texture&&preview.Texture.IsCreated(),"Style preview uses an actual13-bone skinned clone and created render texture");
            for(int index=1;index<=4;index++)
            {
                int choice=index%4;string id=MetroMoveStyleCatalog.Id(choice);
                Require(product.MoveStyleButtons[choice].IsInteractable(),"Expected actual style choice is not interactable: "+id);
                product.MoveStyleButtons[choice].onClick.Invoke();
                var loaded=new MetroProfileStore(storeDirectory).Load();
                Check(product.Profile.SelectedMoveStyle==id&&loaded.SelectedMoveStyle==id&&WithoutStyle(product.Profile)==economy,
                    "Actual style button commits its stable ID to recoverable store and preserves economy: "+id);
                preview.Tick(.73f);var first=preview.Board.localRotation;preview.Tick(.61f);
                Check(preview.MaxFootError<.01f&&Quaternion.Angle(first,preview.Board.localRotation)>.01f,
                    "Actual private style preview has moving deck and planted foot IK: "+id);
                Check(game.presentation.rider.localToWorldMatrix==liveRider&&game.presentation.board.localToWorldMatrix==liveBoard,
                    "Private preview never writes the live rider/deck transforms: "+id);
                int variant=choice==0?preview.DisplayedVariant:choice-1;
                Check(preview.DisplayedVariant==variant,"Private preview selects requested artistic variant: "+id);
                CapturePreview("e1-preview-"+id+".png");
            }
            product.MoveStyleBackButton.onClick.Invoke();product.GarageMoveStyleButton.onClick.Invoke();
            Check(product.Profile.SelectedMoveStyle=="auto"&&preview.Visible,"Back/reopen preserves saved Automatic and rebuilds no economic transaction");
        }
        static void IoRollback()
        {
            var product=game.Product;string before=product.Profile.ToJson(),files=Files(storeDirectory),live=game.presentation.SelectedMoveStyleId;
            string blocked=Path.Combine(storeDirectory,"profile-v2.json.tmp");
            Require(Path.GetDirectoryName(Path.GetFullPath(blocked))==Path.GetFullPath(storeDirectory),"IO fixture escaped owned test store");
            Directory.CreateDirectory(blocked);
            try
            {
                bool result=product.ChooseMoveStyle("tail-press");
                Check(!result&&product.Profile.ToJson()==before&&game.presentation.SelectedMoveStyleId==live&&Files(storeDirectory)==files,
                    "Real blocked .tmp IO rolls back selected style, live preference and all saved profile bytes/mtime");
            }
            finally{Directory.Delete(blocked,false);}
        }
        static void FreshWall(int lane,int hz,string id)
        {
            game.EndProductRun();game.Product.OpenHome();game.Product.HomeGarageButton.onClick.Invoke();game.Product.GarageMoveStyleButton.onClick.Invoke();
            if(game.Product.Profile.SelectedMoveStyle!=id)Require(game.Product.ChooseMoveStyle(id),"Between-run style commit rejected");
            var wall=new RouteItem{kind=ItemKind.WallRide,lane=lane,z=32,height=.8f,length=24,instanceId=1491002,templateIndex=-1};
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"E1 real style contact",MetroMode.Career,0,0,180,0,new[]{wall},Array.Empty<float>()));
            game.presentation.Sync(game.Run);game.Move(lane);
            int guard=hz*10;while(game.Run.Distance<30.2f&&guard-->0)Step(hz);
            Require(guard>0,"Actual wall approach timed out");game.Jump();Step(hz);
            while(!game.Run.WallRiding&&guard-->0)Step(hz);
            Require(guard>0&&game.Run.WallRiding,"Actual descending jump missed the wall");
        }
        static void Step(int hz)
        {
            game.Advance(1f/hz);game.presentation.Sync(game.Run);
            Require(game.Run.Phase==RunPhase.Running,"Controlled wall run ended/paused: "+game.Run.Reason);
            Require(game.presentation.MaxFootError()<.01f,"Actual foot/deck IK exceeded0.01m");
        }
        static string Canonical(MetroRun run)=>string.Join("|",run.Time,run.Distance,run.X,run.Y,run.VelocityY,run.Score,run.Chips,
            run.Jumps,run.Landings,run.WallRideEntries,run.CleanWallRideLandings,run.WallRideBonusScore,run.CityTrickBonusScore,run.Target,run.Grounded,run.Phase);
        static void ActualStyles()
        {
            foreach(int hz in new[]{30,60,120})foreach(int lane in new[]{-1,1})
            {
                string baseline=null;
                for(int choice=0;choice<4;choice++)
                {
                    string id=MetroMoveStyleCatalog.Id(choice);FreshWall(lane,hz,id);var view=game.presentation;
                    int expected=choice==0?(int)((game.Run.WallRideId%3+game.Run.WallRideEntries%3)%3):choice-1;
                    Require(view.WallStyleVariant==expected,"Real run did not use selected style snapshot: "+id);
                    string selected=game.Product.Profile.SelectedMoveStyle;
                    Check(!game.Product.ChooseMoveStyle(selected=="auto"?"nose-press":"auto")&&game.Product.Profile.SelectedMoveStyle==selected,
                        "Active real run rejects style API selection at "+hz+"Hz lane"+lane+" "+id);
                    string priorField=view.SelectedMoveStyleId;view.SelectedMoveStyleId=choice==1?"nose-press":"tail-press";
                    view.Sync(game.Run);Require(view.WallStyleVariant==expected,"Public preference changed an already captured run style");view.SelectedMoveStyleId=priorField;
                    int guard=hz*10,samples=0;bool captured=false;
                    while(game.Run.WallRiding&&guard-->0)
                    {
                        Step(hz);if(!game.Run.WallRiding)break;samples++;
                        Require(view.WallStyleVariant==expected&&view.WallStyleSupportError<.001f,"Style contact/variant escaped its real support anchor");
                        if(!captured&&game.Run.CurrentWallRideDistance>=5)
                        {
                            captured=true;
                            if(hz==60&&lane==1)CaptureGameplay("e1-actual-"+id+".png");
                            game.Pause();float time=game.Run.Time;var pose=view.board.localRotation;
                            for(int frame=0;frame<12;frame++){game.Advance(1f/hz);view.Sync(game.Run);}
                            Require(game.Run.Time==time&&Quaternion.Angle(pose,view.board.localRotation)<.02f,"Pause changed captured artistic pose/time");
                            game.Action();while(game.Run.Phase==RunPhase.Countdown&&guard-->0){game.Advance(1f/hz);view.Sync(game.Run);}
                            Require(game.Run.Phase==RunPhase.Running,"Actual resume countdown failed");
                        }
                    }
                    while(!game.Run.Grounded&&guard-->0)Step(hz);
                    Require(guard>0&&samples>=20&&captured,"Real contact did not reach full trace/clean floor");
                    string state=Canonical(game.Run);if(baseline==null)baseline=state;
                    Check(state==baseline&&game.Run.CleanWallRideLandings==1&&game.Run.WallRideBonusScore==30,
                        "All real style choices have identical canonical motion/score and one clean30-point wall landing at "+hz+"Hz lane"+lane+" "+id);
                }
            }
            game.EndProductRun();game.Product.OpenHome();
        }
        static void BlockedModes()
        {
            string before=game.Product.Profile.SelectedMoveStyle;
            string other=before=="tail-press"?"nose-press":"tail-press";
            Require(game.Product.StartTraining(0),"Actual training entry rejected from paid between-run state");
            Check(!game.Product.CanChooseMoveStyle&&!game.Product.ChooseMoveStyle(other),"Live training without a paid ticket still rejects cosmetic mutation");
            game.Pause();
            Check(!game.Product.CanChooseMoveStyle&&!game.Product.ChooseMoveStyle(other)&&game.Product.Profile.SelectedMoveStyle==before,
                "Paused training remains an active attempt and cannot change the selected style");
            game.EndProductRun();game.StartRun();
            Check(game.Run.Mode==MetroMode.Legacy&&!game.Product.CanChooseMoveStyle&&!game.Product.ChooseMoveStyle(other),
                "Actual Legacy play in hidden product state cannot use the menu-backdrop selection exception");
            game.Pause();
            Check(!game.Product.CanChooseMoveStyle&&!game.Product.ChooseMoveStyle(other),"Paused actual Legacy play also rejects style API selection");
            game.Product.OpenHome();
        }
    }
}
