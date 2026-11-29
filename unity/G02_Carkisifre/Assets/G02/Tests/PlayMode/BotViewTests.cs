using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace G02.Tests
{
    public sealed class BotViewTests
    {
        private GameObject root;private BotGameView view;private long sequence;
        private RoundSession Round {get{return Field<RoundSession>("round");}}
        private T Field<T>(string name){return (T)typeof(SoloGameView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);}
        private void Refresh(){typeof(SoloGameView).GetMethod("Refresh",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);}
        private Button Button(string name){return root.GetComponentsInChildren<Button>().Single(b=>b.name==name);}
        private void Click(string name){var b=Button(name);Assert.IsTrue(b.interactable,name);Canvas.ForceUpdateCanvases();var r=(RectTransform)b.transform;
            var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center))};
            var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.IsNotEmpty(hits);Assert.AreEqual(b,hits[0].gameObject.GetComponentInParent<Button>());
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
        }
        private bool Apply(MatchAction action,string text=null)
        {int actor=Round.CurrentPlayer;return view.Controller.Apply(new MatchCommand{Actor=actor,Round=Round.RoundId,Turn=Round.TurnId,Sequence=++sequence,Action=action,Text=text});}
        [UnitySetUp] public IEnumerator SetUp(){root=new GameObject("Bot Test");view=root.AddComponent<BotGameView>();view.BotDelay=100;yield return null;yield return null;Canvas.ForceUpdateCanvases();}
        [UnityTearDown] public IEnumerator TearDown(){UnityEngine.Object.Destroy(root);yield return null;}

        [UnityTest] public IEnumerator BotSeatsUseThreeSeparatePodiums()
        {
            Assert.IsTrue(Round.IsCompetitive);Assert.AreEqual(3,root.GetComponentsInChildren<StudioPanel>().Count(p=>p.name.StartsWith("Player ")));
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("ADA")&&t.text.Contains("BOT")));
            Assert.IsFalse(root.GetComponentsInChildren<Text>().Any(t=>t.text=="CAN"));
            yield return null;
        }
        [UnityTest] public IEnumerator HumanCannotActDuringBotTurn()
        {
            Click("Pas");yield return null;Assert.AreEqual(1,Round.CurrentPlayer);Assert.IsFalse(Button("Çarkı çevir").interactable);
            Button("Çarkı çevir").onClick.Invoke();Button("Çöz").onClick.Invoke();
            Assert.AreEqual(Phase.Decision,Round.State);Assert.AreEqual(1,Round.CurrentPlayer);
        }
        [UnityTest] public IEnumerator BotsAutomaticallyCompleteHumanAdaEfeHumanCycle()
        {
            var session=new RoundSession(new Puzzle("cycle","Test","BAR"),true,()=>8);
            view.AttachMatch(new MatchController(PuzzlePack.Create(),session));view.BotDelay=.02f;Refresh();yield return null;
            int first=session.TurnId;Click("Pas");Assert.AreEqual(1,session.CurrentPlayer);
            float deadline=Time.realtimeSinceStartup+6;while(session.CurrentPlayer!=0&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.AreEqual(0,session.CurrentPlayer);Assert.GreaterOrEqual(session.TurnId,first+3);Assert.AreEqual(Phase.Decision,session.State);
            Assert.IsTrue(Button("Çarkı çevir").interactable);Debug.Log("G02_BOT_CYCLE_OK HUMAN_ADA_EFE_HUMAN");
        }
        [UnityTest] public IEnumerator ThreeRoundMatchResultAndRestartAreAvailable()
        {
            for(int i=0;i<3;i++){
                Assert.AreEqual(i,Round.CurrentPlayer);Assert.IsTrue(Apply(MatchAction.OpenSolution));Assert.IsTrue(Apply(MatchAction.Submit,Round.Puzzle.Answer));Refresh();yield return null;
                if(i<2){Click("Yeni tur");yield return null;}
            }
            Assert.IsTrue(Round.MatchComplete);Assert.IsNotNull(Button("Yeniden yarış"));Click("Yeniden yarış");yield return null;
            Assert.AreEqual(1,Round.RoundNumber);Assert.AreEqual(0,Round.CurrentPlayer);Assert.AreEqual(0,Round.PlayerBank(1));
        }
        [UnityTest] public IEnumerator BotDemoRendersBothPortraitSizes()
        {
            yield return Capture(480,900,"bots-match");yield return Capture(480,720,"bots-match-compact");
        }
        private IEnumerator WaitForClickable(string name)
        {
            float deadline=Time.realtimeSinceStartup+4;
            while(Time.realtimeSinceStartup<deadline){
                yield return null;Canvas.ForceUpdateCanvases();
                var button=root.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name&&b.interactable);
                if(button==null)continue;
                var rect=(RectTransform)button.transform;
                var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};
                var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                if(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button)yield break;
            }
            Assert.Fail("UI did not become clickable: "+name);
        }
        [UnityTest] public IEnumerator HumanLetterSolutionAndNextRoundWorkThroughUi()
        {
            var session=new RoundSession(new Puzzle("human-flow","Test","BAR"),true,()=>0);
            view.AttachMatch(new MatchController(PuzzlePack.Create(),session));Refresh();
            yield return WaitForClickable("Çarkı çevir");Click("Çarkı çevir");
            Assert.AreEqual(Phase.Spinning,session.State);Assert.IsFalse(Button("Çarkı çevir").interactable);
            yield return WaitForClickable("B");Click("B");yield return null;
            Assert.AreEqual("B__",session.Board);Assert.AreEqual(100,session.PlayerPoints(0));Assert.AreEqual(0,session.CurrentPlayer);
            yield return WaitForClickable("Çarkı çevir");Click("Çarkı çevir");yield return WaitForClickable("R");
            Assert.IsFalse(Button("B ✓").interactable);Click("R");yield return null;
            Assert.AreEqual("B_R",session.Board);Assert.AreEqual(200,session.PlayerPoints(0));
            Click("Çöz");yield return null;Assert.IsFalse(Button("Gönder").interactable);
            var input=root.GetComponentInChildren<InputField>();input.text="  ";Assert.IsFalse(Button("Gönder").interactable);
            input.text="bar";Assert.AreEqual("B_R",session.Board);Click("Gönder");yield return null;
            Assert.IsTrue(session.Won);Assert.AreEqual(Phase.Result,session.State);Assert.AreEqual(200,session.PlayerBank(0));Assert.AreEqual("BAR",session.Board);
            Guid before=session.RoundId;Click("Yeni tur");yield return null;
            Assert.AreNotEqual(before,session.RoundId);Assert.AreEqual(2,session.RoundNumber);Assert.AreEqual(1,session.CurrentPlayer);
            Assert.AreEqual(200,session.PlayerBank(0));Assert.AreEqual(0,session.PlayerPoints(0));Assert.IsFalse(session.WasGuessed('B'));
            Assert.IsFalse(Button("Çarkı çevir").interactable);Debug.Log("G02_HUMAN_UI_FLOW_OK LETTER_SOLUTION_NEXT_ROUND");
        }
        [UnityTest] public IEnumerator CancelAndWrongSolutionKeepScoresAndPassTurn()
        {
            Click("Çöz");yield return null;Assert.IsTrue(Round.Message.Contains("sıra değişir"));
            var input=root.GetComponentInChildren<InputField>();input.text="yanlış";Click("İptal");yield return null;
            Assert.AreEqual(Phase.Decision,Round.State);Assert.AreEqual(0,Round.CurrentPlayer);
            Click("Çöz");yield return null;Assert.AreEqual("yanlış",root.GetComponentInChildren<InputField>().text);
            Click("Gönder");yield return null;
            Assert.AreEqual(1,Round.CurrentPlayer);Assert.AreEqual(Phase.Decision,Round.State);Assert.AreEqual(0,Round.PlayerBank(0));
            Assert.IsFalse(Button("Çarkı çevir").interactable);Assert.IsFalse(Button("Çöz").interactable);
        }
        private IEnumerator Capture(int width,int height,string name)
        {
            view.enabled=false;var camera=Camera.main;var canvas=root.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();scaler.enabled=false;
            var target=new RenderTexture(width,height,24){antiAliasing=4};target.Create();camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;canvas.scaleFactor=1;
            var safe=Field<RectTransform>("safeRoot");safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;
            Canvas.ForceUpdateCanvases();yield return null;Refresh();Canvas.ForceUpdateCanvases();yield return null;
            var corners=new Vector3[4];safe.GetWorldCorners(corners);
            foreach(var b in root.GetComponentsInChildren<Button>()){var bc=new Vector3[4];((RectTransform)b.transform).GetWorldCorners(bc);Assert.GreaterOrEqual(bc[0].y,corners[0].y-.02f);Assert.LessOrEqual(bc[2].y,corners[2].y+.02f);}
            camera.Render();var prior=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Tests/results/"+name+".png"),image.EncodeToPNG());
            RenderTexture.active=prior;camera.targetTexture=null;target.Release();UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(image);
        }
    }
}
