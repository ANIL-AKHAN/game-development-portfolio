using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace LexiconNoir.Editor
{
    [InitializeOnLoad] public static class LexiconChecks
    {
        const string Key="LexiconNoir.QA"; static int stage; static double began,next; static readonly List<string> checks=new List<string>(),errors=new List<string>();
        static RoomApplication app;static RenderTexture capture;static bool captureMode;static int captureFrames;
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        [Serializable]sealed class Report{public string editor;public bool success;public string[] checks,errors;}
        static LexiconChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
        static void Expect(bool condition,string message){if(!condition)throw new Exception("FAIL: "+message);checks.Add(message);}
        public static void Run(){try{ProjectSetup.Prepare();var s=new EvidenceState();Expect(!s.Collect("unknown"),"unknown evidence rejected");Expect(s.Collect("clueNote")&&!s.Collect("clueNote"),"duplicate collection rejected");Expect(EvidenceState.Restore(s.Serialize()).Has("clueNote"),"JSON round trip");Expect(EvidenceState.Restore("{broken").Found.Count==0,"malformed save recovers");Expect(EvidenceState.Restore("{\"version\":2,\"collected\":[\"clueNote\"]}").Found.Count==0,"unsupported save version ignored");Expect(AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/LexiconNoir/Prefabs/Props"}).Length==19,"19 editable prop prefabs");File.WriteAllLines(Path.Combine(Root,"Tools/edit-checks.txt"),checks);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}catch(Exception e){errors.Add(e.ToString());Finish(false);}}
        static void Attach(){began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){if(errors.Count<30)errors.Add(message+"\n"+stack);}}
        static void Click(string label){var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.gameObject.activeInHierarchy&&b.GetComponentInChildren<Text>()?.text==label);button.onClick.Invoke();}
        static void Tick(){if(EditorApplication.timeSinceStartup-began>100){errors.Add("Play Mode timeout, stage="+stage);Finish(false);return;}if(!EditorApplication.isPlaying||EditorApplication.isCompiling||Time.frameCount<4)return;if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.12;
            try{if(captureMode){if(++captureFrames>=7){WriteCapture();captureMode=false;stage++;}return;}app=UnityEngine.Object.FindAnyObjectByType<RoomApplication>();if(!app)return;
                switch(stage){case 0:
                    Expect(app.props.Length==19&&app.State.Found.Count==0,"native room starts with 19 props and empty inventory");app.Find("clueNote").OnPointerClick(new PointerEventData(EventSystem.current));Expect(app.DialogOpen&&app.State.Found.Count==0,"pointer inspection does not collect");Click("Odaya dön");Expect(!app.DialogOpen,"inspection cancellation leaves room playable");StartCapture(1280,720,"unity-room-initial.png");break;
                case 1:
                    app.Inspect("clueNote");Click("Notu al");Expect(app.State.Found.Count==1&&!app.Find("clueNote").gameObject.activeSelf,"collect note hides physical evidence");Expect(!app.CollectCurrent(),"second collect callback is idempotent");Expect(EvidenceState.Restore(File.ReadAllText(app.SavePath)).Has("clueNote"),"actual Unity disk save restores note");app.CloseDialog();app.Inspect("clueCloth");Click("Kumaşı al");app.CloseDialog();app.Inspect("clueFootprint");Click("İzi kaydet");Expect(app.State.Found.Count==3&&app.Find("clueFootprint").gameObject.activeSelf,"three clues collected; footprint stays in scene");app.OpenInventory();Click("Masadaki not");Expect(app.CurrentEvidence=="clueNote","inventory reopens collected clue");Click("Envantere dön");Expect(app.heading.text.Contains("3/3"),"detail returns to inventory");app.CloseDialog();foreach(var p in app.props)if(p.kind!=MotionKind.Evidence)p.Activate();stage++;next+=1.1;break;
                case 2:
                    Expect(!app.Find("ivy").Moving&&!app.Find("landscapeFrame").Moving&&!app.Find("portraitFrame").Moving,"ivy and both frames settle after animation");Expect(app.Find("lamp").effect.gameObject.activeSelf,"lamp lights from shade layer");Expect(app.Find("curtains").phase>.99f,"curtains close through native mesh");Expect(app.Find("cabinet").active&&app.Find("drawer").active,"cabinet and drawer toggle independently");Expect(app.Find("globe").globeAngle>0&&app.Find("globe").speed>0,"globe surface rotates and decelerates");var before=app.gesture.world.anchoredPosition;app.Find("ivy").Activate();Expect(app.gesture.world.anchoredPosition==before,"ivy activation does not move room/bookcase");app.Find("curtains").Activate();app.Find("cabinet").Activate();app.Find("drawer").Activate();stage++;next+=1;break;
                case 3:
                    app.OpenInventory();StartCapture(1280,720,"unity-inventory.png");break;
                case 4:
                    StartCapture(390,844,"unity-mobile-inventory.png");break;
                case 5:
                    app.ResetInvestigation();app.CloseDialog();Expect(app.State.Found.Count==0&&app.Find("clueNote").gameObject.activeSelf&&app.Find("clueCloth").gameObject.activeSelf,"reset restores scene and clears inventory");app.Find("lamp").Activate();StartCapture(1280,720,"unity-room.png");break;
                case 6:
                    Expect(errors.Count==0,"no Unity runtime errors");Finish(true);break;
                }
            }catch(Exception e){errors.Add(e.ToString());Finish(false);}}
        static string captureName;
        static void StartCapture(int w,int h,string name){captureName=name;capture=new RenderTexture(w,h,24);capture.Create();var canvas=app.GetComponent<Canvas>();canvas.GetComponent<CanvasScaler>().enabled=false;app.enabled=false;app.gesture.enabled=false;canvas.scaleFactor=h/720f;Camera.main.targetTexture=capture;Canvas.ForceUpdateCanvases();app.RefreshLayout();app.safeArea.anchorMin=Vector2.zero;app.safeArea.anchorMax=Vector2.one;Canvas.ForceUpdateCanvases();app.gesture.ResetView();captureMode=true;captureFrames=0;}
        static void WriteCapture(){Canvas.ForceUpdateCanvases();app.RefreshLayout();Canvas.ForceUpdateCanvases();app.gesture.ResetView();Canvas.ForceUpdateCanvases();Camera.main.Render();foreach(var b in new[]{app.lampButton,app.chairButton,app.menuButton,app.inventoryButton}){var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(app.safeArea,b.transform);Expect(bounds.min.x>=app.safeArea.rect.xMin-.1f && bounds.max.x<=app.safeArea.rect.xMax+.1f,"footer fits "+b.name+" in "+captureName);}var note=app.Find("clueNote");var ni=note.GetComponentInChildren<Image>(true);File.AppendAllText(Path.Combine(Root,"Tools/capture-diagnostics.txt"),captureName+" note active="+note.gameObject.activeInHierarchy+" cull="+ni.canvasRenderer.cull+" alpha="+ni.color.a+" local="+ni.rectTransform.anchoredPosition+" world="+note.transform.position+" sprite="+ni.sprite.name+" viewport="+((RectTransform)app.gesture.transform).rect+"\n");var old=RenderTexture.active;RenderTexture.active=capture;var image=new Texture2D(capture.width,capture.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,capture.width,capture.height),0,0);image.Apply();if(note.gameObject.activeInHierarchy){var screen=Camera.main.WorldToScreenPoint(ni.rectTransform.TransformPoint(ni.rectTransform.rect.center));var paper=image.GetPixel(Mathf.Clamp((int)screen.x,0,image.width-1),Mathf.Clamp((int)screen.y,0,image.height-1));Expect(paper.r>.65f && paper.g>.60f,"visible paper pixels in "+captureName);}Directory.CreateDirectory(Path.Combine(Root,"Tools/QA"));File.WriteAllBytes(Path.Combine(Root,"Tools/QA",captureName),image.EncodeToPNG());RenderTexture.active=old;Camera.main.targetTexture=null;capture.Release();UnityEngine.Object.DestroyImmediate(capture);UnityEngine.Object.DestroyImmediate(image);app.GetComponent<CanvasScaler>().enabled=true;app.enabled=true;app.gesture.enabled=true;checks.Add("Native Unity rendered "+captureName);}
        static void Finish(bool success){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;if(File.Exists(Path.Combine(Root,"Tools/edit-checks.txt")))checks.InsertRange(0,File.ReadAllLines(Path.Combine(Root,"Tools/edit-checks.txt")));File.WriteAllText(Path.Combine(Root,"Tools/unity-results.json"),JsonUtility.ToJson(new Report{editor=Application.unityVersion,success=success,checks=checks.ToArray(),errors=errors.ToArray()},true));Debug.Log("LEXICON_QA_"+(success?"PASS":"FAIL"));EditorApplication.Exit(success?0:1);}
    }
}
