using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;

namespace G03.Editor
{
    public static class G03DepthChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        private static void Check(bool ok,string text){if(!ok)throw new Exception("Depth: "+text);checks.Add(text);}
        private static void Prepare(ModernApplication app){app.Render();Canvas.ForceUpdateCanvases();app.Pitch.Prepare3D();}
        private static void Capture(ModernApplication app,string name)=>G03ClubChecks.Capture(app,"depth-"+name,430,860,false,Check);
        public static void Run(ModernApplication app)
        {
            checks.Clear();checks.AddRange(G03FootballDepthChecks.Run());checks.AddRange(G03CareerDepthChecks.Run());
            int caseIndex=0;
            foreach(var scenario in ModernScenarioCatalog.DepthScenarios)
            foreach(var weather in new[]{WeatherKind.Sunny,WeatherKind.Rain})
            {
                var m=new ModernMatch(new ModernProfile{chemistry=65});ModernPlayerDevelopment.ChooseIdentity(m.Profile,caseIndex%2,0);
                m.StartFixture(new ScenarioFixture{Id=scenario.Id,Seed=2,Weather=weather});app.SetFixture(m);Prepare(app);
                for(int warm=0;warm<48;warm++){m.Advance(1d/30);Prepare(app);}
                string tag=scenario.Id+"-"+weather;Capture(app,tag+"-ready");
                if(m.FirstTimeAvailable)
                {
                    Check(m.Fire(.03,.23)&&m.Strike(.05,-.15),"Direct aerial shot uses existing aim/contact actions "+scenario.Id);
                    AdvanceShot(app,35,tag);
                    Capture(app,tag+"-contact");
                    Check(BallPixels(app.Pitch.Stadium,tag+"-contact")>=8,"Real rendered ball remains visible at aerial contact "+tag);
                    Vector3 contact=m.SelectedFinish==FootballFinish.Header?app.Pitch.Stadium.Player.Head.position:app.Pitch.Stadium.Player.KickContactPoint;
                    Check(Vector3.Distance(contact,app.Pitch.Stadium.Ball.position)<.65f,"Actual aerial rig reaches service height "+scenario.Id);
                }
                else
                {
                    m.FirstTouch((caseIndex%2==0?-1:1)*.23);m.Advance(.16);Prepare(app);
                    Check(m.Fire(.05,.23)&&m.Strike(0,-.3),"New opportunity reaches real flight "+scenario.Id);
                    AdvanceShot(app,65,tag);
                    File.AppendAllText(Path.Combine(Root,"Tools/DepthQA/rebound-geometry.txt"),scenario.Id+" phase="+m.Phase+" time="+m.Time+" ball="+m.BallX+","+m.BallZ+","+m.BallHeight+" player="+m.PlayerX+","+m.PlayerZ+"\n");
                    Capture(app,tag+"-flight");
                    Check(BallPixels(app.Pitch.Stadium,tag+"-flight")>=8,"Real rendered ball remains visible in flight/rebound "+tag);
                    if(m.KeeperRushing)Check(Mathf.Abs(app.Pitch.Stadium.Keeper.Root.position.z-app.Pitch.Stadium.ModelToWorld(m.KeeperX,m.KeeperZ).z)<.01,"Keeper presentation follows physical forward position");
                }
                caseIndex++;
            }
            Feet(app);Replay(app);checks.AddRange(G03CareerDepthChecks.RunUI(app));MomentsMenu(app);
            File.WriteAllText(Path.Combine(Root,"Tools/DepthQA/results.json"),JsonUtility.ToJson(new Report{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray(),scope="Unity simulated rules, actual uGUI and offscreen real 3D rig/replay. No physical Android or human acceptance."},true));
        }
        private static ModernMatch Fixture(string id)
        {var m=new ModernMatch(new ModernProfile{chemistry=65});m.StartFixture(new ScenarioFixture{Id=id,Seed=2,Weather=WeatherKind.Sunny});return m;}
        private static void AdvanceShot(ModernApplication app,int steps,string tag)
        {
            var camera=app.Pitch.Stadium.SceneCamera;Vector3 previous=camera.transform.localPosition;Quaternion facing=camera.transform.localRotation;float pan=0,turn=0;
            for(int i=0;i<steps&&app.Match.Phase!=ModernPhase.Result;i++)
            {
                app.Match.Advance(ModernMatch.Step);Prepare(app);
                if(i>0){pan=Mathf.Max(pan,Vector3.Distance(previous,camera.transform.localPosition));turn=Mathf.Max(turn,Quaternion.Angle(facing,camera.transform.localRotation));}
                previous=camera.transform.localPosition;facing=camera.transform.localRotation;
            }
            Check(pan<.25f,"Depth camera moves without teleporting "+tag+": "+pan);
            Check(turn<4,"Depth camera turns continuously "+tag+": "+turn);
        }
        internal static int BallPixels(ModernStadium3D stadium,string name,string outputDirectory=null)
        {
            // Actual depth-tested geometry query: black occluders, white real ball.
            // Does not draw an x-ray ball or alter any match state/material permanently.
            var renderers=stadium.GetComponentsInChildren<Renderer>(true);var originals=new Material[renderers.Length][];
            var black=new Material(Shader.Find("Unlit/Color")){color=Color.black};var white=new Material(Shader.Find("Unlit/Color")){color=Color.white};
            var camera=stadium.SceneCamera;var oldTarget=camera.targetTexture;var oldBackground=camera.backgroundColor;var active=RenderTexture.active;
            var grade=camera.GetComponent<ModernStadiumGrade>();bool gradeOn=grade&&grade.enabled;
            var target=new RenderTexture(256,Mathf.RoundToInt(256/camera.aspect),24,RenderTextureFormat.ARGB32);Texture2D image=null;
            try
            {
                for(int i=0;i<renderers.Length;i++){originals[i]=renderers[i].sharedMaterials;var masks=new Material[originals[i].Length];for(int j=0;j<masks.Length;j++)masks[j]=black;renderers[i].sharedMaterials=masks;}
                stadium.Ball.GetComponent<Renderer>().sharedMaterial=white;
                if(grade)grade.enabled=false;target.Create();camera.targetTexture=target;camera.backgroundColor=Color.black;camera.Render();
                RenderTexture.active=target;image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                int pixels=0;foreach(var color in image.GetPixels32())if(color.r>220&&color.g>220&&color.b>220)pixels++;
                File.WriteAllBytes(Path.Combine(outputDirectory??Path.Combine(Root,"Tools/DepthQA"),"visibility-"+name+".png"),image.EncodeToPNG());return pixels;
            }
            finally
            {
                for(int i=0;i<renderers.Length;i++)if(originals[i]!=null)renderers[i].sharedMaterials=originals[i];
                camera.targetTexture=oldTarget;camera.backgroundColor=oldBackground;if(grade)grade.enabled=gradeOn;RenderTexture.active=active;
                if(image)UnityEngine.Object.DestroyImmediate(image);target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(black);UnityEngine.Object.DestroyImmediate(white);
            }
        }
        private static void Feet(ModernApplication app)
        {
            foreach(int side in new[]{-1,1})
            {
                var m=new ModernMatch();ModernPlayerDevelopment.ChooseIdentity(m.Profile,side<0?1:0,0);
                m.StartFixture(new ScenarioFixture{Id="keeper-rush",Seed=7});m.Advance(1.6);m.FirstTouch(side*.23);m.Advance(.16);
                app.SetFixture(m);Prepare(app);m.Fire(0,.23);m.Strike(.2,.2);
                for(int i=0;i<35;i++){m.Advance(ModernMatch.Step);Prepare(app);}
                var p=app.Pitch.Stadium.Player;
                Check(m.StrikingLeftFoot==(side<0),"Real presentation fixture uses requested physical foot "+side);
                Check(Vector3.Distance(p.KickContactPoint,app.Pitch.Stadium.Ball.position)<.24f,"Actual left/right toe reaches the physical ball "+side);
                Capture(app,"physical-foot-"+side);
            }
        }
        private static void MomentsMenu(ModernApplication app)
        {
            foreach(var scenario in ModernScenarioCatalog.DepthScenarios)
            {
                var m=new ModernMatch();app.SetFixture(m);app.SwitchTab("Antrenman");
                G03ClubChecks.Click(app,"YENİ SAHA ANLARI");
                if(scenario==ModernScenarioCatalog.DepthScenarios[0])Capture(app,"moments-menu");
                string before=JsonUtility.ToJson(m.Capture());G03ClubChecks.Click(app,scenario.Name);G03ClubChecks.EnterPreparedMatch(app);
                Check(app.Match.IsFixture&&app.Match.ScenarioId==scenario.Id,"Actual Saha Anları button starts "+scenario.Id);
                app.ReturnToCareer();Check(ReferenceEquals(app.Match,m)&&before==JsonUtility.ToJson(m.Capture()),"New practice returns without changing career "+scenario.Id);
            }
        }
        private static void Replay(ModernApplication app)
        {
            double chosen=0,spin=0;bool found=false;
            foreach(double aim in new[]{-.25,-.18,-.12,.12,.18,.25})
            {
                foreach(double curve in new[]{-.6,0,.6})
                {
                    var probe=Fixture("open-play");probe.Advance(1.6);probe.FirstTouch(0);probe.Advance(.16);probe.Fire(aim,.23);probe.Strike(curve,-.1);probe.Advance(8);
                    if(probe.Result.StartsWith("GOOOL",StringComparison.Ordinal)){chosen=aim;spin=curve;found=true;break;}
                }
                if(found)break;
            }
            Check(found,"Legal shot fixture finds a physical goal without forcing score");
            var m=Fixture("open-play");m.Profile.clubId=1;app.SetFixture(m);Prepare(app);m.Advance(1.6);m.FirstTouch(0);m.Advance(.16);Prepare(app);m.Fire(chosen,.23);m.Strike(spin,-.1);
            for(int i=0;i<500&&m.Phase!=ModernPhase.Result;i++){m.Advance(1d/60);Prepare(app);}
            Check(m.Result.StartsWith("GOOOL",StringComparison.Ordinal),"Recorded replay comes from an actual scored goal");
            var stadium=app.Pitch.Stadium;var clip=stadium.LastGoalReplay;
            Check(clip!=null&&clip.Valid()&&clip.frames.Length<=80,"Goal recorder produces a valid bounded presentation clip");
            string snapshot=JsonUtility.ToJson(m.Capture());double clock=m.MotionTime;int coins=m.Profile.coins;
            Prepare(app);G03ClubChecks.Click(app,"GOLÜ İZLE");
            Check(stadium.IsReplayPlaying,"Actual goal replay button enters independent playback");
            Check(G03ClubChecks.HasButton(app,"TEKRARI BİTİR"),"Replay exposes an actual exit control");
            for(int i=0;i<30;i++){stadium.TickReplay(1f/60);app.Pitch.Prepare3D();}
            Check(JsonUtility.ToJson(m.Capture())==snapshot&&m.MotionTime==clock&&m.Profile.coins==coins,"Replay never advances match, score, career or reward");
            Capture(app,"goal-replay");stadium.StopReplay();Prepare(app);
            Check(!stadium.IsReplayPlaying&&JsonUtility.ToJson(m.Capture())==snapshot,"Replay exit returns to the same resolved opportunity");
            string folder=Path.Combine(Root,"Library/G03QA/depth-media-"+Guid.NewGuid().ToString("N"));ModernGoalMedia.Save(folder,clip);
            var loaded=ModernGoalMedia.LoadLatest(folder,m.MatchId);Check(loaded!=null&&loaded.frames.Length==clip.frames.Length,"Real skeletal goal replay survives JSON disk reload");
            Check(loaded.identityVersion==1&&loaded.clubId==1,"Recorded goal preserves its actual club identity through disk reload");
            m.Profile.clubId=0;Check(stadium.StartReplay(loaded),"An archived goal can play after a club change");stadium.RenderFrame((float)m.MotionTime,false);
            Check(stadium.Player.ClubId==1,"Replay crest remains the recorded club after a transfer");stadium.StopReplay();
            var legacy=JsonUtility.FromJson<ModernReplayClip>(JsonUtility.ToJson(loaded));legacy.identityVersion=0;legacy.clubId=0;
            Check(legacy.Valid()&&stadium.StartReplay(legacy),"Legacy replay without known club metadata remains playable");stadium.StopReplay();
            Check(ModernGoalMedia.LoadLatest(folder,"../escape")==null,"Replay media rejects untrusted path identifiers");
            var broken=new ModernReplayClip{matchId=m.MatchId,frames=new ModernReplayFrame[]{null,null}};
            Check(!broken.Valid()&&broken.Duration==0,"Null-ended corrupt replay is rejected without an exception");
            Check(!ModernGoalMedia.Save(folder,broken),"Invalid replay is never reported as a successful disk save");
            clip.frames[0].ball.x=float.NaN;Check(!clip.Valid(),"Corrupted skeletal clip is rejected before presentation");
        }
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,scope;public string[] checks;}
    }
}
