using System;
using NUnit.Framework;

namespace G02.Tests
{
    public sealed class RoundTests
    {
        private static RoundSession NewRound(string answer = "KAPI")
        { return new RoundSession(new Puzzle("test", "Test", answer)); }
        private static void Spin(RoundSession round, int slice)
        { Assert.IsTrue(round.CompleteSpin(round.RoundId, round.Spin(slice))); }

        [TestCase(0, Phase.Consonant)] [TestCase(1, Phase.Consonant)]
        [TestCase(2, Phase.Consonant)] [TestCase(3, Phase.Consonant)]
        [TestCase(4, Phase.Consonant)] [TestCase(5, Phase.Consonant)]
        [TestCase(6, Phase.Consonant)] [TestCase(7, Phase.Decision)]
        [TestCase(8, Phase.Decision)] [TestCase(9, Phase.Consonant)]
        [TestCase(10, Phase.Consonant)] [TestCase(11, Phase.Consonant)]
        public void EveryWheelSliceReachesExpectedState(int slice, Phase expected)
        {
            var r = NewRound(); Spin(r, slice); Assert.AreEqual(expected, r.State);
            Assert.AreEqual(slice == 7 || slice == 8 ? 2 : 3, r.Lives);
        }

        [Test]
        public void LastLifeEndsAndRetryResets()
        {
            var r = NewRound(); Guid old = r.RoundId;
            for (int i = 0; i < 3; i++) { r.OpenSolution(); r.Submit("yanlış"); }
            Assert.AreEqual(Phase.Result, r.State); Assert.AreEqual(0, r.Lives);
            Assert.IsFalse(r.Won); Assert.IsFalse(r.Submit("kapı"));
            Assert.IsTrue(r.NewRound(new Puzzle("2", "Test", "ÇAY")));
            Assert.AreNotEqual(old, r.RoundId); Assert.AreEqual(3, r.Lives);
            Assert.AreEqual(0, r.Points);
        }

        [Test]
        public void VowelIsChargedOnceAndExact250IsAccepted()
        {
            var r = NewRound(); Assert.IsFalse(r.BuyVowel());
            Spin(r, 6); r.Guess('K'); Assert.IsTrue(r.BuyVowel());
            Assert.AreEqual(250, r.Points); Assert.IsFalse(r.BuyVowel());
            Assert.IsFalse(r.Guess('P')); Assert.IsTrue(r.Guess('E'));
            Assert.AreEqual(2, r.Lives); Assert.IsTrue(r.BuyVowel());
            Assert.AreEqual(0, r.Points); r.Guess('A'); Assert.AreEqual(2, r.Lives);
        }

        [Test]
        public void RepeatedCallbacksAndResultsCannotAwardTwice()
        {
            var r = NewRound(); Guid id = r.RoundId; int token = r.Spin(6);
            Assert.IsTrue(r.CompleteSpin(id, token)); Assert.IsFalse(r.CompleteSpin(id, token));
            r.Guess('K'); r.OpenSolution(); r.Submit("kapı");
            Assert.AreEqual(500, r.Bank); Assert.IsFalse(r.Submit("kapı"));
            Assert.AreEqual(500, r.Bank); r.NewRound(new Puzzle("2", "Test", "ÇAY"));
            int next = r.Spin(0); Assert.IsFalse(r.CompleteSpin(id, next));
            Assert.AreEqual(Phase.Spinning, r.State);
        }

        [Test]
        public void SolutionModeRejectsBoardCommands()
        {
            var r = NewRound("TATLI"); r.OpenSolution();
            Assert.IsFalse(r.Guess('T')); Assert.AreEqual("_____", r.Board);
            Assert.AreEqual(0, r.Spin(0)); Assert.IsFalse(r.BuyVowel());
            Assert.IsFalse(r.Submit(" ")); Assert.AreEqual(3, r.Lives);
            Assert.IsTrue(r.CancelSolution()); Assert.AreEqual(3, r.Lives);
        }

        [TestCase("iyi, ılık çay!", "İYİ, ILIK ÇAY!")]
        [TestCase(" i  ı\tş ", "İ I Ş")]
        [TestCase("s\u0327", "Ş")]
        public void TurkishTextIsNormalized(string input, string expected)
        { Assert.AreEqual(expected, Turkish.Normalize(input)); }

        [Test]
        public void BankruptcyOnlyClearsTemporaryPoints()
        {
            var r = NewRound(); Spin(r, 6); r.Guess('K'); r.OpenSolution(); r.Submit("kapı");
            r.NewRound(new Puzzle("2", "Test", "BABA")); Spin(r, 1); r.Guess('B');
            Spin(r, 8); Assert.AreEqual(0, r.Points);
            Spin(r, 7); Assert.AreEqual(0, r.Points); Assert.AreEqual(500, r.Bank);
            Spin(r, 8); Assert.AreEqual(Phase.Result, r.State); Assert.AreEqual(500, r.Bank);
        }
    }
}
