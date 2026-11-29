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
        public static void RunMasteryRaster()=>MasteryRasterRunner.Start();
        public static void RunMasteryCompact()=>MasteryRasterRunner.Start(true);
        [InitializeOnLoad] static partial class MasteryRasterRunner
        {
            const string Key="MetroDrift.QA.MasteryRaster";
            static MetroGame game;static Camera camera,oldCanvasCamera;static Canvas canvas;
            static RenderTexture target,oldTarget;static Texture2D image;
            static RenderMode oldMode;static float oldAspect,oldPlane;static bool initialized,oldQa;
            static int index,preparedFrame;static double began;static string name;static Text[] labels;
            static readonly List<Action> cases=new List<Action>();
            static readonly List<string> checks=new List<string>(),images=new List<string>(),errors=new List<string>();
            [Serializable] sealed class Report {public string utc,unityVersion,mode;public bool success;public string[] checks,images,errors;}
            static MasteryRasterRunner(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
            public static void Start(bool compact=false)
            {SessionState.SetBool(CompactKey,compact);SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();}
            static void Attach()
            {
                began=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;
                Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
            }
            static void Log(string value,string stack,LogType type)
            {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(value+"\n"+stack);}
            static void Tick()
            {
                if(EditorApplication.timeSinceStartup-began>360){Finish(new TimeoutException("P5 actual render-frame raster timeout"));return;}
                if(!EditorApplication.isPlaying)return;
                try
                {
                    if(!initialized){game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product)return;Initialize();Prepare();return;}
                    if(Time.frameCount<preparedFrame+3)return;
                    Canvas.ForceUpdateCanvases();camera.Render();var old=RenderTexture.active;
                    try{RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();}finally{RenderTexture.active=old;}
                    Directory.CreateDirectory(Output);File.WriteAllBytes(Path.Combine(Output,name),image.EncodeToPNG());images.Add(name);
                    if(IsCompact){CompactGeometry();labels=CompactLabels();}
                    var pixels=image.GetPixels32();foreach(var label in labels)Raster(label,pixels);
                    if(name.Contains("drone-stage3"))DronePanelSeparation(game);
                    checks.Add("P5 actual stable RT text/render acceptance after"+(Time.frameCount-preparedFrame)+" real frames: "+name);
                    if(++index>=cases.Count){if(IsCompact)FinishCompactReachability();Finish(null);return;}Prepare();
                }
                catch(Exception exception){Finish(exception);}
            }
            static void Initialize()
            {
                oldQa=game.QaMode;game.QaMode=true;game.Run.Abort();game.Advance(0);
                MasteryStore(game,MasteryFixture(0,false),"RasterInitial");
                game.SendMessage("Update",SendMessageOptions.RequireReceiver);
                camera=game.presentation.followCamera;canvas=game.safeArea.GetComponentInParent<Canvas>();
                oldAspect=camera.aspect;oldTarget=camera.targetTexture;oldMode=canvas.renderMode;oldCanvasCamera=canvas.worldCamera;oldPlane=canvas.planeDistance;
                target=new RenderTexture(780,1688,24);target.Create();image=new Texture2D(780,1688,TextureFormat.RGB24,false);
                camera.aspect=390f/844;camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                const string glyphs="ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyz0123456789 .,:;!?/·+−–—→←★×°■◇()";
                foreach(var group in canvas.GetComponentsInChildren<Text>(true).Where(label=>label.font&&label.font.dynamic).GroupBy(label=>new{label.font,label.fontSize,label.fontStyle}))
                    group.Key.font.RequestCharactersInTexture(glyphs,group.Key.fontSize,group.Key.fontStyle);
                foreach(var label in canvas.GetComponentsInChildren<Text>(true)){label.cachedTextGenerator.Invalidate();label.SetAllDirty();}
                if(IsCompact){SaveCompactState();BuildCompactCases();}else BuildCases();initialized=true;
                if(Application.isBatchMode)Require(AudioListener.volume==0,"P5 raster setup broke batch-only silence");
            }
            static void BuildCases()
            {
                for(int branch=0;branch<3;branch++)
                {
                    int selected=branch;cases.Add(()=>
                    {
                        MasteryStore(game,MasteryFixture(2),"RasterBranch");OpenMasteryFromHome(game.Product);game.Product.CityBranchButtons[selected].onClick.Invoke();
                        labels=game.Product.CityContractLabels.Concat(game.Product.CityClaimButtons.Select(button=>button.GetComponentInChildren<Text>())).ToArray();
                        name="p5-raster-mastery-branch-"+selected+".png";
                    });
                }
                foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))
                {
                    var selected=slot;int count=Enumerable.Range(0,17).Count(i=>MetroWardrobeCatalog.At(i).Slot==slot);
                    for(int page=0;page<(count+2)/3;page++)
                    {
                        int selectedPage=page;cases.Add(()=>
                        {
                            MasteryStore(game,MasteryFixture(0,false),"RasterCatalog");game.Product.OpenGarage();game.Product.GarageWardrobeButton.onClick.Invoke();game.Product.SelectWardrobeSlot(selected);
                            for(int n=0;n<selectedPage;n++)game.Product.WardrobePageNext.onClick.Invoke();
                            labels=game.Product.WardrobeEquipButtons.Where(button=>button.gameObject.activeInHierarchy).Select(button=>button.GetComponentInChildren<Text>()).Concat(new[]{game.Product.WardrobePageLabel}).ToArray();
                            name="p5-raster-wardrobe-"+selected+"-page-"+selectedPage+".png";
                        });
                    }
                }
                for(int reward=0;reward<6;reward++)
                foreach(bool run in new[]{false,true})
                {
                    int selected=reward;bool inRun=run;cases.Add(()=>
                    {
                        MasteryStore(game,MasteryFixture(6,false),"RasterReward");var item=MetroCityRewards.At(selected);
                        game.Product.OpenGarage();game.Product.GarageWardrobeButton.onClick.Invoke();int row=FindRewardRow(game.Product,item);
                        game.Product.WardrobeEquipButtons[row].onClick.Invoke();game.Product.WardrobePreviewButtons[row].onClick.Invoke();
                        if(!inRun)
                        {
                            game.Product.WardrobePreview.RenderNow();Require(PreviewInk(game.Product.WardrobePreview.Texture)>300,"P5 actual reward preview RT is blank");
                            labels=new[]{game.Product.WardrobeEquipButtons[row].GetComponentInChildren<Text>()};
                        }
                        else
                        {
                            game.Product.WardrobeBackButton.onClick.Invoke();game.Product.GarageBackButton.onClick.Invoke();
                            game.StartProductRun(MetroProductCatalog.Career(game.route,0));game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
                            OnlyOneContext(game,"reward run",true);VisibleBounds(game.presentation);labels=new[]{game.Product.CareerObjectiveLabel};
                        }
                        name="p5-raster-reward-"+selected+(inRun?"-run.png":"-preview.png");
                    });
                }
                foreach(var mode in new[]{MetroMode.Career,MetroMode.Endless,MetroMode.Daily,MetroMode.Training})
                for(int stage=0;stage<3;stage++)
                {
                    var selectedMode=mode;int selectedStage=stage;cases.Add(()=>
                    {PrepareHud(game,selectedMode,selectedStage);labels=new[]{game.Product.CareerObjectiveLabel};name="p5-raster-hud-"+selectedMode+"-"+selectedStage+".png";});
                }
                cases.Add(()=>
                {
                    MasteryStore(game,MasteryFixture(0,false),"RasterDrone");
                    int template=game.route.items.FindIndex(item=>item.kind==ItemKind.Block);
                    var block=new RouteItem{kind=ItemKind.Block,lane=0,z=10,height=3,instanceId=1459001,templateIndex=template};
                    game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P5 actual drone/HUD",MetroMode.Career,0,0,140,0,new[]{block},new[]{2f}));
                    int guard=1200;
                    while(game.Run.ShieldBlocks==0&&game.Run.Phase!=RunPhase.Result&&guard-->0)
                    {if(game.Run.Phase==RunPhase.PowerChoice)game.powerButtons[(int)PowerKind.Shield].onClick.Invoke();game.Advance(1f/120);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}
                    Require(guard>0&&game.Run.PursuitWarningStage==3&&game.Run.ShieldBlocks==1,"P5 stage3 raster fixture did not produce a real shield alert");
                    ContextLabel(game,"DRONE");labels=new[]{game.Product.CareerObjectiveLabel};name="p5-raster-drone-stage3-context.png";
                });
            }
            static void Prepare()
            {
                if(game.Run.Mode!=MetroMode.Legacy&&game.Run.Phase!=RunPhase.Result&&game.Run.Phase!=RunPhase.Ready)game.EndProductRun();
                cases[index]();game.presentation.Sync(game.Run);game.SendMessage("UpdateUI");
                if(IsCompact)foreach(var label in canvas.GetComponentsInChildren<Text>(true).Where(value=>value.gameObject.activeInHierarchy&&value.font&&value.font.dynamic))
                    label.font.RequestCharactersInTexture(label.text,label.fontSize,label.fontStyle);
                foreach(var label in labels){Require(label&&label.gameObject.activeInHierarchy&&!string.IsNullOrWhiteSpace(label.text),"P5 raster expected label missing: "+name);label.SetAllDirty();}
                Canvas.ForceUpdateCanvases();preparedFrame=Time.frameCount;
            }
            static void Raster(Text label,Color32[] pixels)
            {
                var corners=new Vector3[4];label.rectTransform.GetWorldCorners(corners);var points=corners.Select(camera.WorldToViewportPoint).ToArray();
                int width=target.width,height=target.height;
                int x0=Mathf.Clamp(Mathf.CeilToInt(points.Min(p=>p.x)*width)+2,0,width-1),x1=Mathf.Clamp(Mathf.FloorToInt(points.Max(p=>p.x)*width)-2,0,width-1);
                int y0=Mathf.Clamp(Mathf.CeilToInt(points.Min(p=>p.y)*height)+2,0,height-1),y1=Mathf.Clamp(Mathf.FloorToInt(points.Max(p=>p.y)*height)-2,0,height-1);
                Require(x1>x0&&y1>y0,"P5 text rectangle lies outside actual raster: "+label.name);
                bool colored=label==game.Product.CareerObjectiveLabel;Color expected=label.color;
                var hue=new Vector3(expected.r,expected.g,expected.b)/Mathf.Max(.001f,Mathf.Max(expected.r,Mathf.Max(expected.g,expected.b)));
                int ink=0,minX=x1,maxX=x0,minY=y1,maxY=y0;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                {
                    var pixel=pixels[y*width+x];int high=Math.Max(pixel.r,Math.Max(pixel.g,pixel.b)),low=Math.Min(pixel.r,Math.Min(pixel.g,pixel.b));
                    if(colored?(high<185||Vector3.SqrMagnitude(new Vector3(pixel.r,pixel.g,pixel.b)/Mathf.Max(1,high)-hue)>.04f):(low<185||high-low>45))continue;
                    ink++;minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
                }
                float scale=(x1-x0)/Mathf.Max(1,label.rectTransform.rect.width),font=label.fontSize*scale;
                int minimum=Mathf.Max(35,Mathf.CeilToInt(label.text.Count(c=>!char.IsWhiteSpace(c))*font*font*.015f));
                // PreferredWidth describes the unwrapped string. Compare against
                // actual laid-out glyph quads instead, while independently requiring
                // that vertical truncation did not discard any generated character.
                using(var complete=new TextGenerator())
                {
                    var settings=label.GetGenerationSettings(label.rectTransform.rect.size);settings.verticalOverflow=VerticalWrapMode.Overflow;
                    Require(complete.Populate(label.text,settings),"P5 full-layout character generation failed: "+label.text);
                    Require(label.cachedTextGenerator.characterCountVisible>=complete.characterCountVisible,
                        "P5 actual label vertically truncated generated characters: "+label.text+" actual="+label.cachedTextGenerator.characterCountVisible+" full="+complete.characterCountVisible);
                }
                float span=GlyphSpanAndInk(label,pixels,colored,hue);
                Require(ink>=minimum&&maxX-minX>=span*.75f&&maxY-minY>=font*.35f,
                    "P5 raster letters missing/truncated after3frames: "+label.text+" ink="+ink+" min="+minimum+" span="+(maxX-minX)+" expected="+span+" font="+font);
            }
            static float GlyphSpanAndInk(Text label,Color32[] pixels,bool colored,Vector3 hue)
            {
                // Unity6000.3 returns the CanvasRenderer-owned mesh. Borrow it for
                // this read only; never create, replace or destroy that owned mesh.
                var mesh=label.canvasRenderer.GetMesh();Require(mesh,"P5 actual Canvas text mesh is absent: "+label.text);
                float min=float.PositiveInfinity,max=float.NegativeInfinity;int glyphs=0;
                {
                    var vertices=mesh.vertices;var colors=mesh.colors32;var uv=mesh.uv;
                    for(int i=0;i+3<vertices.Length;i+=4)
                    {
                        // Ignore black shadow/outline copies, but inspect every actual
                        // foreground glyph quad. Spaces/newlines have no drawable area.
                        if(colors.Length>i&&colors[i].r<100&&colors[i].g<100&&colors[i].b<100)continue;
                        var points=new Vector3[4];for(int j=0;j<4;j++)points[j]=camera.WorldToViewportPoint(label.transform.TransformPoint(vertices[i+j]));
                        float left=points.Min(p=>p.x)*target.width,right=points.Max(p=>p.x)*target.width,bottom=points.Min(p=>p.y)*target.height,top=points.Max(p=>p.y)*target.height;
                        if(right-left<.5f||top-bottom<.5f)continue;
                        min=Mathf.Min(min,left);max=Mathf.Max(max,right);glyphs++;
                        int hits=0;
                        for(int y=Mathf.Max(0,Mathf.FloorToInt(bottom));y<=Mathf.Min(target.height-1,Mathf.CeilToInt(top));y++)
                        for(int x=Mathf.Max(0,Mathf.FloorToInt(left));x<=Mathf.Min(target.width-1,Mathf.CeilToInt(right));x++)
                        {
                            var p=pixels[y*target.width+x];int high=Math.Max(p.r,Math.Max(p.g,p.b)),low=Math.Min(p.r,Math.Min(p.g,p.b));
                            if(colored?high>=185&&Vector3.SqrMagnitude(new Vector3(p.r,p.g,p.b)/Mathf.Max(1,high)-hue)<=.04f:low>=185&&high-low<=45)hits++;
                        }
                        // A tiny punctuation mark may contain only partially covered
                        // pixels at1x. Keep the white-letter threshold above intact;
                        // identify this exact atlas glyph before checking its AA ink.
                        string punctuation="";
                        bool antialiased=hits==0&&Mathf.Max(right-left,top-bottom)<=8&&
                            TinyPunctuation(label,uv,i,out punctuation)&&
                            PunctuationInk(label,pixels,left,bottom,right,top);
                        Require(hits>0||antialiased,"P5 actual laid-out glyph has no foreground raster pixels: "+label.text+" quad="+(i/4)+" rect="+new Rect(left,bottom,right-left,top-bottom)+" atlasPunctuation="+punctuation);
                    }
                    Require(glyphs>0&&max>min,"P5 text has no actual foreground glyph geometry: "+label.text);
                    return max-min;
                }
            }
            static bool TinyPunctuation(Text label,Vector2[] uv,int index,out string character)
            {
                character="";if(uv.Length<index+4||!label.font)return false;
                var actual=Rect.MinMaxRect(uv.Skip(index).Take(4).Min(v=>v.x),uv.Skip(index).Take(4).Min(v=>v.y),
                    uv.Skip(index).Take(4).Max(v=>v.x),uv.Skip(index).Take(4).Max(v=>v.y));
                int size=label.resizeTextForBestFit?label.cachedTextGenerator.fontSizeUsedForBestFit:label.fontSize;
                foreach(char c in label.text.Distinct())
                {
                    if(!char.IsPunctuation(c)||!label.font.GetCharacterInfo(c,out var info,size,label.fontStyle))continue;
                    var corners=new[]{info.uvBottomLeft,info.uvBottomRight,info.uvTopLeft,info.uvTopRight};
                    var expected=Rect.MinMaxRect(corners.Min(v=>v.x),corners.Min(v=>v.y),corners.Max(v=>v.x),corners.Max(v=>v.y));
                    if(Mathf.Abs(actual.xMin-expected.xMin)<.00001f&&Mathf.Abs(actual.xMax-expected.xMax)<.00001f&&
                       Mathf.Abs(actual.yMin-expected.yMin)<.00001f&&Mathf.Abs(actual.yMax-expected.yMax)<.00001f)
                    {character=c.ToString();return true;}
                }
                return false;
            }
            static bool PunctuationInk(Text label,Color32[] pixels,float left,float bottom,float right,float top)
            {
                int x0=Mathf.Max(0,Mathf.FloorToInt(left)),x1=Mathf.Min(target.width-1,Mathf.CeilToInt(right));
                int y0=Mathf.Max(0,Mathf.FloorToInt(bottom)),y1=Mathf.Min(target.height-1,Mathf.CeilToInt(top));
                // Infer the local background from the darkest nearby border pixel.
                // A true AA stroke must move all RGB channels toward the authored
                // foreground with a consistent alpha, not merely be brighter neon.
                Color32 background=new Color32(255,255,255,255);int darkest=765;
                for(int y=Mathf.Max(0,y0-1);y<=Mathf.Min(target.height-1,y1+1);y++)
                for(int x=Mathf.Max(0,x0-1);x<=Mathf.Min(target.width-1,x1+1);x++)
                {
                    if(x>x0-1&&x<x1+1&&y>y0-1&&y<y1+1)continue;
                    var p=pixels[y*target.width+x];int brightness=p.r+p.g+p.b;
                    if(brightness<darkest){darkest=brightness;background=p;}
                }
                var foreground=(Color32)label.color;
                float dr=foreground.r-background.r,dg=foreground.g-background.g,db=foreground.b-background.b;
                if(dr<60||dg<60||db<60)return false;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                {
                    var p=pixels[y*target.width+x];
                    float ar=(p.r-background.r)/dr,ag=(p.g-background.g)/dg,ab=(p.b-background.b)/db;
                    float low=Mathf.Min(ar,Mathf.Min(ag,ab)),high=Mathf.Max(ar,Mathf.Max(ag,ab));
                    if(low>=.25f&&high<=1.05f&&high-low<=.15f)return true;
                }
                return false;
            }
            static void DronePanelSeparation(MetroGame game)
            {
                var drone=game.presentation.GetComponent<MetroPursuitView>();Require(drone&&drone.ActiveDroneCount==1,"P5 stage3 physical drone missing");
                var panel=(RectTransform)game.Product.MissionHud.transform;var corners=new Vector3[4];panel.GetWorldCorners(corners);
                var points=corners.Select(camera.WorldToViewportPoint).ToArray();var hud=Rect.MinMaxRect(points.Min(p=>p.x),points.Min(p=>p.y),points.Max(p=>p.x),points.Max(p=>p.y));
                float minX=1,minY=1,maxX=0,maxY=0;
                foreach(var filter in drone.Drone.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer=filter.GetComponent<Renderer>();if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy||!filter.sharedMesh)continue;
                    foreach(var vertex in filter.sharedMesh.vertices)
                    {var point=camera.WorldToViewportPoint(filter.transform.TransformPoint(vertex));minX=Mathf.Min(minX,point.x);maxX=Mathf.Max(maxX,point.x);minY=Mathf.Min(minY,point.y);maxY=Mathf.Max(maxY,point.y);}
                }
                var projected=Rect.MinMaxRect(minX,minY,maxX,maxY);
                Require(!hud.Overlaps(projected),"P5 real stage3 drone geometry overlaps actual one-target HUD: drone="+projected+" panel="+hud+"; inspect saved PNG");
                VisibleBounds(game.presentation);checks.Add("P5 real stage3 drone geometry, rider/deck and one target panel remain separated in actual render-frame PNG");
            }
            static void Finish(Exception exception)
            {
                SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;if(exception!=null)errors.Add(exception.ToString());
                if(initialized)
                {
                    if(Application.isBatchMode&&AudioListener.volume!=0)errors.Add("P5 raster leaked batch audio");
                    if(IsCompact)RestoreCompactState();
                    camera.targetTexture=oldTarget;camera.aspect=oldAspect;canvas.renderMode=oldMode;canvas.worldCamera=oldCanvasCamera;canvas.planeDistance=oldPlane;
                    game.QaMode=oldQa;game.Product.RestoreDefaultStore();game.StartRun();target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);
                }
                Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,IsCompact?"p5-mastery-compact-results.json":"p5-mastery-raster-results.json"),JsonUtility.ToJson(new Report
                {utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,
                    mode=IsCompact?"Actual1x320x568/safe520 and safe480,390x844/safe790; projected48reference targets and3real frames; not Android dp/device acceptance":
                        "Stable portrait RT/Canvas and3actual render frames, real UI raster/geometry; not physical Android",
                    success=errors.Count==0,checks=checks.ToArray(),images=images.ToArray(),errors=errors.ToArray()},true));
                SessionState.SetBool(CompactKey,false);
                if(Application.isBatchMode)EditorApplication.Exit(errors.Count==0?0:1);
            }
        }
    }
}
