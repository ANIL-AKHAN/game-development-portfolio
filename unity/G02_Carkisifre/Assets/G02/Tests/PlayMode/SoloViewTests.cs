using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace G02.Tests
{
    public sealed class SoloViewTests
    {
        private GameObject root;
        private SoloGameView view;
        private RoundSession Round { get { return (RoundSession)typeof(SoloGameView).GetField("round", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(view); } }
        private T Field<T>(string name) { return (T)typeof(SoloGameView).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(view); }
        private Button FindButton(string name)
        {
            return root.GetComponentsInChildren<Button>().Single(b => b.gameObject.name == name);
        }
        private void Click(string name)
        {
            var button = FindButton(name); Assert.IsTrue(button.interactable, name);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current) {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            if(hits.Count==0)Debug.Log("G02_HIT_MISS "+name+" position="+pointer.position+" screen="+Screen.width+"x"+Screen.height+" safe="+Field<RectTransform>("safeRoot").rect+" button="+rect.rect+" actions="+Field<RectTransform>("actions").rect+" phase="+Round.State);
            Assert.IsNotEmpty(hits, "Hit test: " + name);
            Assert.AreEqual(button, hits[0].gameObject.GetComponentInParent<Button>(), "Topmost hit: " + name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            root = new GameObject("Test G02"); view = root.AddComponent<SoloGameView>();
            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            Assert.IsNotNull(Camera.main, "Oyun kamerası");
            var wheel = root.GetComponentInChildren<WheelGraphic>();
            Assert.IsNotNull(wheel);
            Assert.IsNotNull(wheel.GetComponent<CanvasRenderer>(), "Çarkın CanvasRenderer bileşeni");
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        { UnityEngine.Object.Destroy(root); yield return null; }

        [UnityTest]
        public IEnumerator SolveTextDoesNotRevealBoardAndWinRetryWorks()
        {
            string before = Round.Board; Click("Çöz"); yield return null;
            InputField input = root.GetComponentInChildren<InputField>(); Assert.IsNotNull(input);
            input.text = "T"; Assert.AreEqual(before, Round.Board); Assert.AreEqual(3, Round.Lives);
            Assert.IsFalse(Round.Guess('T')); input.text = "bir fincan kahve";
            Click("Gönder"); yield return null;
            Assert.IsTrue(Round.Won); Assert.AreEqual(Phase.Result, Round.State);
            Guid id = Round.RoundId; Click("Yeni tur"); yield return null;
            Assert.AreNotEqual(id, Round.RoundId); Assert.AreEqual(3, Round.Lives);
            Assert.AreEqual(Phase.Decision, Round.State);
        }

        [UnityTest]
        public IEnumerator ThreeWrongSolutionsEndAndNewRoundRecovers()
        {
            for (int i = 0; i < 3; i++) {
                Click("Çöz"); yield return null;
                root.GetComponentInChildren<InputField>().text = "yanlış";
                Click("Gönder"); yield return null;
            }
            Assert.AreEqual(Phase.Result, Round.State); Assert.IsFalse(Round.Won);
            Assert.AreEqual(0, Round.Lives); Click("Yeni tur"); yield return null;
            Assert.AreEqual(3, Round.Lives);
        }

        private sealed class FixedRandom : System.Random
        {
            // The first ticket for the 200-point sector in the weighted wheel.
            public override int Next(int maxValue) { return 2; }
        }

        private IEnumerator WaitForButton(string name)
        {
            // A model transition can precede the Canvas rebuild in the same frame.
            // Wait for the real hit target, instead of depending on a fixed wall-clock delay.
            float deadline=Time.realtimeSinceStartup+GamePacing.SpinSeconds+3;
            while(Time.realtimeSinceStartup<deadline) {
                yield return null;Canvas.ForceUpdateCanvases();
                var button=root.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name&&b.interactable);
                if(button==null)continue;
                var rect=(RectTransform)button.transform;
                var data=new PointerEventData(EventSystem.current) {
                    position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))
                };
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                if(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button)yield break;
            }
            Assert.Fail("UI did not become clickable: "+name);
        }

        private IEnumerator CaptureStudio(string name,int width=480,int height=900)
        {
            // Render actual uGUI geometry into an off-screen camera, including in batch mode.
            Canvas canvas = root.GetComponentInChildren<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            Camera camera = Camera.main;
            var oldMode = canvas.renderMode; var oldTexture = camera.targetTexture;
            var safe = Field<RectTransform>("safeRoot");
            Vector2 min = safe.anchorMin, max = safe.anchorMax;
            var texture = new RenderTexture(width,height,24);
            texture.antiAliasing = 4;
            texture.Create(); view.enabled = false; scaler.enabled = false;
            camera.targetTexture = texture; canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera; canvas.planeDistance = 1; canvas.scaleFactor = 1;
            safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases(); yield return null;
            typeof(SoloGameView).GetMethod("Refresh",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(view,null);
            Canvas.ForceUpdateCanvases(); yield return null;
            camera.Render();
            RenderTexture previous = RenderTexture.active; RenderTexture.active = texture;
            foreach(var button in root.GetComponentsInChildren<Button>()) {
                var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
                var safeCorners=new Vector3[4];safe.GetWorldCorners(safeCorners);
                Assert.GreaterOrEqual(corners[0].y,safeCorners[0].y-.02f,"Offscreen button "+button.name);
                Assert.LessOrEqual(corners[2].y,safeCorners[2].y+.02f,"Offscreen button "+button.name);
            }
            var viewport=Field<RectTransform>("boardViewport");var boardCorners=new Vector3[4];viewport.GetWorldCorners(boardCorners);
            foreach(var cell in root.GetComponentsInChildren<StudioPanel>().Where(p=>p.name.StartsWith("Cell "))) {
                var corners=new Vector3[4];cell.rectTransform.GetWorldCorners(corners);
                Assert.GreaterOrEqual(corners[0].y,boardCorners[0].y-.02f,"Clipped board cell "+cell.name);
                Assert.LessOrEqual(corners[2].y,boardCorners[2].y+.02f,"Clipped board cell "+cell.name);
            }
            var output = new Texture2D(width,height,TextureFormat.RGB24,false);
            output.ReadPixels(new Rect(0,0,width,height),0,0); output.Apply();
            string dir = System.IO.Path.Combine(Application.dataPath,"../Tests/results");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+".png"),output.EncodeToPNG());
            RenderTexture.active=previous; camera.targetTexture=oldTexture;canvas.renderMode=oldMode;
            scaler.enabled=true;safe.anchorMin=min;safe.anchorMax=max;view.enabled=true;
            UnityEngine.Object.Destroy(output);texture.Release();UnityEngine.Object.Destroy(texture);
            Canvas.ForceUpdateCanvases();yield return null;
            typeof(SoloGameView).GetMethod("Refresh",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(view,null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FullRoundLettersVowelSolutionAwardAndNextPuzzle()
        {
            typeof(SoloGameView).GetField("random", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(view, new FixedRandom());
            Guid id = Round.RoundId;
            Click("Çarkı çevir"); yield return WaitForButton("K");
            Click("K"); yield return null;
            Assert.AreEqual(200, Round.Points); Assert.IsTrue(Round.WasGuessed('K'));
            Click("Çarkı çevir"); yield return WaitForButton("F");
            Click("F"); yield return null;
            Assert.AreEqual(400, Round.Points);
            Click("Sesli al · 250"); yield return null;
            Assert.AreEqual(150, Round.Points); Click("A"); yield return null;
            Assert.IsTrue(Round.WasGuessed('A')); Assert.AreEqual(3, Round.Lives);
            string beforeTyping = Round.Board;
            Click("Çöz"); yield return null;
            var input = root.GetComponentInChildren<InputField>();
            input.text = "T"; Assert.AreEqual(beforeTyping, Round.Board);
            input.text = "bir fincan kahve";
            Click("Gönder"); yield return null;
            Assert.IsTrue(Round.Won); Assert.AreEqual(Phase.Result, Round.State);
            Assert.AreEqual(150, Round.Award); Assert.AreEqual(150, Round.Bank);
            Assert.IsFalse(Round.Submit("bir fincan kahve")); Assert.AreEqual(150, Round.Bank);
            Button next = FindButton("Yeni tur");
            Click("Yeni tur");
            // Repeat the stale UI event before deferred destruction: it must not skip content.
            ExecuteEvents.Execute(next.gameObject, new PointerEventData(EventSystem.current) {
                button = PointerEventData.InputButton.Left
            }, ExecuteEvents.pointerClickHandler);
            yield return null;
            Assert.AreEqual("g02-002", Round.Puzzle.Id); Assert.AreNotEqual(id, Round.RoundId);
            Assert.AreEqual(3, Round.Lives); Assert.AreEqual(0, Round.Points); Assert.AreEqual(150, Round.Bank);
            Assert.IsFalse(Round.WasGuessed('K')); Assert.IsFalse(Round.WasGuessed('A'));
            Assert.AreEqual(Phase.Decision, Round.State); Assert.IsTrue(FindButton("Çarkı çevir").interactable);
            Debug.Log("G02_FULL_ROUND_OK K=200 F=400 VOWEL=150 SOLVED_AWARD=150 NEXT=g02-002 BANK=150");
        }

        [UnityTest]
        public IEnumerator SpinSelectConsonantRejectDoubleTapAndBuyVowel()
        {
            typeof(SoloGameView).GetField("random", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(view, new FixedRandom());
            Click("Çarkı çevir"); Assert.AreEqual(Phase.Spinning, Round.State);
            Assert.IsFalse(FindButton("Çarkı çevir").interactable);
            yield return WaitForButton("K");
            Assert.AreEqual(Phase.Consonant, Round.State);
            Button k = FindButton("K"); k.onClick.Invoke(); k.onClick.Invoke();
            yield return null; Assert.AreEqual(200, Round.Points);
            Assert.AreEqual(3, Round.Lives); Assert.IsFalse(FindButton("Sesli al · 250").interactable);
            Click("Çarkı çevir"); yield return WaitForButton("F");
            Click("F"); yield return null; Assert.AreEqual(400, Round.Points);
            Click("Sesli al · 250"); yield return null;
            Assert.AreEqual(150, Round.Points); Assert.AreEqual(Phase.Vowel, Round.State);
            Assert.IsFalse(root.GetComponentsInChildren<Button>().Any(b => b.name == "K"));
            Click("A"); yield return null; Assert.AreEqual(Phase.Decision, Round.State);
        }

        [UnityTest]
        public IEnumerator StudioPortraitAndCompactLayoutsRender()
        {
            yield return CaptureStudio("r1-decision");
            yield return CaptureStudio("r1-decision-compact",480,720);
            int token=Round.Spin(1);Round.CompleteSpin(Round.RoundId,token);
            yield return CaptureStudio("r1-letter-selection");
            Round.Guess('K');token=Round.Spin(1);Round.CompleteSpin(Round.RoundId,token);
            Round.Guess('F');Round.BuyVowel();Round.Guess('A');Round.OpenSolution();
            yield return CaptureStudio("r1-solution");
            Round.Submit("bir fincan kahve");yield return CaptureStudio("r1-result");
        }

        [UnityTest]
        public IEnumerator StudioScoresHaveGlyphsAndAssetsAreAvailable()
        {
            Canvas.ForceUpdateCanvases();yield return null;
            Assert.IsNotNull(Resources.Load<Texture2D>("G02/studio-background"));
            Font font=Resources.Load<Font>("G02/NotoSans-Bold");Assert.IsNotNull(font);
            foreach(char c in "ÇĞİÖŞÜçğıöşü")Assert.IsTrue(font.HasCharacter(c),"Turkish glyph "+c);
            var scores=root.GetComponentsInChildren<Text>().Where(t=>t.text=="0").ToArray();
            Assert.AreEqual(2,scores.Length);
            foreach(var score in scores)Assert.Greater(score.cachedTextGenerator.vertexCount,0,"Score text is clipped");
            Assert.AreEqual(14,root.GetComponentsInChildren<StudioPanel>().Count(p=>p.name.StartsWith("Cell ")));
            Assert.AreEqual(12,root.GetComponentsInChildren<Text>().Count(t=>t.transform.parent.name=="Wheel disc"));
        }

        [UnityTest]
        public IEnumerator ActionsAndInputStayInsideCanvasInEditorViewport()
        {
            string resultDir = System.IO.Path.Combine(Application.dataPath, "../Tests/results");
            System.IO.Directory.CreateDirectory(resultDir);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(resultDir, "unity-decision.png"));
            yield return null; yield return null;
            Click("Çöz"); yield return null; Canvas.ForceUpdateCanvases();
            RectTransform safe = Field<RectTransform>("safeRoot");
            foreach (var button in root.GetComponentsInChildren<Button>()) {
                var corners = new Vector3[4]; ((RectTransform)button.transform).GetWorldCorners(corners);
                var safeCorners = new Vector3[4]; safe.GetWorldCorners(safeCorners);
                Assert.GreaterOrEqual(corners[0].y, safeCorners[0].y - 2);
                Assert.LessOrEqual(corners[2].y, safeCorners[2].y + 2);
            }
            Assert.IsNotNull(root.GetComponentInChildren<InputField>());
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(resultDir, "unity-solution.png"));
            yield return null; yield return null;
        }
    }
}
