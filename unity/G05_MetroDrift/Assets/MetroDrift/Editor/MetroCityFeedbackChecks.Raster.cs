// OFF-ASSETS. Independent asynchronous actual-frame settings acceptance.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
    public static partial class MetroCityFeedbackChecks
    {
        public static void RunSettingsRaster()=>SettingsRaster.Start();
        [InitializeOnLoad] static class SettingsRaster
        {
            const string Key="MetroDrift.QA.P7.SettingsRaster";
            static MetroGame game;static Canvas canvas;static Camera camera,oldCanvasCamera;
            static CanvasScaler scaler;static RenderTexture target,oldTarget;static Texture2D image;
            static RenderMode oldMode;static float oldAspect,oldPlane,oldMatch;static bool initialized,oldQa;
            static Vector2 oldMin,oldMax,oldOffsetMin,oldOffsetMax;
            static int caseIndex,preparedFrame;static double began;
            static Rect safe;static string reference,name;
            static readonly List<string> checks=new List<string>(),errors=new List<string>(),images=new List<string>();
            static readonly Dictionary<string,HashSet<string>> reached=new Dictionary<string,HashSet<string>>();
            static readonly List<Action> cases=new List<Action>();
            [Serializable] sealed class Report{public string utc,unityVersion,scope;public bool success;public string[] checks,errors,images,notExecuted;}
            static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
            static SettingsRaster(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
            public static void Start(){checks.Clear();errors.Clear();images.Clear();cases.Clear();reached.Clear();caseIndex=0;initialized=false;SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();}
            static void Attach(){began=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;}
            static void Log(string value,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(value+"\n"+stack);}
            static void Tick()
            {
                if(EditorApplication.timeSinceStartup-began>240){Finish(new TimeoutException("P7 actual-render settings acceptance timeout"));return;}
                if(!EditorApplication.isPlaying)return;
                try
                {
                    if(!initialized){game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product)return;Initialize();Prepare();return;}
                    if(Time.frameCount<preparedFrame+3)return;
                    Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;
                    try{RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();}finally{RenderTexture.active=previous;}
                    Directory.CreateDirectory(Output);File.WriteAllBytes(Path.Combine(Output,name),image.EncodeToPNG());images.Add(name);
                    GeometryAndRaycast();var pixels=image.GetPixels32();
                    foreach(var label in game.Product.SettingsScreen.GetComponentsInChildren<Text>().Where(label=>label.enabled&&label.gameObject.activeInHierarchy&&Inside(Project(label.rectTransform),Clip(label.transform))))GlyphRaster(label,pixels);
                    checks.Add("Actual settings raster after"+(Time.frameCount-preparedFrame)+" rendered frames: "+name);
                    if(++caseIndex>=cases.Count)
                    {
                        foreach(var entry in reached)Require(entry.Value.Count==8,"Some settings controls never become fully visible/reachable: "+entry.Key+" reached="+string.Join(",",entry.Value));
                        checks.Add("All8 slider/button targets fully reachable across safe520/safe480/safe790; fixed heading/back remain visible");Finish(null);return;
                    }
                    Prepare();
                }
                catch(Exception exception){Finish(exception);}
            }
            static void Initialize()
            {
                oldQa=game.QaMode;game.QaMode=true;game.EndProductRun();
                game.Product.UseTestStore(Path.Combine(Path.GetTempPath(),"MetroDrift-P7-Raster-"+Guid.NewGuid().ToString("N")),"{\"wallet\":73,\"best\":11}");game.Product.OpenHome();
                canvas=game.safeArea.GetComponentInParent<Canvas>();scaler=canvas.GetComponent<CanvasScaler>();camera=game.presentation.followCamera;
                oldMode=canvas.renderMode;oldCanvasCamera=canvas.worldCamera;oldPlane=canvas.planeDistance;oldTarget=camera.targetTexture;oldAspect=camera.aspect;oldMatch=scaler.matchWidthOrHeight;
                oldMin=game.safeArea.anchorMin;oldMax=game.safeArea.anchorMax;oldOffsetMin=game.safeArea.offsetMin;oldOffsetMax=game.safeArea.offsetMax;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                foreach(var frame in new[]{(width:320,height:568,top:24,bottom:24),(width:320,height:568,top:44,bottom:44),(width:390,height:844,top:24,bottom:30)})
                foreach(float position in frame.height<600?new[]{1f,.5f,0f}:new[]{1f})
                {
                    var selected=frame;float scrollPosition=position;
                    cases.Add(()=>
                    {
                        Reference(selected.width,selected.height,selected.top,selected.bottom);game.Product.OpenSettings();game.SendMessage("UpdateUI");Canvas.ForceUpdateCanvases();
                        var scroll=game.Product.SettingsScreen.GetComponentInChildren<ScrollRect>(true);Require(scroll&&scroll.viewport&&scroll.content&&!scroll.horizontal,"Actual settings scroll/mask structure missing");
                        Require(scroll.vertical==(safe.height<600)&&game.Product.CitySettingsUsesScroll==scroll.vertical,"Compact settings lacked scoped scroll or tall settings unnecessarily scrolls");
                        scroll.verticalNormalizedPosition=scrollPosition;Canvas.ForceUpdateCanvases();
                        name="p7-settings-"+reference+"-scroll"+Mathf.RoundToInt(scrollPosition*100)+".png";
                    });
                }
                initialized=true;
            }
            static void Reference(int width,int height,int top,int bottom)
            {
                if(!target||target.width!=width||target.height!=height)
                {camera.targetTexture=null;if(target){target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);}target=new RenderTexture(width,height,24);target.Create();image=new Texture2D(width,height,TextureFormat.RGB24,false);camera.targetTexture=target;}
                camera.aspect=width/(float)height;scaler.matchWidthOrHeight=width/(float)height>.52f?1:0;
                game.safeArea.anchorMin=new Vector2(0,bottom/(float)height);game.safeArea.anchorMax=new Vector2(1,1-top/(float)height);game.safeArea.offsetMin=game.safeArea.offsetMax=Vector2.zero;
                safe=new Rect(0,bottom,width,height-top-bottom);reference=width+"x"+height+"-safe"+(height-top-bottom);if(!reached.ContainsKey(reference))reached[reference]=new HashSet<string>();Canvas.ForceUpdateCanvases();
            }
            static void Prepare()
            {
                cases[caseIndex]();
                const string glyphs="ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz0123456789 .,:;!?/·+−–—→←★×°■◇()%";
                foreach(var group in game.Product.SettingsScreen.GetComponentsInChildren<Text>(true).Where(label=>label.font&&label.font.dynamic).GroupBy(label=>new{label.font,label.fontSize,label.fontStyle}))
                    group.Key.font.RequestCharactersInTexture(glyphs,group.Key.fontSize,group.Key.fontStyle);
                foreach(var label in game.Product.SettingsScreen.GetComponentsInChildren<Text>(true)){label.cachedTextGenerator.Invalidate();label.SetAllDirty();}
                Canvas.ForceUpdateCanvases();preparedFrame=Time.frameCount;
            }
            static Rect Project(RectTransform rect)
            {var corners=new Vector3[4];rect.GetWorldCorners(corners);var points=corners.Select(camera.WorldToViewportPoint).ToArray();return Rect.MinMaxRect(points.Min(p=>p.x)*target.width,points.Min(p=>p.y)*target.height,points.Max(p=>p.x)*target.width,points.Max(p=>p.y)*target.height);}
            static Rect Intersect(Rect a,Rect b)
            {float x=Mathf.Max(a.xMin,b.xMin),y=Mathf.Max(a.yMin,b.yMin);return Rect.MinMaxRect(x,y,Mathf.Max(x,Mathf.Min(a.xMax,b.xMax)),Mathf.Max(y,Mathf.Min(a.yMax,b.yMax)));}
            static Rect Clip(Transform transform)
            {Rect result=safe;foreach(var mask in transform.GetComponentsInParent<RectMask2D>(true))if(mask.enabled&&mask.gameObject.activeInHierarchy)result=Intersect(result,Project(mask.rectTransform));return result;}
            static bool Inside(Rect a,Rect b)=>a.xMin>=b.xMin-.5f&&a.xMax<=b.xMax+.5f&&a.yMin>=b.yMin-.5f&&a.yMax<=b.yMax+.5f;
            static Selectable[] Controls()
            {var p=game.Product;return new Selectable[]{p.MusicSlider,p.SfxSlider,p.Fps30Button,p.Fps60Button,p.ReducedMotionButton,p.ReducedEffectsButton,p.HapticsButton,p.SettingsBackButton};}
            static void GeometryAndRaycast()
            {
                var projected=Project(game.safeArea);Require(Mathf.Abs(projected.height-safe.height)<.6f&&Mathf.Abs(projected.yMin-safe.yMin)<.6f,"Explicit reference safe area was overwritten or misprojected");
                var visible=new List<KeyValuePair<Selectable,Rect>>();
                foreach(var control in Controls())
                {
                    Require(control&&control.gameObject.activeInHierarchy,"Required settings control missing");var full=Project((RectTransform)control.transform);
                    Require(full.width>=47.99f&&full.height>=47.99f,"Settings hit target below48x48 REFERENCE raster: "+control.name+" "+full);
                    if(!Inside(full,Clip(control.transform)))continue;
                    reached[reference].Add(control.name);visible.Add(new KeyValuePair<Selectable,Rect>(control,full));
                    var eventData=new PointerEventData(EventSystem.current){position=full.center};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(eventData,hits);
                    Require(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Selectable>()==control,"Actual GraphicRaycaster hit another/empty target at settings center: "+control.name);
                    if(control is Slider slider)Require(slider.GetComponent<Image>()&&slider.GetComponent<Image>().raycastTarget,"Slider root lacks full-row raycast image");
                }
                for(int i=0;i<visible.Count;i++)for(int j=i+1;j<visible.Count;j++){var overlap=Intersect(visible[i].Value,visible[j].Value);Require(overlap.width*overlap.height<1,"Settings hit targets overlap");}
                Require(reached[reference].Contains(game.Product.SettingsBackButton.name)&&Inside(Project((RectTransform)game.Product.SettingsBackButton.transform),safe),"Fixed back button is clipped or scrolled away");
                var title=game.Product.SettingsScreen.transform.Find("Settings title") as RectTransform;Require(title&&Inside(Project(title),safe),"Fixed settings heading clipped");
                checks.Add("Real48reference raster targets, safe/mask/scroll reach, nonoverlap and center raycast: "+name);
            }
            static void GlyphRaster(Text label,Color32[] raster)
            {
                Require(!string.IsNullOrWhiteSpace(label.text)&&label.font,"Visible settings label is blank/missing font");
                foreach(char glyph in label.text.Where(c=>!char.IsWhiteSpace(c)))Require(label.font.HasCharacter(glyph),"Missing Turkish/settings glyph "+glyph+" in "+label.text);
                Rect rect=Project(label.rectTransform);int x0=Mathf.Clamp(Mathf.CeilToInt(rect.xMin)+2,0,target.width-1),x1=Mathf.Clamp(Mathf.FloorToInt(rect.xMax)-2,0,target.width-1);
                int y0=Mathf.Clamp(Mathf.CeilToInt(rect.yMin)+2,0,target.height-1),y1=Mathf.Clamp(Mathf.FloorToInt(rect.yMax)-2,0,target.height-1);
                Color expected=label.color;float maximum=Mathf.Max(expected.r,Mathf.Max(expected.g,expected.b));var hue=new Vector3(expected.r,expected.g,expected.b)/Mathf.Max(.001f,maximum);
                int ink=0,minX=x1,maxX=x0,minY=y1,maxY=y0;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                {var color=raster[y*target.width+x];int high=Math.Max(color.r,Math.Max(color.g,color.b));if(high<150||Vector3.SqrMagnitude(new Vector3(color.r,color.g,color.b)/Mathf.Max(1,high)-hue)>.05f)continue;
                    ink++;minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
                float scale=rect.width/Mathf.Max(1,label.rectTransform.rect.width),fontPixels=label.fontSize*scale;
                int minimum=Mathf.Max(20,Mathf.CeilToInt(label.text.Count(c=>!char.IsWhiteSpace(c))*fontPixels*fontPixels*.012f));
                float span=Mathf.Min(label.rectTransform.rect.width,label.preferredWidth)*scale;
                Require(ink>=minimum&&maxX-minX>=span*.7f&&maxY-minY>=fontPixels*.35f,"Actual three-frame settings glyph raster missing/truncated: "+label.text+" ink="+ink+" span="+(maxX-minX)+" expected="+span);
                checks.Add("Actual settings glyph ink/span after3frames: "+label.text);
            }
            static void Finish(Exception exception)
            {
                SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;if(exception!=null)errors.Add(exception.ToString());
                if(initialized)
                {
                    if(Application.isBatchMode&&AudioListener.volume!=0)errors.Add("P7 settings raster leaked batch audio");
                    camera.targetTexture=oldTarget;camera.aspect=oldAspect;canvas.renderMode=oldMode;canvas.worldCamera=oldCanvasCamera;canvas.planeDistance=oldPlane;scaler.matchWidthOrHeight=oldMatch;
                    game.safeArea.anchorMin=oldMin;game.safeArea.anchorMax=oldMax;game.safeArea.offsetMin=oldOffsetMin;game.safeArea.offsetMax=oldOffsetMax;
                    game.QaMode=oldQa;game.Product.RestoreDefaultStore();game.StartRun();if(target){target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);}
                }
                Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"p7-settings-raster-results.json"),JsonUtility.ToJson(new Report{utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,
                    scope="Actual Play rendered frames/RT/safe-area reference raster, not physical Android dp/ergonomics",success=errors.Count==0,checks=checks.ToArray(),errors=errors.ToArray(),images=images.ToArray(),
                    notExecuted=new[]{"Physical Android haptics/input", "Device DPI/dp validation", "Phone FPS/thermal/battery"}},true));
                if(Application.isBatchMode)EditorApplication.Exit(errors.Count==0?0:1);
            }
        }
    }
}
