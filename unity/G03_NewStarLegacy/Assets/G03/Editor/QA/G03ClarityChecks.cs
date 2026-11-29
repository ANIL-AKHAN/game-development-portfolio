using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;
using UnityEngine.UI;

namespace G03.Editor
{
    public static class G03ClarityChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static readonly List<SizeMetric> sizes=new List<SizeMetric>();
        private static void Check(bool valid,string name)
        {if(!valid)throw new Exception("Clarity: "+name);checks.Add(name);}
        private static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/ClarityReplayQA"));
        public static void Run(ModernApplication app)
        {
            checks.Clear();sizes.Clear();Directory.CreateDirectory(Output);
            var quality=ModernRenderQuality.Current;bool appEnabled=app.enabled;app.enabled=false;
            try
            {
                FitPolicy();PhysicalSizing(app);ActualTarget(app);PortraitLifetime(app);
                File.WriteAllText(Path.Combine(Output,"clarity-results.json"),JsonUtility.ToJson(new Report{
                    success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray(),sizes=sizes.ToArray(),
                    scope="Unity Play Mode: screen-projected Canvas sizing, bounded render budget, target lifetime, canonical portrait. Simulated Canvas scales are not observed Windows DPI behavior or physical phone performance."},true));
                Debug.Log("G03 clarity PASS: "+checks.Count);
            }
            finally{ModernRenderQuality.Current=quality;app.enabled=appEnabled;}
        }
        private static void FitPolicy()
        {
            foreach(var value in new[]{new Vector2(float.NaN,200),new Vector2(200,float.PositiveInfinity),Vector2.zero,new Vector2(-100,200)})
            {
                var size=ModernRenderQuality.Fit(value,ModernGraphicsQuality.High);
                Check(size.x>0&&size.y>0&&size.x<=1440&&size.y<=2160,"Invalid physical dimensions yield a finite bounded target / "+value);
            }
            foreach(var physical in new[]{new Vector2(390,540),new Vector2(540,780),new Vector2(720,1000),new Vector2(4000,8000)})
            {
                long previous=0;
                foreach(ModernGraphicsQuality quality in Enum.GetValues(typeof(ModernGraphicsQuality)))
                {
                    var fit=ModernRenderQuality.Fit(physical,quality);long pixels=(long)fit.x*fit.y;
                    int maxWidth=quality==ModernGraphicsQuality.High?1440:quality==ModernGraphicsQuality.Balanced?1080:720;
                    int maxHeight=quality==ModernGraphicsQuality.High?2160:quality==ModernGraphicsQuality.Balanced?1920:1280;
                    long budget=quality==ModernGraphicsQuality.High?2500000:quality==ModernGraphicsQuality.Balanced?1800000:900000;
                    Check(fit.x<=maxWidth&&fit.y<=maxHeight&&pixels<=budget,"Render target obeys strict per-axis and pixel budgets / "+physical+" / "+quality);
                    Check(Mathf.Abs(fit.x/(float)fit.y-physical.x/physical.y)<.025f,"Budget downscale preserves projected aspect / "+physical+" / "+quality);
                    Check(pixels>=previous,"Higher quality does not reduce the same field's pixel budget / "+physical+" / "+quality);previous=pixels;
                }
            }
            var a=ModernRenderQuality.Fit(new Vector2(500,800),ModernGraphicsQuality.High);
            var b=ModernRenderQuality.Fit(new Vector2(500.01f,800.01f),ModernGraphicsQuality.High);
            Check(a==b,"Subpixel layout noise does not churn render dimensions");
        }
        private static void PhysicalSizing(ModernApplication app)
        {
            app.SetFixture(new ModernMatch());var canvas=app.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();
            bool oldEnabled=scaler.enabled;float oldScale=canvas.scaleFactor;
            var rect=new GameObject("QA physical size surface",typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(canvas.transform,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(240,320);var corners=new Vector3[4];
            try
            {
                scaler.enabled=false;
                foreach(float scale in new[]{1f,1.25f,1.5f,2f})
                {
                    canvas.scaleFactor=scale;Canvas.ForceUpdateCanvases();
                    var physical=ModernRenderQuality.PhysicalSize(rect,canvas,corners);
                    Check(Mathf.Abs(physical.x-240*scale)<1&&Mathf.Abs(physical.y-320*scale)<1,"Actual projected UI rectangle tracks Canvas physical scale / "+scale);
                    var fit=ModernRenderQuality.Fit(physical,ModernGraphicsQuality.High);
                    sizes.Add(new SizeMetric{canvasScale=scale,physical=physical,target=fit});
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(rect.gameObject);canvas.scaleFactor=oldScale;scaler.enabled=oldEnabled;Canvas.ForceUpdateCanvases();}
        }
        private static void ActualTarget(ModernApplication app)
        {
            var match=new ModernMatch();match.StartFixture(new ScenarioFixture{Id="open-play",Seed=2,Weather=WeatherKind.Rain});app.SetFixture(match);
            Canvas.ForceUpdateCanvases();
            foreach(ModernGraphicsQuality quality in Enum.GetValues(typeof(ModernGraphicsQuality)))
            {
                ModernRenderQuality.Current=quality;app.Pitch.Prepare3D();var stadium=app.Pitch.Stadium;var texture=stadium.TargetTexture;
                Check(texture&&texture.IsCreated(),"Actual stadium creates its render target / "+quality);
                var physical=ModernRenderQuality.PhysicalSize(app.Pitch.rectTransform,app.Pitch.canvas,new Vector3[4]);var expected=ModernRenderQuality.Fit(physical,quality);
                Check(texture.width==expected.x&&texture.height==expected.y,"Actual stadium uses the physical sizing policy / "+quality);
                Check(texture.antiAliasing>=1&&texture.antiAliasing<=ModernRenderQuality.RequestedSamples,"Actual AA remains within supported sample request / "+quality);
                string snapshot=JsonUtility.ToJson(match.Capture());
                for(int i=0;i<4;i++)app.Pitch.Prepare3D();
                Check(ReferenceEquals(texture,stadium.TargetTexture)&&texture.IsCreated(),"Repeated rendering reuses an unchanged target / "+quality);
                Check(snapshot==JsonUtility.ToJson(match.Capture()),"Clarity rendering cannot change match decisions, result or reward / "+quality);
            }
        }
        private static void PortraitLifetime(ModernApplication app)
        {
            var match=new ModernMatch();match.Profile.shirtNumber=17;match.Profile.clubId=1;app.SetFixture(match);Canvas.ForceUpdateCanvases();
            var portraits=app.GetComponentsInChildren<ModernPortrait>();Check(portraits.Length>0,"Career has a canonical 3D portrait");
            var portrait=portraits[0];portrait.Prepare3D();var target=portrait.mainTexture as RenderTexture;
            Check(portrait.UsesCanonicalRig&&portrait.Actor.ShirtNumber==17,"Clarity portrait retains the real player and shirt identity");
            Check(target&&target.IsCreated(),"Portrait owns an actual created render target");
            for(int i=0;i<4;i++)portrait.Prepare3D();
            Check(ReferenceEquals(target,portrait.mainTexture),"Unchanged canonical portrait retains its cached target");
            portrait.gameObject.SetActive(false);
            Check(!target||!target.IsCreated(),"Disabling a portrait releases its GPU target immediately");
            portrait.gameObject.SetActive(true);Canvas.ForceUpdateCanvases();portrait.Prepare3D();
            var recreated=portrait.mainTexture as RenderTexture;
            Check(recreated&&recreated.IsCreated()&&!ReferenceEquals(target,recreated)&&portrait.UsesCanonicalRig,"Returning to the portrait rebuilds its target and canonical actor");
        }
        [Serializable]private sealed class SizeMetric{public float canvasScale;public Vector2 physical;public Vector2Int target;}
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,scope;public string[] checks;public SizeMetric[] sizes;}
    }
}
