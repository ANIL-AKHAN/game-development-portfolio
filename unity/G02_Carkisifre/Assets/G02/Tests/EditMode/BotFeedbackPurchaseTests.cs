using NUnit.Framework;

namespace G02.Tests
{
    public sealed class BotFeedbackPurchaseTests
    {
        [Test]
        public void BotCanBuyVowelAfterEarningPointsWithoutSupplyingALetter()
        {
            var puzzle = new Puzzle("bot-vowel", "Test", "BAR");
            var match = new MatchController(new[] { puzzle }, new RoundSession(puzzle, true, () => 2));
            Assert.IsTrue(match.Human(MatchAction.Pass));
            Send(match, 1, MatchAction.Spin);
            match.Advance(GamePacing.SpinSeconds + .01f);
            Send(match, 2, MatchAction.Guess, 'B');
            Assert.AreEqual(300, match.Session.PlayerPoints(1));
            Assert.IsTrue(match.Session.CanBuyVowel);

            Send(match, 3, MatchAction.BuyVowel);

            Assert.AreEqual(Phase.Vowel, match.Session.State);
            Assert.AreEqual(50, match.Session.PlayerPoints(1));
            Assert.AreEqual(1, match.LastBotFeedback.Actor);
            Assert.AreEqual(MatchAction.BuyVowel, match.LastBotFeedback.Action);
            Assert.AreEqual('\0', match.LastBotFeedback.Letter);
            StringAssert.Contains("ADA", match.LastBotFeedback.Message);
        }

        private static void Send(MatchController match, long sequence, MatchAction action, char letter = '\0')
        {
            Assert.IsTrue(match.Apply(new MatchCommand
            {
                Actor = 1,
                Round = match.Session.RoundId,
                Turn = match.Session.TurnId,
                Sequence = sequence,
                Action = action,
                Letter = letter
            }));
        }
    }
}
