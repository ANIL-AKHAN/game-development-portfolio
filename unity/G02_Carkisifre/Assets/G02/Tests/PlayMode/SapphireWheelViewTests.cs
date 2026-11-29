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
        public IEnumerator SapphirePointerLandingMatchesEverySliceAndItsAwardOrBankruptcy()
        {
            Click("BOTLARLA DENE");
            yield return null;
            centre.GameView.BotDelay = 100f;
            for (int slice = 0; slice < Wheel.Count; slice++)
            {
                var results = new Queue<int>(new[] { 6, slice });
                var puzzle = new Puzzle("sapphire-mapping-" + slice, "Test", "BABA ROTA");
                var match = new MatchController(new[] { puzzle }, new RoundSession(puzzle, true, results.Dequeue));
                Assert.IsTrue(match.Human(MatchAction.Spin));
                match.Advance(match.SpinDuration + .01f);
                Assert.IsTrue(match.Human(MatchAction.Guess, 'B'));
                Assert.AreEqual(1000, match.Session.PlayerPoints(0));
                centre.GameView.AttachMatch(match);
                yield return null;
                yield return null;

                var input = root.GetComponentInChildren<WheelSpinInput>();
                var pointer = BeginWheelPress(input, Vector2.zero);
                ExecuteEvents.Execute(input.gameObject, pointer, ExecuteEvents.pointerUpHandler);
                Assert.AreEqual(Phase.Spinning, match.Session.State);
                Assert.AreEqual(GamePacing.SpinSeconds, match.SpinDuration, .001f);
                match.Advance(match.SpinDuration + .01f);
                yield return null;
                yield return null;

                Assert.AreEqual(slice, match.Session.Slice);
                Assert.AreEqual(Wheel.IsBankrupt(slice) ? Phase.Decision : Phase.Consonant, match.Session.State);
                Assert.AreEqual(Wheel.IsBankrupt(slice) ? 1 : 0, match.Session.CurrentPlayer);
                if (Wheel.IsBankrupt(slice)) Assert.AreEqual(0, match.Session.PlayerPoints(0));
                else
                {
                    Assert.IsTrue(match.Human(MatchAction.Guess, 'R'));
                    Assert.AreEqual(1000 + Wheel.Value(slice), match.Session.PlayerPoints(0));
                    yield return null;
                    yield return null;
                }
                Assert.AreEqual(0, match.Session.PlayerBank(0));
                var disk = centre.GameView.GetComponentsInChildren<WheelGraphic>().Single();
                Assert.AreEqual(0f, Mathf.DeltaAngle(Wheel.CenterAngle(slice), disk.transform.localEulerAngles.z), .01f);
                AssertHorizontalWheelLabels(disk.transform);
                var landedLabel = disk.GetComponentsInChildren<Text>().Single(label => label.name == "Wheel label " + slice);
                Vector3 labelCenter = landedLabel.rectTransform.TransformPoint(landedLabel.rectTransform.rect.center);
                Vector3 diskCenter = disk.rectTransform.TransformPoint(disk.rectTransform.rect.center);
                Assert.AreEqual(diskCenter.x, labelCenter.x, .01f);
                Assert.Greater(labelCenter.y, diskCenter.y);
                Assert.AreEqual(Wheel.Label(slice), landedLabel.text);
                AssertFixedSapphireLayers(centre.GameView.transform);
                if (slice == 7) yield return CaptureStudio("g02-sapphire-bankrupt-landing", 480, 900);
                if (slice == 11) yield return CaptureStudio("g02-sapphire-750-landing", 480, 900);
            }
        }
    }
}
