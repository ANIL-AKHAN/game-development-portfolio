using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace G02.Tests
{
    public sealed partial class CentreViewTests
    {
        private static Vector2 GesturePoint(WheelSpinInput wheel, float angle)
        {
            var rect = (RectTransform)wheel.transform;
            var parent = (RectTransform)rect.parent;
            Vector2 center = parent.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            float radius = Mathf.Min(rect.rect.width, rect.rect.height) * .35f;
            Vector2 radial = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * radius;
            return RectTransformUtility.WorldToScreenPoint(null, parent.TransformPoint(center + radial));
        }

        private static void DragWheelTo(WheelSpinInput wheel, PointerEventData pointer, float angle)
        {
            pointer.position = GesturePoint(wheel, angle);
            pointer.dragging = true;
            ExecuteEvents.Execute(wheel.gameObject, pointer, ExecuteEvents.dragHandler);
        }

        private static PointerEventData BeginGesturePress(WheelSpinInput wheel)
        {
            var rect = (RectTransform)wheel.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, GesturePoint(wheel, 0f), null, out Vector2 local);
            return BeginWheelPress(wheel, local - rect.rect.center);
        }

        private IEnumerator StartGestureMatch()
        {
            if (centre.GameView == null)
            {
                Click("BOTLARLA DENE");
                yield return null;
            }
            var puzzle = new Puzzle("gesture-ui", "Test", "BAR");
            centre.GameView.BotDelay = 100f;
            centre.GameView.AttachMatch(new MatchController(new[] { puzzle }, new RoundSession(puzzle, true, () => 0)));
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        private IEnumerator TimedWheelDrag(WheelSpinInput wheel, float interval, float sign, bool hold)
        {
            var pointer = BeginGesturePress(wheel);
            for (int step = 1; step <= 4; step++)
            {
                yield return new WaitForSecondsRealtime(interval);
                DragWheelTo(wheel, pointer, sign * step * 30f);
            }
            if (hold) yield return new WaitForSecondsRealtime(.18f);
            ExecuteEvents.Execute(wheel.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(wheel.gameObject, pointer, ExecuteEvents.endDragHandler);
            ExecuteEvents.Execute(wheel.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        [UnityTest]
        public IEnumerator ReleaseVelocityTracksSpeedDirectionAndStationaryHoldExactlyOnce()
        {
            yield return StartGestureMatch();
            var wheel = root.GetComponentInChildren<WheelSpinInput>();
            int releases = 0;
            float releasedSpeed = 0;
            float preview = 0;
            wheel.ConfigureGesture(speed => { releasedSpeed = speed; releases++; }, delta => preview += delta, null);
            yield return TimedWheelDrag(wheel, .065f, 1f, false);
            float slow = releasedSpeed;
            Assert.Greater(slow, 0f);
            Assert.AreEqual(1, releases);
            Assert.AreEqual(120f, preview, .1f);

            preview = 0;
            yield return TimedWheelDrag(wheel, .015f, 1f, false);
            Assert.Greater(releasedSpeed, slow + 20f);
            Assert.AreEqual(2, releases);
            Assert.AreEqual(120f, preview, .1f);

            yield return TimedWheelDrag(wheel, .02f, -1f, false);
            Assert.Less(releasedSpeed, 0f);
            Assert.AreEqual(3, releases);
            yield return TimedWheelDrag(wheel, .02f, 1f, true);
            Assert.AreEqual(0f, releasedSpeed, .01f);
            Assert.AreEqual(4, releases);
            Assert.AreEqual(Phase.Decision, centre.Match.Session.State);
        }

        [UnityTest]
        public IEnumerator DragPreviewReversesAndPauseCancelsWithoutSpinning()
        {
            yield return StartGestureMatch();
            var wheel = root.GetComponentInChildren<WheelSpinInput>();
            var rect = (RectTransform)wheel.transform;
            float start = rect.localEulerAngles.z;
            var pointer = BeginGesturePress(wheel);
            DragWheelTo(wheel, pointer, 60f);
            Assert.AreEqual(60f, Mathf.DeltaAngle(start, rect.localEulerAngles.z), .1f);
            DragWheelTo(wheel, pointer, 20f);
            Assert.AreEqual(20f, Mathf.DeltaAngle(start, rect.localEulerAngles.z), .1f);
            ExecuteEvents.Execute(wheel.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.cancelHandler);
            Assert.AreEqual(0f, Mathf.DeltaAngle(start, rect.localEulerAngles.z), .1f);
            ExecuteEvents.Execute(wheel.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(Phase.Decision, centre.Match.Session.State);

            pointer = BeginGesturePress(wheel);
            DragWheelTo(wheel, pointer, -45f);
            Assert.AreEqual(-45f, Mathf.DeltaAngle(start, rect.localEulerAngles.z), .1f);
            Click("Duraklat");
            yield return null;
            ExecuteEvents.Execute(wheel.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            Assert.IsTrue(centre.Match.Paused);
            Assert.AreEqual(Phase.Decision, centre.Match.Session.State);
            Click("Devam et");
            yield return null;
            Assert.AreEqual(Phase.Decision, centre.Match.Session.State);
        }

        [UnityTest]
        public IEnumerator FasterHumanReleaseProducesLongerCoastWhileHoldUsesMinimum()
        {
            yield return StartGestureMatch();
            yield return TimedWheelDrag(root.GetComponentInChildren<WheelSpinInput>(), .065f, 1f, false);
            float slow = centre.Match.SpinDuration;
            Assert.AreEqual(Phase.Spinning, centre.Match.Session.State);
            Assert.Greater(slow, MatchController.MinimumSpinDuration);

            yield return StartGestureMatch();
            yield return TimedWheelDrag(root.GetComponentInChildren<WheelSpinInput>(), .015f, 1f, false);
            Assert.AreEqual(Phase.Spinning, centre.Match.Session.State);
            Assert.Greater(centre.Match.SpinDuration, slow);
            Assert.LessOrEqual(centre.Match.SpinDuration, MatchController.MaximumSpinDuration);
            yield return null;
            Assert.IsFalse(centre.GameView.GetComponentsInChildren<Transform>()
                .Any(child => child.name == "Spin arrow"));
            yield return CaptureStudio("g02-wheel-gesture-coast", 480, 900);

            yield return StartGestureMatch();
            yield return TimedWheelDrag(root.GetComponentInChildren<WheelSpinInput>(), .02f, -1f, true);
            Assert.AreEqual(Phase.Spinning, centre.Match.Session.State);
            Assert.AreEqual(MatchController.MinimumSpinDuration, centre.Match.SpinDuration);
            float travel = (float)typeof(SoloGameView).GetField("spinVisualTravel",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(centre.GameView);
            Assert.Less(travel, 0f, "A stationary hold preserves the final clockwise drag direction.");
        }
    }
}
