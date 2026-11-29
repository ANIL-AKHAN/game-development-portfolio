using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEngine;
using UnityEngine.UI;

namespace G03.Editor
{
    public static class G03ReplayControlChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static void Check(bool good,string name){if(!good)throw new Exception("Replay controls: "+name);checks.Add(name);}
        private static void Prepare(ModernApplication app){app.Render();Canvas.ForceUpdateCanvases();if(app.Pitch)app.Pitch.Prepare3D();}
        private static ModernMatch Fixture()
        {var m=new ModernMatch(new ModernProfile{chemistry=65,clubId=1});m.StartFixture(new ScenarioFixture{Id="open-play",Seed=2,Weather=WeatherKind.Sunny});return m;}
        private static void Invoke(ModernApplication app,string method,params object[] args)
        {typeof(ModernApplication).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,args);}
        public static List<string> Run(ModernApplication app)
        {
            checks.Clear();
            var previousStore=app.Store;var previousMatch=app.Match;bool enabled=app.enabled;app.enabled=false;
            var storeField=typeof(ModernApplication).GetField("<Store>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic);
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Library/G03QA/replay-controls-"+Guid.NewGuid().ToString("N")));
            var store=new ModernStore(folder);storeField.SetValue(app,store);
            try
            {
                double aim=0,curve=0;bool found=false;
                foreach(double target in new[]{-.25,-.18,-.12,.12,.18,.25})
                {
                    foreach(double spin in new[]{-.6,0,.6})
                    {
                        var probe=Fixture();probe.Advance(1.6);probe.FirstTouch(0);probe.Advance(.16);probe.Fire(target,.23);probe.Strike(spin,-.1);probe.Advance(8);
                        if(probe.Result.StartsWith("GOOOL",StringComparison.Ordinal)){aim=target;curve=spin;found=true;break;}
                    }
                    if(found)break;
                }
                Check(found,"A legal physical goal is found without injecting score or poses");
                var match=Fixture();app.SetFixture(match);Prepare(app);match.Advance(1.6);match.FirstTouch(0);match.Advance(.16);Prepare(app);match.Fire(aim,.23);match.Strike(curve,-.1);
                for(int i=0;i<500&&match.Phase!=ModernPhase.Result;i++){match.Advance(1d/60);Prepare(app);}
                var stadium=app.Pitch.Stadium;var clip=stadium.LastGoalReplay;
                Check(clip!=null&&clip.Valid(),"Real scored motion creates the bounded source clip");
                string before=JsonUtility.ToJson(match.Capture());double clock=match.MotionTime;int coins=match.Profile.coins;
                Prepare(app);var fieldFrame=(RectTransform)app.Pitch.rectTransform.parent;Vector2 originalFieldMin=fieldFrame.anchorMin;
                G03ClubChecks.Click(app,"GOLÜ İZLE");
                Check(stadium.IsReplayPlaying&&G03ClubChecks.HasButton(app,"TEKRARI BİTİR"),"Field replay starts through an actual control and has an exit");
                G03ClubChecks.Capture(app,"replay-controls-360x640",360,640,false,Check);
                Check(fieldFrame.anchorMin.y>.32f,"Replay field reserves space above the larger touch control panel");
                G03ClubChecks.Click(app,"DURAKLAT");float stopped=stadium.ReplayTime;stadium.TickReplay(.1f);
                Check(stadium.ReplayPaused&&stadium.ReplayTime==stopped,"Pause freezes replay while retaining ownership of match time");
                G03ClubChecks.Click(app,"DEVAM ET");Check(!stadium.ReplayPaused,"Actual resume control restarts playback");
                foreach(float speed in new[]{.25f,.5f,1f})
                {
                    Check(stadium.SeekReplay(0)&&stadium.SetReplaySpeed(speed),"Valid seek and speed accepted "+speed);
                    stadium.SetReplayPaused(false);for(int i=0;i<8;i++)stadium.TickReplay(.01f);
                    Check(Mathf.Abs(stadium.ReplayTime-Mathf.Min(stadium.ReplayDuration,.08f*speed))<.0001f,"Elapsed replay time scales accurately "+speed);
                }
                Check(!stadium.SetReplaySpeed(float.NaN)&&!stadium.SetReplaySpeed(10)&&!stadium.SeekReplay(float.NaN)&&!stadium.SetReplayCamera(-1),"Invalid speed, seek and camera requests cannot corrupt playback");
                var timeline=app.GetComponentInChildren<Slider>();Check(timeline!=null,"A real uGUI time slider is available");
                timeline.value=.45f;
                Check(stadium.ReplayPaused&&Mathf.Abs(stadium.ReplayProgress-.45f)<.0001f,"Slider input seeks to the requested normalized time and holds the frame");
                foreach(float progress in new[]{.25f,.75f})
                {
                    timeline.value=progress;Canvas.ForceUpdateCanvases();var track=(RectTransform)timeline.transform;
                    Check(timeline.fillRect.rect.height<=track.rect.height*.15f,"Seek fill stays a thin visual rail inside the full touch track / "+progress);
                    Check(Mathf.Abs(timeline.fillRect.rect.width/track.rect.width-progress)<.01f,"Seek fill width follows actual playback progress / "+progress);
                }
                timeline.value=.45f;
                Vector3 ball=stadium.Ball.localPosition,player=stadium.Player.Root.localPosition,camera=stadium.SceneCamera.transform.localPosition;
                G03ClubChecks.Click(app,"KAMERA · SAHA");
                Check(stadium.ReplayCameraMode==1&&Vector3.Distance(camera,stadium.SceneCamera.transform.localPosition)>1,"Second actual 3D camera uses a distinct viewpoint");
                Vector3 replayForward=stadium.SceneCamera.transform.localRotation*Vector3.forward;
                Check(replayForward.z>.8f&&replayForward.y<-.2f&&Mathf.Abs(replayForward.x)<.3f,"Broadcast view looks down into the constructed home end instead of the open touchline");
                Check(stadium.Ball.localPosition==ball&&stadium.Player.Root.localPosition==player,"Changing camera never resimulates or moves recorded football motion");
                foreach(float progress in new[]{0f,.5f,1f})
                {
                    stadium.SeekReplay(progress);app.Pitch.Prepare3D();
                    Vector3 point=stadium.SceneCamera.WorldToViewportPoint(stadium.Ball.position);
                    Check(point.z>0&&point.x>0&&point.x<1&&point.y>0&&point.y<1,"Broadcast camera keeps the real ball in frame at "+progress);
                    foreach(double side in new[]{-1d,1d})foreach(double height in new[]{0d,ModernMatch.GoalHeight})
                    {
                        Vector3 post=stadium.SceneCamera.WorldToViewportPoint(stadium.ModelToWorld(side*ModernMatch.GoalHalfWidth,1,height));
                        Check(post.z>0&&post.x>0&&post.x<1&&post.y>0&&post.y<1,"Broadcast camera retains physical goal mouth side "+side+" height "+height+" at "+progress);
                    }
                }
                Check(stadium.ReplayEnded&&stadium.ReplayPaused&&stadium.IsReplayPlaying,"Seeking the end retains the final inspectable frame instead of closing replay");
                stadium.TickReplay(.1f);Check(stadium.ReplayProgress==1,"End frame remains unchanged while paused");
                stadium.SetReplayPaused(false);Check(stadium.ReplayTime==0&&!stadium.ReplayPaused,"Resume at the end restarts from the beginning");
                stadium.SetReplaySpeed(1);for(int i=0;i<60;i++)stadium.TickReplay(.1f);
                Check(stadium.ReplayEnded&&stadium.ReplayPaused&&stadium.IsReplayPlaying,"Natural playback end also holds the last frame");
                Check(JsonUtility.ToJson(match.Capture())==before&&match.MotionTime==clock&&match.Profile.coins==coins,"All replay operations preserve match, score, career clock and rewards");
                G03ClubChecks.Click(app,"TEKRARI BİTİR");
                Check(!stadium.IsReplayPlaying&&G03ClubChecks.HasButton(app,"GOLÜ İZLE"),"Replay exit restores normal resolved-opportunity controls");
                Check(fieldFrame.anchorMin==originalFieldMin,"Replay exit restores the normal field's exact lower anchor");
                Check(ModernGoalMedia.Save(folder,clip),"Archived controls use a clip saved only in an isolated QA directory");
                var home=new ModernMatch();app.SetFixture(home,"Telefon");app.ViewGoalReplay(clip.matchId);Canvas.ForceUpdateCanvases();
                var galleryField=typeof(ModernApplication).GetField("galleryReplayPitch",BindingFlags.Instance|BindingFlags.NonPublic);
                var gallery=(ModernPitch)galleryField.GetValue(app);Check(gallery&&gallery.Stadium.IsReplayPlaying,"Gallery loads the actual stored goal into independent replay");
                gallery.Prepare3D();G03ClubChecks.Capture(app,"gallery-replay-controls-360x640",360,640,false,Check);G03ClubChecks.Click(app,"DURAKLAT");
                string homeBefore=JsonUtility.ToJson(home.Capture());float galleryTime=gallery.Stadium.ReplayTime;
                Invoke(app,"TickGoalReplay",.1f);Check(gallery.Stadium.ReplayTime==galleryTime&&JsonUtility.ToJson(home.Capture())==homeBefore,"Paused gallery replay keeps the real home career unchanged");
                G03ClubChecks.Click(app,"0,25×");Check(gallery.Stadium.ReplaySpeed==.25f,"Gallery speed control changes playback rate");
                Invoke(app,"PauseGoalReplay");Check(gallery.Stadium.ReplayPaused,"Lifecycle suspension preserves the inspectable paused replay");
                G03ClubChecks.Click(app,"GALERİYE DÖN");Check(!gallery.Stadium.IsReplayPlaying&&home.Phase==ModernPhase.Home,"Gallery exit returns without starting a fixture or awarding anything");
                var legacy=JsonUtility.FromJson<ModernReplayClip>(JsonUtility.ToJson(clip));legacy.identityVersion=0;legacy.clubId=0;
                app.SetFixture(match);Prepare(app);Check(app.Pitch.Stadium.StartReplay(legacy),"Legacy skeletal replay remains playable with the new control model");app.Pitch.Stadium.StopReplay();
            }
            finally
            {storeField.SetValue(app,previousStore);app.SetFixture(previousMatch);app.enabled=enabled;}
            return new List<string>(checks);
        }
    }
}
