using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Editor
{
    public static class G03MatchRoleCameraChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static void Check(bool value,string name){if(!value)throw new Exception("Role pass camera: "+name);checks.Add(name);}
        private static void Prepare(ModernApplication app){app.Render();Canvas.ForceUpdateCanvases();app.Pitch.Prepare3D();}
        private static Vector2 ScreenPoint(ModernPitch pitch,Vector2 local)=>RectTransformUtility.WorldToScreenPoint(pitch.canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:pitch.canvas.worldCamera,pitch.rectTransform.TransformPoint(local));
        private static PointerEventData Pointer(ModernPitch pitch,Vector2 local)=>new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=ScreenPoint(pitch,local),pointerPressRaycast=new RaycastResult{module=pitch.canvas.GetComponent<GraphicRaycaster>()}};
        private static bool Fits(ModernStadium3D stadium,ModernFootballer3D actor)
        {
            var b=actor.PresentationBounds;
            for(int i=0;i<8;i++)
            {
                var p=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);p=stadium.SceneCamera.WorldToViewportPoint(p);
                if(p.z<=0||p.x<.01f||p.x>.99f||p.y<.01f||p.y>.99f)return false;
            }
            return true;
        }
        private static ModernFootballer3D Mate(ModernStadium3D stadium)
        {var actors=(ModernFootballer3D[])typeof(ModernStadium3D).GetField("actors",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(stadium);return actors[1];}
        private static void ClickCurrentContext(ModernApplication app,string label)
        {
            var button=G03ClubChecks.Find(app,label);Canvas.ForceUpdateCanvases();Camera.main.Render();var rect=(RectTransform)button.transform;
            var pointer=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(Camera.main,rect.TransformPoint(rect.rect.center))};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            if(hits.Count==0||hits[0].gameObject.GetComponentInParent<Button>()!=button)throw new Exception("Current-context role action is not reachable: "+label);
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }
        public static List<string> Run(ModernApplication app)
        {
            checks.Clear();app.enabled=false;
            var canvas=app.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();var camera=Camera.main;var oldTarget=camera.targetTexture;var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldPlane=canvas.planeDistance,oldScale=canvas.scaleFactor;bool oldScaler=scaler.enabled;
            var target=new RenderTexture(360,640,24,RenderTextureFormat.ARGB32);
            try
            {
            target.Create();camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;scaler.enabled=false;canvas.scaleFactor=Mathf.Sqrt(360f/430*640f/860);
            foreach(var role in new[]{ModernMatchRole.Runner,ModernMatchRole.WallPasser,ModernMatchRole.Finisher})
            {
                var m=new ModernMatch();m.Profile.chemistry=65;m.SelectMatchRole(role);m.StartFixture(new ScenarioFixture{Id="open-play",Seed=7,Weather=WeatherKind.Sunny});app.SetFixture(m);Prepare(app);
                m.Advance(1.6);m.FirstTouch(0);m.Advance(.16);Prepare(app);G03ClubChecks.Click(app,"PAS");Prepare(app);
                camera.Render();Prepare(app);camera.Render();Prepare(app);
                var pitch=app.Pitch;var stadium=pitch.Stadium;var mate=Mate(stadium);
                Check(stadium.SceneCamera.fieldOfView<=72.01f,"Role framing preserves the existing FOV limit / "+role);
                ClickCurrentContext(app,"ŞUT");
                Check(!m.PassSelected&&m.SelectedFinish==FootballFinish.Ground,"Same-frame pass-to-shot selection keeps normal shot semantics / "+role);
                var shotEye=stadium.SceneCamera.transform.position;var shotDirection=stadium.SceneCamera.transform.rotation;float shotFov=stadium.SceneCamera.fieldOfView;
                var shotOrigin=pitch.World(m.BallX,m.BallZ);var shotPointer=Pointer(pitch,shotOrigin);pitch.OnPointerDown(shotPointer);m.Advance(.04);pitch.Prepare3D();
                Check(pitch.Dragging&&Vector3.Distance(shotEye,stadium.SceneCamera.transform.position)<.0001f&&Quaternion.Angle(shotDirection,stadium.SceneCamera.transform.rotation)<.001f&&Mathf.Abs(shotFov-stadium.SceneCamera.fieldOfView)<.001f,"Immediate shot pointer-down preserves the settled projection without waiting a frame / "+role);
                pitch.Cancel();ClickCurrentContext(app,"PAS");
                Check(m.PassSelected&&Fits(stadium,stadium.Player)&&Fits(stadium,mate),"Actual pass button immediately frames complete player and receiver / "+role);
                Vector3 eye=stadium.SceneCamera.transform.position;Quaternion direction=stadium.SceneCamera.transform.rotation;float fov=stadium.SceneCamera.fieldOfView;
                var origin=pitch.World(m.BallX,m.BallZ);var pointer=Pointer(pitch,origin);Vector2 roundtrip;RectTransformUtility.ScreenPointToLocalPointInRectangle(pitch.rectTransform,pointer.position,pointer.pressEventCamera,out roundtrip);
                var beforeRect=pitch.rectTransform.rect;bool beforeDrag=pitch.Dragging;pitch.OnPointerDown(pointer);bool afterDown=pitch.Dragging;pitch.Prepare3D();
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/MatchRolesQA/pointer-"+role+".txt")),"phase="+m.Phase+" paused="+m.Paused+" preview="+pitch.Preview+" oldDrag="+beforeDrag+" afterDown="+afterDown+" afterPrepare="+pitch.Dragging+" origin="+origin+" eventLocal="+roundtrip+" screen="+pointer.position+" pressCamera="+(pointer.pressEventCamera?pointer.pressEventCamera.name:"null")+" rectBefore="+beforeRect+" rectAfter="+pitch.rectTransform.rect);
                Check(pitch.Dragging,"Projected ball accepts the real role pass gesture / "+role);
                pointer.position=ScreenPoint(pitch,origin+new Vector2(.05f,-.15f)*pitch.rectTransform.rect.width);pitch.OnDrag(pointer);m.Advance(.08);pitch.Prepare3D();
                Check(Vector3.Distance(eye,stadium.SceneCamera.transform.position)<.0001f&&Quaternion.Angle(direction,stadium.SceneCamera.transform.rotation)<.001f&&Mathf.Abs(fov-stadium.SceneCamera.fieldOfView)<.001f,"Real pointer hold freezes position, orientation and FOV after group fit / "+role);
                pitch.Cancel();Check(!pitch.Dragging&&m.Phase==ModernPhase.Aim,"Cancelling a role gesture keeps the decision uncommitted / "+role);
                origin=pitch.World(m.BallX,m.BallZ);pointer=Pointer(pitch,origin);pitch.OnPointerDown(pointer);
                double py=.23,px=(m.BallX-m.TeammateX)*py*(1-m.BallZ)/(1.35*Math.Max(.05,m.AimDepth-m.BallZ));
                pointer.position=ScreenPoint(pitch,origin+new Vector2((float)px,-(float)py)*pitch.rectTransform.rect.width);pitch.OnDrag(pointer);pitch.OnPointerUp(pointer);Prepare(app);
                Check(m.Phase==ModernPhase.Contact&&!pitch.Dragging,"Actual projected role pass release opens ball contact / "+role);
                eye=stadium.SceneCamera.transform.position;direction=stadium.SceneCamera.transform.rotation;fov=stadium.SceneCamera.fieldOfView;
                m.Advance(.05);pitch.Prepare3D();
                Check(Vector3.Distance(eye,stadium.SceneCamera.transform.position)<.0001f&&Quaternion.Angle(direction,stadium.SceneCamera.transform.rotation)<.001f&&Mathf.Abs(fov-stadium.SceneCamera.fieldOfView)<.001f,"Contact screen preserves the gesture projection lock / "+role);
                pointer=Pointer(pitch,pitch.ContactCenter+new Vector2(0,.1f)*pitch.ContactRadius);pitch.OnPointerDown(pointer);pitch.OnPointerUp(pointer);Prepare(app);
                Check(m.Phase==ModernPhase.Kick,"Actual contact input launches the selected pass / "+role);
                int flight=0,returns=0;
                for(int i=0;i<240&&m.Phase!=ModernPhase.Result;i++)
                {
                    m.Advance(1d/60);Prepare(app);
                    if(m.Phase!=ModernPhase.Flight&&m.Phase!=ModernPhase.ReturnPass)continue;
                    if(m.Phase==ModernPhase.Flight)flight++;else returns++;
                    Check(Fits(stadium,stadium.Player)&&Fits(stadium,mate),"Moving actual pass/return keeps both complete actors in frame / "+role+" / "+m.Phase+" / "+i);
                    string before=JsonUtility.ToJson(m.Capture());pitch.Prepare3D();Check(before==JsonUtility.ToJson(m.Capture()),"Group-fit rendering does not change physics or rewards / "+role+" / "+i);
                }
                Check(flight>0,"Role camera proof includes an actual travelling pass / "+role);
                Check(returns>0,"Role camera proof includes an actual return pass / "+role);
            }
            }
            finally{camera.targetTexture=oldTarget;canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldPlane;canvas.scaleFactor=oldScale;scaler.enabled=oldScaler;target.Release();UnityEngine.Object.DestroyImmediate(target);}
            var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/MatchRolesQA/camera-results.json"));
            File.WriteAllText(path,JsonUtility.ToJson(new Report{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray()},true));return new List<string>(checks);
        }
        [Serializable]private sealed class Report{public bool success;public string timestampUtc;public string[] checks;}
    }
}
