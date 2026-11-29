using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace G02.Tests
{
    public sealed partial class CentreViewTests
    {
        private Text BotFeedbackLabel()
        {
            return centre.GameView.GetComponentsInChildren<Text>(true)
                .Single(label => label.name == "Bot Move Feedback");
        }

        private void AssertReadableBotFeedback(string actor, string detail)
        {
            var label = BotFeedbackLabel();
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(label.isActiveAndEnabled);
            StringAssert.Contains(actor, label.text);
            StringAssert.Contains(detail, label.text);
            Assert.Greater(label.cachedTextGenerator.vertexCount, 0, label.text);
            Assert.LessOrEqual(label.preferredHeight, label.rectTransform.rect.height + 1f, label.text);
        }

        private MatchController FeedbackMatch()
        {
            var puzzle = new Puzzle("bot-feedback", "Test", "BAR");
            return new MatchController(new[] { puzzle }, new RoundSession(puzzle, true, () => 0));
        }

        [UnityTest]
        public IEnumerator BotLetterFeedbackRemainsReadableAfterTurnPasses()
        {
            Click("BOTLARLA DENE");
            yield return null;
            centre.GameView.BotDelay = 100f;
            var match = FeedbackMatch();
            centre.GameView.AttachMatch(match);
            Assert.IsTrue(match.Human(MatchAction.Pass));
            Send(match, 1, 1, MatchAction.Spin);
            match.Advance(GamePacing.SpinSeconds + .01f);
            Send(match, 1, 2, MatchAction.Guess, 'B');
            yield return null;
            Assert.AreEqual("B__", match.Session.Board);
            Assert.AreEqual(100, match.Session.PlayerPoints(1));
            AssertReadableBotFeedback("ADA", "B");
            Assert.IsTrue(centre.GameView.GetComponentsInChildren<Text>()
                .Any(label => label.name == "Bot Move Marker" && label.text == "B ✓"));
            yield return CaptureStudio("g02-bot-letter-correct", 480, 900);
            AssertReadableBotFeedback("ADA", "B");

            Send(match, 1, 3, MatchAction.Spin);
            match.Advance(GamePacing.SpinSeconds + .01f);
            Send(match, 1, 4, MatchAction.Guess, 'C');
            yield return null;
            Assert.AreEqual(2, match.Session.CurrentPlayer);
            AssertReadableBotFeedback("ADA", "C");
            Assert.IsTrue(centre.GameView.GetComponentsInChildren<Text>()
                .Any(label => label.name == "Bot Move Marker" && label.text == "C ×"));
            yield return CaptureStudio("g02-bot-letter-wrong-compact", 480, 720);
            AssertReadableBotFeedback("ADA", "C");
        }

        [UnityTest]
        public IEnumerator BotSolutionFeedbackHidesSubmittedTextFreezesOnPauseAndClearsNextRound()
        {
            Click("BOTLARLA DENE");
            yield return null;
            centre.GameView.BotDelay = 100f;
            var match = FeedbackMatch();
            centre.GameView.AttachMatch(match);
            Assert.IsTrue(match.Human(MatchAction.Pass));
            Send(match, 1, 1, MatchAction.OpenSolution);
            Send(match, 1, 2, MatchAction.Submit, text: "GİZLİ YANLIŞ DENEME");
            yield return null;
            Assert.AreEqual(2, match.Session.CurrentPlayer);
            AssertReadableBotFeedback("ADA", "Yanlış çözüm");
            string shown = BotFeedbackLabel().text;
            var visibleText = string.Join("\n", centre.GameView.GetComponentsInChildren<Text>()
                .Select(label => label.text));
            StringAssert.DoesNotContain("GİZLİ YANLIŞ DENEME", visibleText);
            StringAssert.DoesNotContain(match.Session.Puzzle.Answer, visibleText);
            yield return CaptureStudio("g02-bot-solution-feedback", 480, 900);

            Click("Duraklat");
            yield return new WaitForSecondsRealtime(2.7f);
            Assert.IsTrue(match.Paused);
            AssertReadableBotFeedback("ADA", "Yanlış çözüm");
            Assert.AreEqual(shown, BotFeedbackLabel().text);
            Click("Devam et");
            yield return new WaitForSecondsRealtime(2.7f);
            Assert.IsFalse(BotFeedbackLabel().isActiveAndEnabled);

            Send(match, 2, 1, MatchAction.OpenSolution);
            Send(match, 2, 2, MatchAction.Submit, text: "BAR");
            yield return null;
            // Deferred UI destruction and the vertical layout settle over two frames.
            Canvas.ForceUpdateCanvases();
            yield return null;
            Assert.AreEqual(Phase.Result, match.Session.State);
            Guid oldRound = match.Session.RoundId;
            Click("Yeni tur");
            yield return null;
            Assert.AreNotEqual(oldRound, match.Session.RoundId);
            Assert.IsFalse(BotFeedbackLabel().isActiveAndEnabled);
            Assert.IsFalse(centre.GameView.GetComponentsInChildren<Text>()
                .Any(label => label.name == "Bot Move Marker" && !string.IsNullOrEmpty(label.text)));
        }
    }
}
