// P3 actual rendered-frame acceptance, separate from accelerated rule simulation.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroCityChecks
    {
        public static void RunTrainingRaster()=>TrainingRasterRunner.Start();

        // Separate asynchronous runner: every page gets three REAL rendered frames.
        // QaMode freezes simulation only; UI/Canvas/font rebuild frames keep running.
        [InitializeOnLoad] static class TrainingRasterRunner
        {
            const string Key="MetroDrift.QA.TrainingRaster";
            static MetroGame game;
            static Canvas canvas;
            static Camera camera,oldCanvasCamera;
            static RenderTexture target,oldTarget;
            static Texture2D pixels;
            static RenderMode oldMode;
            static float oldPlane,oldAspect;
            static bool initialized,oldQa;
            static int nextCase,preparedFrame;
            static double began;
            static readonly List<string> checks=new List<string>(),errors=new List<string>(),images=new List<string>();
            static Text[] required;
            static string imageName;
            [Serializable] sealed class RasterReport
            {
                public string utc,unityVersion,mode;
                public bool success;
                public string[] checks,errors,images;
            }
            static TrainingRasterRunner()
            {if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
            public static void Start()
            {
                SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
                EditorApplication.EnterPlaymode();Attach();
            }
            static void Attach()
            {
                began=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;
                Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
            }
            static void Log(string message,string stack,LogType type)
            {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
            static void Tick()
            {
                if(EditorApplication.timeSinceStartup-began>240){Finish(new TimeoutException("P3 raster runner real-frame timeout"));return;}
                if(!EditorApplication.isPlaying)return;
                try
                {
                    if(!initialized)
                    {
                        game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product)return;
                        Initialize();Prepare();return;
                    }
                    if(Time.frameCount<preparedFrame+3)return;
                    Canvas.ForceUpdateCanvases();camera.Render();
                    var previous=RenderTexture.active;
                    try{RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();}
                    finally{RenderTexture.active=previous;}
                    var raster=pixels.GetPixels32();
                    Directory.CreateDirectory(Output);File.WriteAllBytes(Path.Combine(Output,imageName),pixels.EncodeToPNG());images.Add(imageName);
                    // Keep the failing raster as evidence too, rather than losing the
                    // exact missing-letter image when an assertion stops the runner.
                    foreach(var label in required)CheckTextRaster(label,raster);
                    checks.Add("Three actual render frames and nonempty raster text passed: "+imageName);
                    nextCase++;if(nextCase>=9){Finish(null);return;}Prepare();
                }
                catch(Exception exception){Finish(exception);}
            }
            static void Initialize()
            {
                oldQa=game.QaMode;game.QaMode=true;game.Run.Abort();game.Advance(0);
                string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P3-Raster-"+Guid.NewGuid().ToString("N"));
                game.Product.UseTestStore(directory,"{\"wallet\":31,\"best\":11}");game.Product.OpenHome();
                canvas=game.safeArea.GetComponentInParent<Canvas>();camera=game.presentation.followCamera;
                oldMode=canvas.renderMode;oldCanvasCamera=canvas.worldCamera;oldPlane=canvas.planeDistance;
                oldTarget=camera.targetTexture;oldAspect=camera.aspect;
                target=new RenderTexture(780,1688,24){name="P3 stable portrait raster target"};target.Create();
                pixels=new Texture2D(780,1688,TextureFormat.RGB24,false);
                camera.aspect=390f/844;camera.targetTexture=target;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                const string alphabet="ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz0123456789 .,:;!?/·+−–—→←★×()";
                var labels=canvas.GetComponentsInChildren<Text>(true);
                foreach(var group in labels.Where(label=>label.font&&label.font.dynamic).GroupBy(label=>new{label.font,label.fontSize,label.fontStyle}))
                    group.Key.font.RequestCharactersInTexture(alphabet,group.Key.fontSize,group.Key.fontStyle);
                foreach(var label in labels){label.cachedTextGenerator.Invalidate();label.SetAllDirty();}
                Canvas.ForceUpdateCanvases();initialized=true;
                if(Application.isBatchMode)Require(AudioListener.volume==0,"P3 stable raster setup broke batch mute");
            }
            static void Prepare()
            {
                var product=game.Product;
                if(game.Run.Mode==MetroMode.Training&&game.Run.Phase!=RunPhase.Result)game.EndProductRun();
                product.OpenTraining();
                if(nextCase==0)
                {
                    required=product.TrainingLessonButtons.Select(button=>button.GetComponentInChildren<Text>()).Concat(new[]{product.TrainingBackButton.GetComponentInChildren<Text>()}).ToArray();
                    imageName="p3-raster-school.png";
                }
                else if(nextCase<=6)
                {
                    int lesson=nextCase-1;Require(product.StartTraining(lesson),"P3 raster could not start lesson"+lesson);
                    TrainingFinish(game,lesson,60);
                    required=new[]{product.TrainingRetryButton.GetComponentInChildren<Text>(),product.TrainingSchoolButton.GetComponentInChildren<Text>()};
                    imageName="p3-raster-lesson-"+lesson+"-result.png";
                }
                else if(nextCase==7)
                {
                    Require(product.StartTraining(0),"P3 raster failure lesson could not start");int guard=1800;
                    while(game.Run.Phase!=RunPhase.Result&&guard-->0)TrainingStep(game,120);
                    Require(guard>0&&!product.TrainingSucceeded,"P3 raster failure fixture unexpectedly succeeded");
                    required=new[]{product.TrainingRetryButton.GetComponentInChildren<Text>(),product.TrainingSchoolButton.GetComponentInChildren<Text>()};
                    imageName="p3-raster-failure.png";
                }
                else
                {
                    Require(product.StartTraining(5),"P3 raster active lesson could not start");var driver=new TrainingInput();int guard=1200;
                    while(game.Run.Distance<26&&game.Run.Phase==RunPhase.Running&&guard-->0){driver.Drive(game,5);TrainingStep(game,120);}
                    Require(guard>0&&game.Run.Phase==RunPhase.Running,"P3 raster active lesson fixture ended");
                    required=new[]{product.CareerObjectiveLabel};imageName="p3-raster-active-instruction.png";
                }
                game.presentation.Sync(game.Run);game.SendMessage("UpdateUI");
                foreach(var label in required){Require(label&&label.gameObject.activeInHierarchy&&!string.IsNullOrWhiteSpace(label.text),"P3 raster expected label is absent");label.SetAllDirty();}
                Canvas.ForceUpdateCanvases();preparedFrame=Time.frameCount;
            }
            static void CheckTextRaster(Text label,Color32[] raster)
            {
                var corners=new Vector3[4];label.rectTransform.GetWorldCorners(corners);
                var points=corners.Select(corner=>camera.WorldToViewportPoint(corner)).ToArray();
                int x0=Mathf.Clamp(Mathf.CeilToInt(points.Min(point=>point.x)*target.width)+2,0,target.width-1);
                int x1=Mathf.Clamp(Mathf.FloorToInt(points.Max(point=>point.x)*target.width)-2,0,target.width-1);
                int y0=Mathf.Clamp(Mathf.CeilToInt(points.Min(point=>point.y)*target.height)+2,0,target.height-1);
                int y1=Mathf.Clamp(Mathf.FloorToInt(points.Max(point=>point.y)*target.height)-2,0,target.height-1);
                Require(x1>x0&&y1>y0,"P3 raster text rectangle is outside target: "+label.name);
                bool coloredInstruction=label==game.Product.CareerObjectiveLabel;
                Color expected=label.color;
                float expectedMaximum=Mathf.Max(expected.r,Mathf.Max(expected.g,expected.b));
                var expectedInk=new Vector3(expected.r,expected.g,expected.b)/Mathf.Max(.001f,expectedMaximum);
                int count=0,minX=x1,maxX=x0,minY=y1,maxY=y0;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                {
                    Color32 color=raster[y*target.width+x];
                    int high=Math.Max(color.r,Math.Max(color.g,color.b)),low=Math.Min(color.r,Math.Min(color.g,color.b));
                    if(coloredInstruction)
                    {
                        // The live instruction is intentionally yellow. Preserve the
                        // strict white test for all result/school button labels; only
                        // this instruction matches its authored foreground hue.
                        if(high<185||Vector3.SqrMagnitude(new Vector3(color.r,color.g,color.b)/Mathf.Max(1,high)-expectedInk)>.04f)continue;
                    }
                    else if(low<185||high-low>45)continue;
                    count++;minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
                }
                float scale=(x1-x0)/Mathf.Max(1,label.rectTransform.rect.width);
                float fontPixels=label.fontSize*scale;
                int glyphs=label.text.Count(character=>!char.IsWhiteSpace(character));
                int minimum=Mathf.Max(35,Mathf.CeilToInt(glyphs*fontPixels*fontPixels*.015f));
                float expectedSpan=Mathf.Min(label.rectTransform.rect.width,label.preferredWidth)*scale;
                Require(count>=minimum&&maxX-minX>=expectedSpan*.75f&&maxY-minY>=fontPixels*.35f,
                    "P3 actual text raster missing or truncated after3frames: "+label.text+" ink="+count+" minimum="+minimum+
                    " span="+(maxX-minX)+" expected="+expectedSpan+" height="+(maxY-minY)+" font="+fontPixels);
                checks.Add("Raster letters: "+label.text+(coloredInstruction?" color-matched ink=":" white=")+count+" span="+(maxX-minX)+" afterFrames="+(Time.frameCount-preparedFrame));
            }
            static void Finish(Exception exception)
            {
                SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
                if(exception!=null)errors.Add(exception.ToString());
                if(initialized)
                {
                    if(Application.isBatchMode&&AudioListener.volume!=0)errors.Add("P3 stable raster end leaked batch audio");
                    camera.targetTexture=oldTarget;camera.aspect=oldAspect;
                    canvas.renderMode=oldMode;canvas.worldCamera=oldCanvasCamera;canvas.planeDistance=oldPlane;
                    game.QaMode=oldQa;game.Product.RestoreDefaultStore();game.StartRun();
                    target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);
                }
                Directory.CreateDirectory(Output);
                File.WriteAllText(Path.Combine(Output,"p3-training-raster-results.json"),JsonUtility.ToJson(new RasterReport
                {
                    utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,
                    mode="Actual Play render frames, stable portrait RenderTexture/Canvas, raster letter checks; not physical Android",
                    success=errors.Count==0,checks=checks.ToArray(),errors=errors.ToArray(),images=images.ToArray()
                },true));
                if(Application.isBatchMode)EditorApplication.Exit(errors.Count==0?0:1);
            }
        }
    }
}
