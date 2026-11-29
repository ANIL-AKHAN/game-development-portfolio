using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroClarityChecks
    {
        static Color[] ShaderPixels(Material material,Texture2D source,float detail,RenderTexture target)
        {
            var active=RenderTexture.active;bool srgb=GL.sRGBWrite;
            var read=new Texture2D(source.width,source.height,TextureFormat.RGBAFloat,false,true);
            try
            {
                material.SetFloat("_Detail",detail);GL.sRGBWrite=false;
                Graphics.Blit(source,target,material,3);RenderTexture.active=target;
                read.ReadPixels(new Rect(0,0,source.width,source.height),0,0);read.Apply();return read.GetPixels();
            }
            finally{RenderTexture.active=active;GL.sRGBWrite=srgb;Object.DestroyImmediate(read);}
        }
        static void ShaderBounds()
        {
            var shader=Shader.Find("Hidden/MetroDrift/Finish");Require(shader&&shader.isSupported,"Finish shader unsupported");
            var material=new Material(shader);var input=new Texture2D(32,32,TextureFormat.RGBAFloat,false,true);
            var target=new RenderTexture(32,32,0,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
            try
            {
                input.filterMode=FilterMode.Point;input.wrapMode=TextureWrapMode.Clamp;
                material.SetTexture("_BloomTex",Texture2D.blackTexture);material.SetFloat("_Bloom",0);
                material.SetFloat("_Exposure",1);material.SetFloat("_Vignette",0);target.Create();
                var source=new Color[1024];for(int i=0;i<source.Length;i++)source[i]=new Color(.2f,.3f,.4f,1);
                input.SetPixels(source);input.Apply();var flat=ShaderPixels(material,input,.28f,target);
                float flatError=0;foreach(var p in flat)flatError=Mathf.Max(flatError,Mathf.Abs(p.r-.2f),Mathf.Abs(p.g-.3f),Mathf.Abs(p.b-.4f));
                Check(flatError<.002f,"Actual GPU sharpening preserves a constant linear flat field, maximum error="+flatError);
                for(int y=0;y<32;y++)for(int x=0;x<32;x++)
                {
                    float value=.35f+.16f*Mathf.Sin(x*.7f)*Mathf.Cos(y*.5f);
                    source[y*32+x]=new Color(value,value*.82f,value*.65f,1);
                }
                input.SetPixels(source);input.Apply();var old=ShaderPixels(material,input,0,target);var enhanced=ShaderPixels(material,input,.28f,target);
                float maximum=0,total=0;
                for(int i=0;i<old.Length;i++)
                {
                    float delta=Mathf.Max(Mathf.Abs(old[i].r-enhanced[i].r),Mathf.Abs(old[i].g-enhanced[i].g),Mathf.Abs(old[i].b-enhanced[i].b));
                    maximum=Mathf.Max(maximum,delta);total+=delta;
                    Require(enhanced[i].r>=.18f&&enhanced[i].r<=.52f,"Sharpening generated a new visible luminance fringe");
                }
                Check(total>.1f&&maximum<.061f,"Actual GPU detail pass changes curved local contrast within the explicit 0.06 linear bound, max="+maximum);
            }
            finally{target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(input);Object.DestroyImmediate(material);}
        }
        static Color32[] Capture(MetroGame game,string name,int width=430,int height=860,bool hud=true)
        {
            var camera=game.presentation.followCamera;var previous=camera.targetTexture;var active=RenderTexture.active;
            var canvas=game.safeArea.GetComponentInParent<Canvas>();var mode=canvas.renderMode;var owner=canvas.worldCamera;
            float distance=canvas.planeDistance,aspect=camera.aspect;bool canvasEnabled=canvas.enabled;
            // This is a display-referred PNG target, like the native backbuffer.
            // The camera still owns its HDR intermediate. A linear HDR target
            // read directly into RGB24/PNG would omit the display transfer and
            // produce falsely dark evidence despite unchanged game lighting.
            var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            int requested=QualitySettings.antiAliasing>0?QualitySettings.antiAliasing:1;
            var descriptor=rt.descriptor;descriptor.msaaSamples=requested;
            int supported=SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
            rt.antiAliasing=Mathf.Max(1,supported);
            var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;camera.aspect=width/(float)height;rt.Create();
                if(hud)
                {
                    game.SendMessage("UpdateUI");canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                    foreach(var text in canvas.GetComponentsInChildren<Text>(true))
                        if(text.font)text.font.RequestCharactersInTexture(text.text,text.fontSize,text.fontStyle);
                }
                else canvas.enabled=false;
                Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=rt;
                texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();var pixels=texture.GetPixels32();
                int min=255,max=0;for(int i=0;i<pixels.Length;i+=137){min=Math.Min(min,pixels[i].r);max=Math.Max(max,pixels[i].r);}
                Require(max-min>35,"Blank actual render: "+name);
                Require(rt.width==width&&rt.height==height&&rt.antiAliasing==Mathf.Max(1,supported),"Render target dimensions/MSAA differ from acceptance record");
                Require(QualitySettings.activeColorSpace!=ColorSpace.Linear||rt.sRGB,
                    "Linear-project PNG acceptance target omitted the sRGB display transfer");
                File.WriteAllBytes(Path.Combine(Output,name),texture.EncodeToPNG());images.Add(name);
                renders.Add(new RenderFact{name=name,width=width,height=height,samples=rt.antiAliasing,
                    requestedSamples=requested,supportedSamples=supported,targetSRGB=rt.sRGB,
                    targetGraphicsFormat=rt.graphicsFormat.ToString(),colorSpace=QualitySettings.activeColorSpace.ToString(),
                    renderPipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?
                        UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name:"Built-in",
                    cameraRenderingPath=camera.actualRenderingPath.ToString(),cameraHDR=camera.allowHDR,
                    detail=camera.GetComponent<MetroImageFinish>().detail});return pixels;
            }
            finally
            {
                canvas.renderMode=mode;canvas.worldCamera=owner;canvas.planeDistance=distance;canvas.enabled=canvasEnabled;
                camera.targetTexture=previous;camera.aspect=aspect;RenderTexture.active=active;
                rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(texture);
                game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            }
        }
        static void ClarityImages(MetroGame game)
        {
            Fresh(game);To(game,12);
            var finish=game.presentation.followCamera.GetComponent<MetroImageFinish>();Require(finish,"Missing finish component");
            float detail=finish.detail;var camera=game.presentation.followCamera;
            try
            {
                foreach(var dimensions in new[]{new Vector2Int(430,860),new Vector2Int(720,1280)})
                {
                    float time=game.Run.Time;var deck=game.presentation.board.localToWorldMatrix;
                    finish.detail=0;var before=Capture(game,"n1-detail0-"+dimensions.x+"x"+dimensions.y+".png",dimensions.x,dimensions.y);
                    finish.detail=.28f;var after=Capture(game,"n1-detail028-"+dimensions.x+"x"+dimensions.y+".png",dimensions.x,dimensions.y);
                    long changed=0;int maximum=0;
                    for(int i=0;i<before.Length;i++)
                    {
                        int difference=Math.Max(Math.Abs(before[i].r-after[i].r),Math.Max(Math.Abs(before[i].g-after[i].g),Math.Abs(before[i].b-after[i].b)));
                        if(difference>0)changed++;maximum=Math.Max(maximum,difference);
                    }
                    Check(changed>before.Length/1000&&game.Run.Time==time&&deck==game.presentation.board.localToWorldMatrix,
                        "Same actual pose/time at native "+dimensions.x+"x"+dimensions.y+" changes with detail0→0.28; changedPixels="+changed+" max8bitDelta="+maximum);
                }
                Check(camera.allowMSAA&&QualitySettings.antiAliasing>=2,"Actual camera permits configured MSAA; capture receipt records supported target samples separately");
            }
            finally{finish.detail=detail;}
        }
    }
}
