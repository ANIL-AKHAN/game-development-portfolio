using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace G02.Tests
{
    public sealed partial class CentreViewTests
    {
        [UnityTest]
        public IEnumerator MainMatchSolutionFitsKeyboardAreaAndKeepsDraftAndBoardScroll()
        {
            Click("BOTLARLA DENE");
            yield return null;
            var puzzle = new Puzzle("keyboard", "Test", "BİR FİNCAN KAHVE VE TAZE EKMEK");
            var view = centre.GameView;
            view.AttachMatch(new MatchController(new[] { puzzle }, new RoundSession(puzzle, true)));
            yield return null;
            Click("Çöz");
            yield return null;
            const string draft = "Bir fincan kahve";
            view.GetComponentInChildren<InputField>().text = draft;

            // Simulate the usable area above the keyboard on the real centre-hosted canvas.
            view.enabled = false;
            var canvas = view.GetComponentInChildren<Canvas>();
            var safe = (RectTransform)canvas.transform.Find("Safe area");
            safe.anchorMin = safe.anchorMax = new Vector2(.5f, .5f);
            safe.anchoredPosition = Vector2.zero;
            safe.sizeDelta = new Vector2(480, 500);
            Canvas.ForceUpdateCanvases();
            typeof(SoloGameView).GetMethod("Refresh", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(view, null);
            Canvas.ForceUpdateCanvases();
            yield return null;

            Assert.That(safe.rect.size, Is.EqualTo(new Vector2(480, 500)));
            var input = view.GetComponentInChildren<InputField>();
            Assert.AreEqual(draft, input.text);
            Assert.AreEqual(draft, view.SolutionDraft);
            Assert.IsTrue(Button("Gönder").interactable);
            AssertWithinSolutionArea((RectTransform)input.transform, safe);
            AssertWithinSolutionArea((RectTransform)Button("Gönder").transform, safe);
            AssertWithinSolutionArea((RectTransform)Button("İptal").transform, safe);
            var ownership = canvas.GetComponentsInChildren<RectTransform>(true)
                .Single(rect => rect.name == "Letter ownership");
            var puzzleBoard = (RectTransform)ownership.parent;
            Assert.LessOrEqual(puzzleBoard.rect.height, 160f);
            Assert.AreEqual(puzzleBoard.rect.height > 130f, ownership.gameObject.activeSelf);
            if (ownership.gameObject.activeSelf)
                AssertWithinSolutionArea(ownership, safe);

            var scroll = view.GetComponentInChildren<ScrollRect>();
            Assert.Greater(scroll.content.rect.height, scroll.viewport.rect.height);
            float beforeScroll = scroll.content.anchoredPosition.y;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, scroll.viewport.TransformPoint(scroll.viewport.rect.center)),
                scrollDelta = new Vector2(0, -25)
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(scroll, hits[0].gameObject.GetComponentInParent<ScrollRect>());
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.scrollHandler);
            Assert.Greater(scroll.content.anchoredPosition.y, beforeScroll);

            Click("İptal");
            Assert.AreEqual(Phase.Decision, centre.Match.Session.State);
            view.enabled = true;
        }

        private static void AssertWithinSolutionArea(RectTransform control, RectTransform safe)
        {
            var corners = new Vector3[4];
            control.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Vector3 local = safe.InverseTransformPoint(corner);
                Assert.That(local.x, Is.InRange(safe.rect.xMin - .02f, safe.rect.xMax + .02f), control.name);
                Assert.That(local.y, Is.InRange(safe.rect.yMin - .02f, safe.rect.yMax + .02f), control.name);
            }
        }
    }
}
