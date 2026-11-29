using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroStyleChecks
    {
        static Canvas rasterCanvas;static CanvasScaler rasterScaler;static Camera rasterCamera,oldWorldCamera;
        static RenderTexture rasterTarget,oldCameraTarget;static Texture2D rasterPixels;
        static RenderMode oldRenderMode;static float oldPlane,oldRasterAspect,oldMatch;
        static Vector2 oldSafeMin,oldSafeMax,oldSafeOffsetMin,oldSafeOffsetMax;
        static Rect referenceSafe;
        static void CapturePreview(string name)
        {
            var preview=game.Product.MoveStylePreview;preview.Tick(0);var source=preview.Texture;
            Require(source&&source.IsCreated(),"Private preview texture unavailable");
            var camera=preview.Rider.parent.GetComponentsInChildren<Camera>(true).FirstOrDefault();
            Require(camera,"Private real-mesh preview camera unavailable");
            int vertices=0;
            foreach(var renderer in preview.Rider.GetComponentsInChildren<Renderer>(true))
            {
                if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
                Mesh mesh;Vector3[] points;
                if(renderer is SkinnedMeshRenderer skin){mesh=skin.sharedMesh;points=MetroChecks.SkinnedWorldVertices(skin).ToArray();}
                else
                {
                    var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                    mesh=filter.sharedMesh;points=mesh.vertices.Select(renderer.transform.TransformPoint).ToArray();
                }
                foreach(int index in mesh.triangles.Distinct())
                {
                    Vector3 p=camera.WorldToViewportPoint(points[index]);vertices++;
                    Require(p.z>0&&p.x>.002f&&p.x<.998f&&p.y>.002f&&p.y<.998f,
                        "Actual indexed style preview vertex clipped: "+name+" "+renderer.name+" "+p);
                }
            }
            Check(vertices>1000,"Actual head/deck indexed geometry remains within the private preview camera: "+name);
            SaveTexture(source,name);
        }
        static void SaveTexture(RenderTexture target,string name)
        {
            var active=RenderTexture.active;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                var pixels=image.GetPixels32();int min=255,max=0;
                for(int i=0;i<pixels.Length;i+=97){min=Math.Min(min,pixels[i].r);max=Math.Max(max,pixels[i].r);}
                Require(max-min>30,"Actual style raster is empty/blank: "+name);
                Directory.CreateDirectory(Output);File.WriteAllBytes(Path.Combine(Output,name),image.EncodeToPNG());images.Add(name);
            }
            finally{RenderTexture.active=active;Object.DestroyImmediate(image);}
        }
        static void CaptureGameplay(string name)
        {
            var camera=game.presentation.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();
            var mode=canvas.renderMode;var owner=canvas.worldCamera;float plane=canvas.planeDistance,aspect=camera.aspect;
            var previous=camera.targetTexture;var target=new RenderTexture(430,860,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var descriptor=target.descriptor;descriptor.msaaSamples=Math.Max(1,QualitySettings.antiAliasing);
            target.antiAliasing=Math.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));target.Create();
            try
            {
                camera.targetTexture=target;camera.aspect=.5f;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                game.presentation.Sync(game.Run);Canvas.ForceUpdateCanvases();camera.Render();camera.Render();SaveTexture(target,name);
            }
            finally
            {
                canvas.renderMode=mode;canvas.worldCamera=owner;canvas.planeDistance=plane;camera.targetTexture=previous;camera.aspect=aspect;
                target.Release();Object.DestroyImmediate(target);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            }
        }
        static void InitializeRaster()
        {
            rasterCanvas=game.safeArea.GetComponentInParent<Canvas>();rasterScaler=rasterCanvas.GetComponent<CanvasScaler>();rasterCamera=game.presentation.followCamera;
            oldRenderMode=rasterCanvas.renderMode;oldWorldCamera=rasterCanvas.worldCamera;oldPlane=rasterCanvas.planeDistance;
            oldCameraTarget=rasterCamera.targetTexture;oldRasterAspect=rasterCamera.aspect;oldMatch=rasterScaler.matchWidthOrHeight;
            oldSafeMin=game.safeArea.anchorMin;oldSafeMax=game.safeArea.anchorMax;oldSafeOffsetMin=game.safeArea.offsetMin;oldSafeOffsetMax=game.safeArea.offsetMax;
            rasterCanvas.renderMode=RenderMode.ScreenSpaceCamera;rasterCanvas.worldCamera=rasterCamera;rasterCanvas.planeDistance=.5f;
        }
        static void Reference(int width,int height,int top,int bottom)
        {
            if(rasterTarget){rasterCamera.targetTexture=null;rasterTarget.Release();Object.DestroyImmediate(rasterTarget);Object.DestroyImmediate(rasterPixels);}
            rasterTarget=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var descriptor=rasterTarget.descriptor;descriptor.msaaSamples=Math.Max(1,QualitySettings.antiAliasing);
            rasterTarget.antiAliasing=Math.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));rasterTarget.Create();
            rasterPixels=new Texture2D(width,height,TextureFormat.RGB24,false);rasterCamera.targetTexture=rasterTarget;rasterCamera.aspect=width/(float)height;
            rasterScaler.matchWidthOrHeight=width/(float)height>.52f?1:0;
            game.safeArea.anchorMin=new Vector2(0,bottom/(float)height);game.safeArea.anchorMax=new Vector2(1,1-top/(float)height);
            game.safeArea.offsetMin=game.safeArea.offsetMax=Vector2.zero;referenceSafe=new Rect(0,bottom,width,height-top-bottom);
            Canvas.ForceUpdateCanvases();game.Product.Render();Canvas.ForceUpdateCanvases();
            foreach(var label in rasterCanvas.GetComponentsInChildren<Text>(true))
                if(label.font){label.font.RequestCharactersInTexture(label.text,label.fontSize,label.fontStyle);label.SetAllDirty();}
        }
        static IEnumerable<object> CompactCases()
        {
            InitializeRaster();game.EndProductRun();game.Product.OpenHome();game.Product.HomeGarageButton.onClick.Invoke();game.Product.GarageMoveStyleButton.onClick.Invoke();
            foreach(var frame in new[]{new[]{320,568,24,24},new[]{320,568,44,44},new[]{390,844,24,30},new[]{844,390,16,16}})
            {
                Reference(frame[0],frame[1],frame[2],frame[3]);var reached=new HashSet<int>();
                foreach(float scroll in new[]{1f,.5f,0f})
                {
                    game.Product.MoveStyleScroll.verticalNormalizedPosition=scroll;
                    Canvas.ForceUpdateCanvases();game.Product.Render();
                    int before=Time.frameCount;
                    while(Time.frameCount<before+3){EditorApplication.QueuePlayerLoopUpdate();yield return null;}
                    Require(Time.frameCount>=before+3,"Compact raster did not advance three actual frames");
                    game.Product.Render();Canvas.ForceUpdateCanvases();rasterCamera.Render();
                    // Retain the real failing screen too if a geometry/ink gate stops this case.
                    SaveTexture(rasterTarget,"e1-style-"+frame[0]+"x"+frame[1]+"-safe"+(frame[1]-frame[2]-frame[3])+"-scroll"+Mathf.RoundToInt(scroll*100)+".png");
                    var actualSafe=Project(game.safeArea);
                    Require(Mathf.Abs(actualSafe.width-referenceSafe.width)<.6f&&Mathf.Abs(actualSafe.height-referenceSafe.height)<.6f&&Mathf.Abs(actualSafe.yMin-referenceSafe.yMin)<.6f,
                        "Explicit compact safe area was overwritten/misprojected: "+actualSafe+" expected="+referenceSafe);
                    PreviewAndStatusGeometry();
                    SelectedStatusInk();
                    for(int i=0;i<4;i++)
                    {
                        var button=game.Product.MoveStyleButtons[i];Rect full=Project((RectTransform)button.transform),clip=Clip(button.transform);
                        Require(full.height>=47.99f&&full.width>=47.99f,"Actual compact style target is below48 raster pixels: "+button.name+" "+full);
                        if(Inside(full,clip))
                        {
                            reached.Add(i);var label=button.GetComponentInChildren<Text>();
                            Require(label&&label.text.Contains(MetroMoveStyleCatalog.Title(i)),"Real style label lost expected full identity");
                            if(button.IsInteractable())
                            {
                                var pointer=new PointerEventData(EventSystem.current){position=full.center};var hits=new List<RaycastResult>();
                                EventSystem.current.RaycastAll(pointer,hits);
                                Require(hits.Any(hit=>hit.gameObject&&hit.gameObject.transform.IsChildOf(button.transform)),"Fully visible style button cannot receive its actual center raycast");
                            }
                        }
                    }
                    Rect back=Project((RectTransform)game.Product.MoveStyleBackButton.transform);
                    Require(back.height>=47.99f&&Inside(back,referenceSafe),"Back action clipped or too small in compact style screen");
                    Check(true,"Actual safe-area target geometry, labels and raycasts passed "+frame[0]+"x"+frame[1]+" safe"+(frame[1]-frame[2]-frame[3])+" scroll"+scroll);
                }
                Check(reached.Count==4,"Every style choice is reachable by real ScrollRect across native raster safe area "+frame[0]+"x"+frame[1]);
            }
            RestoreRaster();
        }
        static void PreviewAndStatusGeometry()
        {
            var product=game.Product;
            Require(product.MoveStylePreviewFrame&&product.MoveStyleImage&&product.MoveStyleViewport&&product.MoveStyleSelectedLabel,
                "Dedicated style preview frame/image/list/status references missing");
            Rect frame=Project(product.MoveStylePreviewFrame),image=Project(product.MoveStyleImage.rectTransform),
                list=Project(product.MoveStyleViewport),status=Project(product.MoveStyleSelectedLabel.rectTransform);
            Require(image.width>1&&image.height>1&&Inside(image,frame)&&Inside(frame,referenceSafe),
                "Actual fitted RawImage quad escaped its dedicated safe preview frame: image="+image+" frame="+frame);
            Rect listOverlap=Intersect(image,list),statusOverlap=Intersect(image,status);
            Require(listOverlap.width*listOverlap.height<.001f&&statusOverlap.width*statusOverlap.height<.001f,
                "Actual preview quad covers style list or selected status: image="+image+" list="+list+" status="+status);
            Require(Inside(status,referenceSafe),"Selected style status is outside the real safe area");
            Check(true,"Actual fitted RawImage quad stays in its frame and cannot cover the list/status at "+rasterTarget.width+"x"+rasterTarget.height);
        }
        static Color32[] ReadRaster()
        {
            var active=RenderTexture.active;
            try
            {
                RenderTexture.active=rasterTarget;rasterPixels.ReadPixels(new Rect(0,0,rasterTarget.width,rasterTarget.height),0,0);rasterPixels.Apply();
                return rasterPixels.GetPixels32();
            }
            finally{RenderTexture.active=active;}
        }
        static void SelectedStatusInk()
        {
            var label=game.Product.MoveStyleSelectedLabel;
            Require(label.enabled&&label.gameObject.activeInHierarchy&&label.color.a>.1f&&!label.canvasRenderer.cull,
                "Selected style label is hidden, transparent or culled");
            // Borrow the current CanvasRenderer mesh read-only; never destroy its live mesh.
            var mesh=label.canvasRenderer.GetMesh();
            int nonWhitespace=label.text.Count(character=>!char.IsWhiteSpace(character));
            Require(mesh&&mesh.vertexCount>=nonWhitespace*4&&nonWhitespace>0,
                "Selected style label has no full current rendered glyph geometry");
            Rect rect=Intersect(Project(label.rectTransform),referenceSafe);
            var shown=ReadRaster();Color32[] hidden;
            try
            {
                label.enabled=false;Canvas.ForceUpdateCanvases();rasterCamera.Render();hidden=ReadRaster();
            }
            finally{label.enabled=true;Canvas.ForceUpdateCanvases();rasterCamera.Render();}
            int changed=0,maxDifference=0;
            int minX=Mathf.Clamp(Mathf.CeilToInt(rect.xMin),0,rasterTarget.width-1),maxX=Mathf.Clamp(Mathf.FloorToInt(rect.xMax),0,rasterTarget.width-1);
            int minY=Mathf.Clamp(Mathf.CeilToInt(rect.yMin),0,rasterTarget.height-1),maxY=Mathf.Clamp(Mathf.FloorToInt(rect.yMax),0,rasterTarget.height-1);
            for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++)
            {
                int index=y*rasterTarget.width+x;
                int difference=Math.Max(Math.Abs(shown[index].r-hidden[index].r),Math.Max(Math.Abs(shown[index].g-hidden[index].g),Math.Abs(shown[index].b-hidden[index].b)));
                if(difference>20)changed++;maxDifference=Math.Max(maxDifference,difference);
            }
            Check(changed>nonWhitespace*2&&maxDifference>30,
                "Selected style text contributes actual visible raster ink, not only a nonempty string/mesh; changedPixels="+changed+" maxDelta="+maxDifference);
        }
        static Rect Project(RectTransform rect)
        {
            var corners=new Vector3[4];rect.GetWorldCorners(corners);var p=corners.Select(rasterCamera.WorldToViewportPoint).ToArray();
            return Rect.MinMaxRect(p.Min(x=>x.x)*rasterTarget.width,p.Min(x=>x.y)*rasterTarget.height,p.Max(x=>x.x)*rasterTarget.width,p.Max(x=>x.y)*rasterTarget.height);
        }
        static Rect Intersect(Rect a,Rect b)
        {float x=Mathf.Max(a.xMin,b.xMin),y=Mathf.Max(a.yMin,b.yMin);return Rect.MinMaxRect(x,y,Mathf.Max(x,Mathf.Min(a.xMax,b.xMax)),Mathf.Max(y,Mathf.Min(a.yMax,b.yMax)));}
        static Rect Clip(Transform transform)
        {
            Rect result=referenceSafe;
            foreach(var mask in transform.GetComponentsInParent<RectMask2D>(true))if(mask.enabled&&mask.gameObject.activeInHierarchy)result=Intersect(result,Project(mask.rectTransform));
            return result;
        }
        static bool Inside(Rect value,Rect bounds)=>value.xMin>=bounds.xMin-.5f&&value.xMax<=bounds.xMax+.5f&&value.yMin>=bounds.yMin-.5f&&value.yMax<=bounds.yMax+.5f;
        static void RestoreRaster()
        {
            if(!rasterCanvas)return;
            rasterCanvas.renderMode=oldRenderMode;rasterCanvas.worldCamera=oldWorldCamera;rasterCanvas.planeDistance=oldPlane;
            rasterCamera.targetTexture=oldCameraTarget;rasterCamera.aspect=oldRasterAspect;rasterScaler.matchWidthOrHeight=oldMatch;
            game.safeArea.anchorMin=oldSafeMin;game.safeArea.anchorMax=oldSafeMax;game.safeArea.offsetMin=oldSafeOffsetMin;game.safeArea.offsetMax=oldSafeOffsetMax;
            if(rasterTarget){rasterTarget.Release();Object.DestroyImmediate(rasterTarget);}if(rasterPixels)Object.DestroyImmediate(rasterPixels);
            rasterCanvas=null;rasterTarget=null;rasterPixels=null;
        }
    }
}
