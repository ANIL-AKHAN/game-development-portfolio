using System;
using NUnit.Framework;

namespace G02.Tests
{
    public sealed class LetterOwnershipTests
    {
        private static MatchController Create()
        {
            var puzzle = new Puzzle("ownership", "Test", "BAR");
            return new MatchController(new[] { puzzle }, new RoundSession(puzzle, true, () => 2));
        }

        private static bool Send(MatchController match, int actor, long sequence, MatchAction action, char letter = '\0', string text = null)
        {
            return match.Apply(new MatchCommand
            {
                Actor = actor, Sequence = sequence, Round = match.Session.RoundId,
                Turn = match.Session.TurnId, Action = action, Letter = letter, Text = text
            });
        }

        private static void Spin(MatchController match, int actor, long sequence)
        {
            Assert.IsTrue(Send(match, actor, sequence, MatchAction.Spin));
            match.Advance(match.SpinDuration + .01f);
        }

        [Test]
        public void OwnershipUsesActingSeatBeforeWrongGuessPassesTurnAndResetsNextRound()
        {
            var match = Create();
            Spin(match, 0, 1);
            Assert.IsFalse(Send(match, 0, 2, MatchAction.Guess, 'A'));
            Assert.AreEqual(-1, match.Session.GuessedBy('A'));
            Assert.IsTrue(Send(match, 0, 3, MatchAction.Guess, 'B'));
            Assert.AreEqual(0, match.Session.GuessedBy('b'));
            Assert.IsFalse(Send(match, 0, 4, MatchAction.Guess, 'B'));
            Assert.AreEqual(0, match.Session.GuessedBy('B'));
            Assert.IsTrue(Send(match, 0, 5, MatchAction.Pass));
            Spin(match, 1, 1);
            Assert.IsTrue(Send(match, 1, 2, MatchAction.Guess, 'C'));
            Assert.AreEqual(2, match.Session.CurrentPlayer);
            Assert.AreEqual(1, match.Session.GuessedBy('C'));
            Assert.IsFalse(Send(match, 1, 3, MatchAction.Guess, 'D'));
            Assert.AreEqual(-1, match.Session.GuessedBy('D'));
            Assert.AreEqual(-1, match.Session.GuessedBy('?'));
            Spin(match, 2, 1);
            Assert.IsTrue(Send(match, 2, 2, MatchAction.Guess, 'R'));
            Assert.AreEqual(2, match.Session.GuessedBy('R'));
            Assert.IsTrue(Send(match, 2, 3, MatchAction.OpenSolution));
            Assert.IsTrue(Send(match, 2, 4, MatchAction.Submit, text: "BAR"));
            Assert.IsTrue(match.Human(MatchAction.NextRound));
            foreach (char letter in Turkish.Alphabet) Assert.AreEqual(-1, match.Session.GuessedBy(letter));
        }

        [Test]
        public void BotVowelOwnershipSurvivesRestoreAndMissingLegacyOwnersRemainUnknown()
        {
            var match = Create();
            Assert.IsTrue(match.Human(MatchAction.Pass));
            Spin(match, 1, 1);
            Assert.IsTrue(Send(match, 1, 2, MatchAction.Guess, 'B'));
            Assert.IsTrue(Send(match, 1, 3, MatchAction.BuyVowel));
            Assert.IsTrue(Send(match, 1, 4, MatchAction.Guess, 'A'));
            Assert.AreEqual(1, match.Session.GuessedBy('A'));
            var save = match.Capture();
            var restored = MatchController.Restore(save);
            Assert.AreEqual(1, restored.Session.GuessedBy('B'));
            Assert.AreEqual(1, restored.Session.GuessedBy('A'));
            Assert.AreEqual(50, restored.Session.PlayerPoints(1));
            save.round.letterOwners = null;
            var legacy = MatchController.Restore(save);
            Assert.IsTrue(legacy.Session.WasGuessed('B'));
            Assert.IsTrue(legacy.Session.WasGuessed('A'));
            Assert.AreEqual(-1, legacy.Session.GuessedBy('B'));
            Assert.AreEqual(-1, legacy.Session.GuessedBy('A'));
            Assert.IsFalse(Send(legacy, 1, 5, MatchAction.Guess, 'B'));
            Assert.AreEqual(-1, legacy.Session.GuessedBy('B'));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void InvalidPersistedOwnerArraysAreRejected(int kind)
        {
            var match = Create();
            Spin(match, 0, 1);
            Assert.IsTrue(Send(match, 0, 2, MatchAction.Guess, 'B'));
            var save = match.Capture();
            if (kind == 0) save.round.letterOwners = new int[Turkish.Alphabet.Length - 1];
            if (kind == 1) save.round.letterOwners[Turkish.Alphabet.IndexOf('B')] = -2;
            if (kind == 2) save.round.letterOwners[Turkish.Alphabet.IndexOf('B')] = 3;
            if (kind == 3) save.round.letterOwners[Turkish.Alphabet.IndexOf('Z')] = 0;
            Assert.Throws<ArgumentException>(() => MatchController.Restore(save));
        }
    }
}
