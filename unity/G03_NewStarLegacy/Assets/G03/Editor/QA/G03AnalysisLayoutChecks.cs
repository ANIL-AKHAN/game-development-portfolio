using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Editor
{
    public static class G03AnalysisLayoutChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static void Check(bool value,string name)
        {if(!value)throw new Exception("Analysis compact layout: "+name);checks.Add(name);}
        public static List<string> Run(ModernApplication app)
        {
            checks.Clear();var match=LongestLegalObservation();app.SetFixture(match);
            Check(match.LastPositionAnalysis!=null&&match.LastPositionAnalysis.resolved,"Compact evidence uses a legal resolved decision rather than invented analysis text");
            foreach(bool enlarged in new[]{false,true})
            {
                app.OpenPositionAnalysis();var original=new Dictionary<Text,int>();
                var canvas=app.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();var camera=Camera.main;
                var compactTarget=new RenderTexture(360,640,24,RenderTextureFormat.ARGB32);
                var oldTarget=camera.targetTexture;var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;
                float oldPlane=canvas.planeDistance,oldScale=canvas.scaleFactor;bool oldScaler=scaler.enabled;
                try
                {
                    compactTarget.Create();camera.targetTexture=compactTarget;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
                    scaler.enabled=false;canvas.scaleFactor=Mathf.Sqrt(360f/430*640f/860);
                    if(enlarged)foreach(var text in app.GetComponentsInChildren<Text>())
                    {original[text]=text.fontSize;text.fontSize=Mathf.CeilToInt(text.fontSize*1.3f);}
                    Canvas.ForceUpdateCanvases();
                    string suffix=enlarged?"text130":"text100";
                    G03ClubChecks.Capture(app,"analysis-compact-"+suffix+"-360x640",360,640,false,Check);
                    var scroll=app.GetComponentInChildren<ScrollRect>();
                    Check(scroll&&scroll.viewport&&scroll.content,"Compact analysis has an actual bounded notes scroller / "+suffix);
                    scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();
                    var texts=scroll.content.GetComponentsInChildren<Text>();Text outcome=null;
                    foreach(var text in texts)if(text.text==app.DisplayedPositionAnalysis.outcome)outcome=text;
                    Check(outcome!=null,"Scroller contains the real recorded outcome / "+suffix);
                    var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,outcome.rectTransform);
                    Check(bounds.min.y>=scroll.viewport.rect.yMin-1&&bounds.max.y<=scroll.viewport.rect.yMax+1,"Scrolling to the bottom exposes the entire real outcome / "+suffix);
                    G03ClubChecks.Capture(app,"analysis-compact-bottom-"+suffix+"-360x640",360,640,false,Check);
                    var back=G03ClubChecks.Find(app,"GERİ DÖN");camera.Render();
                    var rect=(RectTransform)back.transform;var evt=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center))};
                    var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(evt,hits);
                    Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==back,"Compact footer is not covered by scrolling notes / "+suffix);
                    string before=JsonUtility.ToJson(match.Capture());G03ClubChecks.Click(app,"GERİ DÖN");
                    Check(match.Phase==ModernPhase.Summary&&before==JsonUtility.ToJson(match.Capture()),"Visible footer receives actual raycast and returns without changing career / "+suffix);
                }
                finally
                {
                    foreach(var pair in original)if(pair.Key)pair.Key.fontSize=pair.Value;
                    camera.targetTexture=oldTarget;canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldPlane;canvas.scaleFactor=oldScale;scaler.enabled=oldScaler;
                    compactTarget.Release();UnityEngine.Object.DestroyImmediate(compactTarget);
                    Canvas.ForceUpdateCanvases();
                }
            }
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/ClarityReplayQA/analysis-layout-results.json")),JsonUtility.ToJson(new Report{
                success=true,checks=checks.ToArray(),timestampUtc=DateTime.UtcNow.ToString("o"),scope="Real resolved decision; actual uGUI 360x640 bounds, 100/130% text, scroll reachability and footer raycast. Not physical phone or OS font/DPI acceptance."},true));
            return new List<string>(checks);
        }
        private static ModernMatch LongestLegalObservation()
        {
            ModernMatch best=null;int length=-1;
            foreach(string id in new[]{"open-play","split-pass","wall-one-two","narrow-angle","free-kick","keeper-rush"})
            {
                var m=new ModernMatch();if(!m.StartFixture(new ScenarioFixture{Id=id,Seed=7,Weather=WeatherKind.Rain}))throw new Exception("Missing QA scenario "+id);
                m.Advance(1.6);if(!m.FirstTouch(0))throw new Exception("Legal first touch rejected "+id);m.Advance(.16);
                double target=m.BallX+(m.Defender1X-m.BallX)*(m.AimDepth-m.BallZ)/Math.Max(.1,m.Defender1Z-m.BallZ);
                double pullY=.22,pullX=(m.BallX-target)*pullY*(1-m.BallZ)/(1.35*Math.Max(.1,m.AimDepth-m.BallZ));
                if(!m.Fire(pullX,pullY)||!m.Strike(.1,.25))throw new Exception("Legal decision rejected "+id);
                for(int i=0;i<2400&&m.Phase!=ModernPhase.Result;i++)m.Advance(ModernMatch.Step);
                var a=m.LastPositionAnalysis;if(a==null||!a.resolved)throw new Exception("Analysis did not resolve "+id);
                int candidate=a.PassObservation.Length+a.Recommendation.Length+a.outcome.Length;
                m.Next();if(m.Phase!=ModernPhase.Summary)throw new Exception("Single-opportunity summary missing "+id);
                if(candidate>length){best=m;length=candidate;}
            }
            return best;
        }
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,scope;public string[] checks;}
    }
}
