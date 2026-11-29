using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using LexiconNoir.V01;

namespace LexiconNoir.Editor
{
    [InitializeOnLoad]public static class BStyleChecks
    {
        const string Key="LexiconNoir.BStyleQA";
        static RoomApplication app;static DossierShell shell;static RoomProp lamp,chair;
        static Vector3 chairPosition,chairScale,bodyPosition;static Quaternion chairRotation;
        static int stage,frames;static double began,next;static RenderTexture target;static string picture;
        static readonly List<string> checks=new List<string>(),errors=new List<string>();
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        [Serializable]sealed class Report{public bool success;public string editor;public string[] checks,errors;}
        static BStyleChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
        public static void Run(){ProjectSetup.Prepare();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Attach(){began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
        static void Log(string m,string s,LogType t){if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)errors.Add(m+"\n"+s);}
        static void Expect(bool ok,string message){if(!ok)throw new Exception(message);checks.Add(message);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup-began>120){errors.Add("B style QA timeout at stage "+stage);Finish(false);return;}
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||Time.frameCount<8)return;
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.035;
            try
            {
                app=UnityEngine.Object.FindAnyObjectByType<RoomApplication>();shell=UnityEngine.Object.FindAnyObjectByType<DossierShell>();
                if(!app||!shell||shell.Session==null)return;
                if(target){if(++frames>=8){WriteCapture();stage++;}return;}
                switch(stage)
                {
                    case 0:
                        shell.PlayOrContinue(); // The approved title menu is now the launch entry point.
                        lamp=app.Find("lamp");chair=app.Find("chair");
                        var body=lamp.transform.Find("Painted surface").GetComponent<Image>();
                        bodyPosition=body.rectTransform.anchoredPosition3D;chairPosition=chair.moving.anchoredPosition3D;chairScale=chair.moving.localScale;chairRotation=chair.moving.localRotation;
                        Expect(body.sprite.name=="LampBody"&&chair.moving.GetComponent<Image>().sprite.name=="Chair","B lamp and chair sprites connected");
                        Expect(AssetDatabase.GetAssetPath(app.gesture.world.Find("Room Background").GetComponent<Image>().sprite).Contains("BStyle"),"B desk background connected");
                        Expect(Mathf.Abs(body.rectTransform.rect.width/body.rectTransform.rect.height-body.sprite.rect.width/body.sprite.rect.height)<.001f,"lamp artwork has no aspect distortion");
                        var ci=chair.moving.GetComponent<Image>();Expect(Mathf.Abs(ci.rectTransform.rect.width/ci.rectTransform.rect.height-ci.sprite.rect.width/ci.sprite.rect.height)<.001f,"chair artwork has no aspect distortion");
                        Expect(body.sprite.texture.GetPixel(0,0).a<.01f&&ci.sprite.texture.GetPixel(0,0).a<.01f,"sprite margins transparent");
                        Expect(lamp.moving!=body.rectTransform&&lamp.moving.name=="Pull chain","lamp body separate from animated pull chain");
                        Expect(!lamp.effect.gameObject.activeSelf&&!lamp.active,"lamp initially off");
                        var clock=app.Find("clock");
                        Expect(clock.hourHand&&clock.minuteHand&&clock.hourHand.gameObject.activeInHierarchy&&clock.minuteHand.gameObject.activeInHierarchy,"clock has separate visible hour and minute hands");
                        Expect(app.props.Length==19&&shell.Found.Count==0&&shell.Session.AttemptsLeft==2,"19 props, no invented evidence, two attempts");
                        Capture(1280,720,"bstyle-room-desktop.png");break;
                    case 1:
                        var before=lamp.taps;lamp.OnPointerClick(new PointerEventData(EventSystem.current){dragging=true});Expect(lamp.taps==before,"drag does not toggle lamp");
                        lamp.OnPointerClick(new PointerEventData(EventSystem.current));Expect(lamp.active&&lamp.effect.gameObject.activeSelf,"native lamp click switches shade light on");
                        stage++;next+=.08;break;
                    case 2:
                        Expect(lamp.transform.Find("Painted surface").GetComponent<RectTransform>().anchoredPosition3D==bodyPosition,"lamp body remains stationary during chain motion");
                        Capture(1280,720,"bstyle-lamp-on-desktop.png");break;
                    case 3:
                        lamp.Activate();Expect(!lamp.active&&!lamp.effect.gameObject.activeSelf,"second tap switches lamp off");
                        chair.Activate();stage++;next+=.07;break;
                    case 4:
                        Expect(Quaternion.Angle(chair.moving.localRotation,chairRotation)>.01f,"chair visibly rotates during its short animation");
                        Expect(chair.moving.localScale==chairScale,"chair motion does not stretch the sprite");
                        chair.enabled=false;Capture(1280,720,"bstyle-chair-moving-desktop.png");break;
                    case 5:
                        Expect(Quaternion.Angle(chair.moving.localRotation,chairRotation)<.001f&&Vector3.Distance(chair.moving.anchoredPosition3D,chairPosition)<.001f,"chair returns to original pose after animation");
                        for(int i=0;i<12;i++){chair.Activate();lamp.Activate();}
                        stage++;next+=.85;break;
                    case 6:
                        Expect(!chair.Moving&&Quaternion.Angle(chair.moving.localRotation,chairRotation)<.001f,"rapid repeated chair taps settle without drift");
                        Expect(!lamp.active&&!lamp.effect.gameObject.activeSelf,"even repeated lamp taps leave correct off state");
                        Expect(shell.Session.AttemptsLeft==2&&shell.Found.Count==0&&!shell.ModalOpen,"furniture touches do not consume attempts or collect evidence");
                        var now=DateTime.Now;var hands=app.Find("clock");
                        Expect(Mathf.Abs(Mathf.DeltaAngle(hands.hourHand.rectTransform.localEulerAngles.z,-((now.Hour%12)*30+now.Minute*.5f)))<1&&Mathf.Abs(Mathf.DeltaAngle(hands.minuteHand.rectTransform.localEulerAngles.z,-(now.Minute*6+now.Second*.1f)))<1,"clock hands still track system time after furniture interaction");
                        Capture(390,844,"bstyle-room-mobile.png");break;
                    case 7:
                        Expect(errors.Count==0,"no Unity error or exception");Finish(true);break;
                }
            }catch(Exception e){errors.Add(e.ToString());Finish(false);}
        }
        static void Capture(int w,int h,string name)
        {
            picture=name;target=new RenderTexture(w,h,24);target.Create();frames=0;
            app.enabled=false;app.gesture.enabled=false;shell.enabled=false;
            app.GetComponent<CanvasScaler>().enabled=false;app.GetComponent<Canvas>().scaleFactor=h/720f;
            Camera.main.targetTexture=target;
        }
        static void WriteCapture()
        {
            Canvas.ForceUpdateCanvases();app.RefreshLayout();Canvas.ForceUpdateCanvases();shell.LayoutNow();app.gesture.ResetView();Canvas.ForceUpdateCanvases();
            shell.toast.gameObject.SetActive(false);Camera.main.Render();
            var previous=RenderTexture.active;RenderTexture.active=target;
            var tex=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0);tex.Apply();
            Directory.CreateDirectory(Path.Combine(Root,"Tools/BStyleQA"));File.WriteAllBytes(Path.Combine(Root,"Tools/BStyleQA",picture),tex.EncodeToPNG());
            RenderTexture.active=previous;Camera.main.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);target=null;UnityEngine.Object.DestroyImmediate(tex);
            app.GetComponent<CanvasScaler>().enabled=true;app.enabled=true;app.gesture.enabled=true;shell.enabled=true;
            if(picture=="bstyle-chair-moving-desktop.png"){chair.enabled=true;next=EditorApplication.timeSinceStartup+.4;}
            checks.Add("Native Unity render: "+picture);
        }
        static void Finish(bool success)
        {
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            File.WriteAllText(Path.Combine(Root,"Tools/bstyle-results.json"),JsonUtility.ToJson(new Report{success=success,editor=Application.unityVersion,checks=checks.ToArray(),errors=errors.ToArray()},true));
            EditorApplication.Exit(success?0:1);
        }
    }
}
