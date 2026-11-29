using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;
using UnityEngine.EventSystems;

namespace G03.Editor
{
    public static class G03PolishChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static readonly List<Sample> samples=new List<Sample>();
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        private static void Check(bool ok,string text){if(!ok)throw new Exception("Polish: "+text);checks.Add(text);}
        private static ModernMatch Fixture(int side=0)
        {
            var m=new ModernMatch(new ModernProfile{chemistry=65});m.StartFixture(new ScenarioFixture{Id="open-play",Seed=2,Weather=WeatherKind.Rain});
            m.Advance(1.6);m.FirstTouch(side*.2);m.Advance(.16);return m;
        }
        private static void Prepare(ModernApplication app){app.Render();Canvas.ForceUpdateCanvases();app.Pitch.Prepare3D();}
        private static void Capture(ModernApplication app,string name)
        {G03ClubChecks.Capture(app,"polish-"+name,430,860,false,Check);}
        public static void Run(ModernApplication app)
        {
            checks.Clear();samples.Clear();
            foreach(int side in new[]{-1,1})Contact(app,side);
            Locomotion(app);RateEquivalence(app);InputFreeze(app);KeeperDirection(app);
            File.WriteAllText(Path.Combine(Root,"Tools/PolishQA/results.json"),JsonUtility.ToJson(new Report{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray(),samples=samples.ToArray(),scope="Unity Play Mode, actual rig and camera geometry; simulated clocks and offscreen frames. Not physical-device performance or human motion assessment."},true));
        }
        private static void Contact(ModernApplication app,int side)
        {
            var m=Fixture(side);app.SetFixture(m);Prepare(app);Capture(app,"aim-"+side);var s=app.Pitch.Stadium;
            Check(m.Fire(side*.05,.23)&&m.Strike(-side*.3,-.25),"Legal shot enters windup "+side);
            int contacts=0;float largestPan=0,largestTurn=0;Vector3 previous=s.SceneCamera.transform.position;Quaternion facing=s.SceneCamera.transform.rotation;
            for(int i=0;i<72;i++)
            {
                m.Advance(ModernMatch.Step);Prepare(app);string before=JsonUtility.ToJson(m.Capture());
                Vector3 eye=s.SceneCamera.transform.position,toe=s.Player.KickContactPoint;Quaternion direction=s.SceneCamera.transform.rotation;float fov=s.SceneCamera.fieldOfView;
                s.RenderFrame(app.Pitch.VisualTime,false);
                Check(JsonUtility.ToJson(m.Capture())==before,"Presentation preserves simulation at shot step "+side+"/"+i);
                Check(Vector3.Distance(eye,s.SceneCamera.transform.position)<.0001f&&Quaternion.Angle(direction,s.SceneCamera.transform.rotation)<.001f&&Mathf.Abs(fov-s.SceneCamera.fieldOfView)<.001f&&Vector3.Distance(toe,s.Player.KickContactPoint)<.0001f,"Repeated render is idempotent "+side+"/"+i);
                largestPan=Mathf.Max(largestPan,Vector3.Distance(previous,eye));largestTurn=Mathf.Max(largestTurn,Quaternion.Angle(facing,direction));previous=eye;facing=direction;
                if((m.Phase==ModernPhase.Kick&&m.Time>=.28)||(m.Phase==ModernPhase.Flight&&m.Time<.001))
                {
                    float gap=Vector3.Distance(s.Player.KickContactPoint,s.Ball.position);
                    if(gap>ModernStadium3D.BallRadius+.08f)
                    {
                        var hip=Find(s.Player,"RightUpLeg");var shin=Find(s.Player,"RightLeg");var foot=Find(s.Player,"RightFoot");
                        File.WriteAllText(Path.Combine(Root,"Tools/PolishQA/contact-fail.txt"),"root="+s.Player.Root.position+" body="+s.Player.Body.position+" hip="+hip.position+" shin="+shin.position+" foot="+foot.position+" toe="+s.Player.KickContactPoint+" ball="+s.Ball.position+" lengths="+Vector3.Distance(hip.position,shin.position)+","+Vector3.Distance(shin.position,foot.position));
                        Capture(app,"contact-debug-"+side);
                    }
                    Check(gap>=.035f&&gap<=ModernStadium3D.BallRadius+.08f,"Actual toe reaches physical ball surface at release "+side+" time="+m.Time+" gap="+gap);
                    Transform realToe=Find(s.Player,"RightToeBase");Check(Vector3.Distance(realToe.position,s.Player.KickContactPoint)<.06f,"Contact marker stays attached to the actual toe bone");
                    float supportHeight=Find(s.Player,"LeftFoot").position.y-s.Player.Root.position.y;
                    var diagnostic=new System.Text.StringBuilder();
                    diagnostic.AppendLine("root="+s.Player.Root.position+" forward="+s.Player.Root.forward+" body="+s.Player.Body.localPosition+" ball="+s.Ball.position);
                    foreach(string bone in new[]{"LeftUpLeg","LeftLeg","LeftFoot","LeftToeBase","RightUpLeg","RightLeg","RightFoot","RightToeBase"})diagnostic.AppendLine(bone+"="+Find(s.Player,bone).position);
                    foreach(string field in new[]{"standingSupportFootLocal","supportFootWorld"})diagnostic.AppendLine(field+"="+typeof(ModernFootballer3D).GetField(field,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(s.Player));
                    File.WriteAllText(Path.Combine(Root,"Tools/PolishQA/stance-"+side+".txt"),diagnostic.ToString());
                    Check(supportHeight>=.15f&&supportHeight<.26f,"Support ankle stays at the rig's standing height: "+supportHeight);
                    Vector3 plant=(Vector3)typeof(ModernFootballer3D).GetField("supportFootWorld",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(s.Player);
                    Check(Vector3.Distance(Find(s.Player,"LeftFoot").position,plant)<.03f,"Support ankle reaches fixed launch stance without crossing behind the player");
                    samples.Add(new Sample{side=side,phase=m.Phase.ToString(),time=m.Time,toeGap=gap,camera=s.SceneCamera.transform.position,fov=fov});
                    Capture(app,"contact-"+side+"-"+contacts++);
                }
                if(m.Phase==ModernPhase.Flight&&m.Time>.14&&m.Time<.16)Capture(app,"follow-"+side);
            }
            Check(contacts>=2,"Both final preparation and release have contact proof "+side);
            Check(largestPan<.25f&&largestTurn<4,"Continuous shot camera does not teleport: "+largestPan+"m / "+largestTurn+"deg");
        }
        private static Transform Find(ModernFootballer3D actor,string name)
        {foreach(var t in actor.GetComponentsInChildren<Transform>())if(t.name==name)return t;throw new Exception("Missing real bone "+name);}
        private static Quaternion[] Joints(ModernFootballer3D p)=>new[]{p.LeftThigh.localRotation,p.RightThigh.localRotation,p.LeftShin.localRotation,p.RightShin.localRotation};
        private static float Difference(Quaternion[] a,Quaternion[] b){float d=0;for(int i=0;i<a.Length;i++)d=Mathf.Max(d,Quaternion.Angle(a[i],b[i]));return d;}
        private static void Locomotion(ModernApplication app)
        {
            app.SetFixture(Fixture());Prepare(app);var p=app.Pitch.Stadium.Player;p.ResetMotionPresentation();
            p.Pose(0,new Vector2(0,.55f*.44f),0,0,0,1,0);var previous=Joints(p);float maximum=0;
            for(int i=1;i<=240;i++)
            {
                float t=i/120f,speed=.44f+.08f*(1-Mathf.Abs(i/120f-1));
                p.Pose(t,new Vector2(0,.55f*speed),0,0,0,1,0);var current=Joints(p);maximum=Mathf.Max(maximum,Difference(previous,current));previous=current;
                p.Pose(t,new Vector2(0,.55f*speed),0,0,0,1,0);Check(Difference(current,Joints(p))<.02f,"Same-time locomotion does not advance gait "+i);
            }
            Check(maximum<15,"Walk/run threshold has bounded joint transition: "+maximum);
            for(int i=1;i<=120;i++)p.Pose(2+i/120f,Vector2.zero,0,0,0,1,0);
            var stopped=Joints(p);p.ResetMotionPresentation();p.Pose(3,Vector2.zero,0,0,0,1,0);
            Check(Difference(stopped,Joints(p))<.5f,"Stopped footballer settles to idle instead of running in place");
        }
        private static PointerEventData Pointer(ModernPitch p,Vector2 point)
        {return new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(null,p.rectTransform.TransformPoint(point))};}
        private static void RateEquivalence(ModernApplication app)
        {
            Quaternion[] reference=null;Vector3 eye=Vector3.zero;float fov=0;
            foreach(int rate in new[]{120,60,30})
            {
                app.SetFixture(Fixture());Prepare(app);var p=app.Pitch.Stadium.Player;p.ResetMotionPresentation();p.Pose(0,Vector2.zero,0,0,0,1,0);
                for(int i=1;i<=rate;i++){float t=i/(float)rate;p.Pose(t,new Vector2(0,.55f*Mathf.Clamp01(t/.4f)),0,0,0,1,0);}
                var joints=Joints(p);if(reference==null)reference=joints;else Check(Difference(reference,joints)<8,"Gait phase remains comparable at "+rate+" versus120 simulation steps/s");
                var m=Fixture();app.SetFixture(m);Prepare(app);m.Fire(.05,.23);m.Strike(-.3,-.25);
                for(int i=0;i<rate/2;i++){m.Advance(1d/rate);Prepare(app);}
                var cam=app.Pitch.Stadium.SceneCamera;
                if(rate==120){eye=cam.transform.localPosition;fov=cam.fieldOfView;}
                else Check(Vector3.Distance(eye,cam.transform.localPosition)<.06f&&Mathf.Abs(fov-cam.fieldOfView)<2,"Camera endpoint remains comparable at "+rate+" versus120 simulation steps/s");
            }
        }
        private static void InputFreeze(ModernApplication app)
        {
            var m=Fixture();app.SetFixture(m);Prepare(app);Capture(app,"input-before");Prepare(app);var p=app.Pitch;var s=p.Stadium;
            var point=p.World(m.BallX,m.BallZ);var e=Pointer(p,point);p.OnPointerDown(e);p.Prepare3D();Check(p.Dragging,"Projected ball captures real aiming gesture");
            Vector3 eye=s.SceneCamera.transform.position;Quaternion rotation=s.SceneCamera.transform.rotation;float fov=s.SceneCamera.fieldOfView;var screen=s.WorldToViewport(m.BallX,m.BallZ);
            for(int i=0;i<8;i++){m.Advance(ModernMatch.Step);p.Prepare3D();}
            Check(Vector3.Distance(eye,s.SceneCamera.transform.position)<.0001&&Quaternion.Angle(rotation,s.SceneCamera.transform.rotation)<.001&&Mathf.Abs(fov-s.SceneCamera.fieldOfView)<.001&&Vector2.Distance(screen,s.WorldToViewport(m.BallX,m.BallZ))<.0001,"Active gesture freezes camera and aim projection");
            var size=p.rectTransform.sizeDelta;p.rectTransform.sizeDelta=size+new Vector2(12,0);p.Prepare3D();Check(!p.Dragging,"Viewport resize cancels captured gesture");
            p.OnPointerUp(e);Check(m.Phase==ModernPhase.Aim,"Cancelled resized gesture cannot fire a shot");p.rectTransform.sizeDelta=size;
            Capture(app,"input-after");
        }
        private static void KeeperDirection(ModernApplication app)
        {
            foreach(int side in new[]{-1,1})
            {
                var m=Fixture();app.SetFixture(m);Prepare(app);var s=app.Pitch.Stadium;m.Fire(side*.105,.23);m.Strike(-side*.75,-.35);
                float last=0,maximum=0;int count=0;bool leaned=false;string snapshot="";
                while(m.Phase!=ModernPhase.Result&&count++<600)
                {
                    m.Advance(ModernMatch.Step);Prepare(app);float angle=Mathf.DeltaAngle(0,s.Keeper.Body.localEulerAngles.z);
                    maximum=Mathf.Max(maximum,Mathf.Abs(Mathf.DeltaAngle(last,angle)));last=angle;leaned|=Mathf.Abs(angle)>12;
                    if(count==85)Capture(app,"keeper-"+side);
                }
                Check(leaned&&maximum<18,"Curved shot dive commits without opposite-side single-frame flip "+side+" max="+maximum);
                snapshot=JsonUtility.ToJson(m.Capture());app.Pitch.VisualTime=10;Prepare(app);app.Pitch.VisualTime=11.4f;Prepare(app);
                Check(JsonUtility.ToJson(m.Capture())==snapshot,"Keeper recovery preserves settled physics "+side);
                Check(Mathf.Abs(Mathf.DeltaAngle(0,s.Keeper.Body.localEulerAngles.z))<1,"Keeper recovers upright after dive "+side);Capture(app,"recovered-"+side);
            }
        }
        [Serializable]private sealed class Sample{public int side;public string phase;public double time;public float toeGap,fov;public Vector3 camera;}
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,scope;public string[] checks;public Sample[] samples;}
    }
}
