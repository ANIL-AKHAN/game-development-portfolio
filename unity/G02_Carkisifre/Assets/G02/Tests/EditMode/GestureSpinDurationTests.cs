using System;
using NUnit.Framework;

namespace G02.Tests
{
    public sealed class GestureSpinDurationTests
    {
        private static MatchController Create()
        {
            var puzzle = new Puzzle("gesture-duration", "Test", "BAR");
            return new MatchController(new[] { puzzle }, new RoundSession(puzzle, true, () => 0));
        }

        [TestCase(1.5f)]
        [TestCase(5.5f)]
        public void CustomSpinDurationControlsProgressAndSurvivesSaveRestore(float duration)
        {
            var match = Create();
            Assert.IsTrue(match.HumanSpin(duration));
            match.Advance(duration * .4f);
            Assert.AreEqual(.4f, match.SpinProgress, .001f);
            int token = match.Session.PendingSpinToken;
            match.SetPaused(true);
            match.Advance(10f);
            Assert.AreEqual(.4f, match.SpinProgress, .001f);
            Assert.IsFalse(match.HumanSpin(2f));

            var restored = MatchController.Restore(match.Capture());
            Assert.AreEqual(duration, restored.SpinDuration);
            Assert.AreEqual(.4f, restored.SpinProgress, .001f);
            Assert.AreEqual(token, restored.Session.PendingSpinToken);
            restored.Advance(duration * .59f);
            Assert.AreEqual(Phase.Spinning, restored.Session.State);
            restored.Advance(duration * .02f);
            Assert.AreEqual(Phase.Consonant, restored.Session.State);
            Assert.IsFalse(restored.HumanSpin(3f));
            Assert.IsTrue(restored.Human(MatchAction.Guess, 'B'));
            Assert.IsTrue(restored.Human(MatchAction.Spin));
            Assert.AreEqual(GamePacing.SpinSeconds, restored.SpinDuration);
        }

        [Test]
        public void LegacySaveWithoutDurationUsesOriginalSpinTime()
        {
            var match = Create();
            Assert.IsTrue(match.Human(MatchAction.Spin));
            match.Advance(.6f);
            var save = match.Capture();
            save.spinDuration = 0f;
            var restored = MatchController.Restore(save);
            Assert.AreEqual(GamePacing.SpinSeconds, restored.SpinDuration);
            Assert.AreEqual(.25f, restored.SpinProgress, .001f);
            restored.Advance(1.79f);
            Assert.AreEqual(Phase.Spinning, restored.Session.State);
            restored.Advance(.02f);
            Assert.AreEqual(Phase.Consonant, restored.Session.State);
        }

        [TestCase(1.49f)]
        [TestCase(5.51f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidDurationCannotStartSpinOrRestore(float duration)
        {
            var match = Create();
            Assert.IsFalse(match.HumanSpin(duration));
            Assert.AreEqual(Phase.Decision, match.Session.State);
            var save = match.Capture();
            save.spinDuration = duration;
            Assert.Throws<ArgumentException>(() => MatchController.Restore(save));
        }
    }
}
