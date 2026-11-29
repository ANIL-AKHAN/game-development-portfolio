using System.Collections;
using System.Collections.Generic;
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
        public IEnumerator CentreWheelCancelsShortReleaseOutsideAndAcceptsOneOwnedDrag()
        {
            Click("BOTLARLA DENE");
            yield return null;
            var puzzle = new Puzzle("wheel-input", "Test", "BAR");
            var match = new MatchController(new[] { puzzle }, new RoundSession(puzzle, true, () => 0));
            centre.GameView.AttachMatch(match);
            yield return null;

            yield return CaptureStudio("g02-metal-wheel-compact", 480, 720);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var visibleText = centre.GameView.GetComponentsInChildren<Text>();
            var wheelLabels = visibleText.Where(label => label.transform.parent.name == "Wheel disc").ToArray();
            Assert.That(wheelLabels, Has.Length.EqualTo(Wheel.Count));
            foreach (Text label in wheelLabels)
                Assert.Greater(label.cachedTextGenerator.vertexCount, 0, $"Wheel label clipped: {label.text}");
            var placeholder = visibleText.Single(label => label.transform.parent.name == "Match Logo");
            Assert.AreEqual("LOGO ALANI", placeholder.text);
            Assert.Greater(placeholder.cachedTextGenerator.vertexCount, 0);

            Assert.IsFalse(root.GetComponentsInChildren<Button>().Any(button => button.name == "Çarkı çevir"));
            var wheel = root.GetComponentInChildren<WheelSpinInput>();
            var rect = (RectTransform)wheel.transform;
            var edgePress = BeginWheelPress(wheel, new Vector2(rect.rect.width * .49f, 0));
            edgePress.position = WheelScreenPoint(wheel, new Vector2(rect.rect.width * .51f, 0));
            ExecuteEvents.Execute(edgePress.pointerPress, edgePress, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(Phase.Decision, match.Session.State, "Short release outside the wheel cancels.");

            var drag = BeginWheelPress(wheel, Vector2.zero);
            var otherPointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                pointerId = drag.pointerId + 1,
                position = drag.position
            };
            ExecuteEvents.Execute(drag.pointerPress, otherPointer, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(Phase.Decision, match.Session.State, "Another finger cannot release the press.");

            drag.position = WheelScreenPoint(wheel, new Vector2(rect.rect.width * .62f, 0));
            drag.dragging = true;
            ExecuteEvents.Execute(drag.pointerPress, drag, ExecuteEvents.beginDragHandler);
            ExecuteEvents.Execute(drag.pointerPress, drag, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(drag.pointerPress, drag, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(Phase.Spinning, match.Session.State);
            int token = match.Session.PendingSpinToken;
            ExecuteEvents.Execute(drag.pointerPress, drag, ExecuteEvents.endDragHandler);
            ExecuteEvents.Execute(drag.pointerPress, drag, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(token, match.Session.PendingSpinToken);

            yield return null;
            Assert.IsFalse(root.GetComponentInChildren<WheelSpinInput>().interactable);
            match.Advance(GamePacing.SpinSeconds);
            Assert.AreEqual(Phase.Consonant, match.Session.State);
            Assert.IsTrue(match.Human(MatchAction.Guess, 'B'));
            yield return null;
            yield return null;
            Click("Pas");
            yield return null;
            Assert.AreEqual(1, match.Session.CurrentPlayer);
            Assert.IsFalse(root.GetComponentInChildren<WheelSpinInput>().interactable);
        }

        private static PointerEventData BeginWheelPress(WheelSpinInput wheel, Vector2 offsetFromCenter)
        {
            Assert.IsNotNull(wheel);
            Assert.IsTrue(wheel.interactable);
            Canvas.ForceUpdateCanvases();
            Vector2 point = WheelScreenPoint(wheel, offsetFromCenter);
            var pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                pointerId = 1,
                position = point,
                pressPosition = point
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(wheel, hits[0].gameObject.GetComponentInParent<WheelSpinInput>());
            pointer.pointerCurrentRaycast = pointer.pointerPressRaycast = hits[0];
            pointer.pointerPress = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            Assert.AreSame(wheel.gameObject, pointer.pointerPress);
            return pointer;
        }

        private static Vector2 WheelScreenPoint(WheelSpinInput wheel, Vector2 offsetFromCenter)
        {
            var rect = (RectTransform)wheel.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center + offsetFromCenter));
        }
    }
}
