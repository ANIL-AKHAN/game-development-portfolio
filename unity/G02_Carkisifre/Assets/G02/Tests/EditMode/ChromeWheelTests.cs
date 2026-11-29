using System;
using System.Linq;
using NUnit.Framework;

namespace G02.Tests
{
    public sealed class ChromeWheelTests
    {
        [Test]
        public void AllSectorsCoverCircleAndBankruptSectorsHaveHalfWidth()
        {
            Assert.AreEqual(12, Wheel.Count);
            float end = 0;
            foreach (int index in Enumerable.Range(0, Wheel.Count).OrderBy(Wheel.StartAngle))
            {
                Assert.AreEqual(end, Wheel.StartAngle(index), .001f);
                float width = Wheel.SweepAngle(index);
                Assert.Greater(width, 0f);
                Assert.AreEqual(end + width * .5f, Wheel.CenterAngle(index), .001f);
                Assert.AreEqual(Wheel.SweepAngle(0) * (index == 7 || index == 8 ? .5f : 1f), width, .001f);
                Assert.AreEqual(index == 7 || index == 8, Wheel.IsBankrupt(index));
                end += width;
            }
            Assert.AreEqual(360f, end, .001f);
            Assert.AreEqual(180f, Math.Abs(Wheel.CenterAngle(7) - Wheel.CenterAngle(8)), .001f);
        }

        [Test]
        public void TwentyTwoTicketsMatchVisibleSectorWeights()
        {
            Assert.AreEqual(22, Wheel.TicketCount);
            var counts = new int[Wheel.Count];
            for (int ticket = 0; ticket < Wheel.TicketCount; ticket++)
            {
                int sector = Wheel.FromTicket(ticket);
                Assert.That(sector, Is.InRange(0, Wheel.Count - 1));
                float angle = (ticket + .5f) * (360f / Wheel.TicketCount);
                Assert.That(angle, Is.InRange(Wheel.StartAngle(sector), Wheel.StartAngle(sector) + Wheel.SweepAngle(sector)));
                counts[sector]++;
            }
            for (int sector = 0; sector < Wheel.Count; sector++)
                Assert.AreEqual(sector == 7 || sector == 8 ? 1 : 2, counts[sector]);
            Assert.Throws<ArgumentOutOfRangeException>(() => Wheel.FromTicket(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Wheel.FromTicket(22));
        }

        [TestCase(9, 400)]
        [TestCase(10, 400)]
        [TestCase(11, 750)]
        public void FormerSpecialSlicesNowAwardTheirDisplayedNumericValue(int slice, int value)
        {
            Assert.AreEqual(value.ToString(), Wheel.Label(slice));
            Assert.AreEqual(value, Wheel.Value(slice));
            var round = new RoundSession(new Puzzle("numeric-wheel", "Test", "BAR"));
            Assert.IsTrue(round.CompleteSpin(round.RoundId, round.Spin(slice)));
            Assert.AreEqual(Phase.Consonant, round.State);
            Assert.IsFalse(round.CanGuess('A'));
            Assert.IsTrue(round.Guess('B'));
            Assert.AreEqual(value, round.Points);
        }

        [Test]
        public void PersistedLegacyJokerStillAllowsEitherLetterType()
        {
            var puzzle = new Puzzle("legacy-joker", "Test", "BAR");
            var match = new MatchController(new[] { puzzle }, new RoundSession(puzzle, true));
            var save = match.Capture();
            save.round.phase = (int)Phase.Joker;
            save.round.slice = 11;
            var restored = MatchController.Restore(save);
            Assert.AreEqual(Phase.Joker, restored.Session.State);
            Assert.IsTrue(restored.Session.CanGuess('A'));
            Assert.IsTrue(restored.Session.CanGuess('B'));
            Assert.IsTrue(restored.Human(MatchAction.Guess, 'A'));
            Assert.AreEqual("_A_", restored.Session.Board);
            Assert.AreEqual(0, restored.Session.PlayerPoints(0));
        }
    }
}
