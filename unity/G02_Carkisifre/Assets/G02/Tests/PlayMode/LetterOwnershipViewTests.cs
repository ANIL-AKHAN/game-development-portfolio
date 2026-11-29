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
        private StudioPanel HistoryLetter(char letter)
        {
            return centre.GameView.GetComponentsInChildren<StudioPanel>()
                .Single(panel => panel.name == "Letter history " + letter);
        }

        private void AssertLetterHistory(char letter, int owner, string name)
        {
            var panel = HistoryLetter(letter);
            Assert.AreEqual(SoloGameView.PlayerSelectionColor(owner), panel.Top);
            Assert.AreEqual(SoloGameView.PlayerSelectionColor(owner), panel.Edge);
            Assert.IsTrue(panel.GetComponentsInChildren<Text>().Any(label => label.text == name));
        }

        [UnityTest]
        public IEnumerator PlayerLetterColorsAndNamesPersistAcrossBotTurnsRestoreAndCompactKeyboard()
        {
            Click("BOTLARLA DENE");
            yield return null;
            centre.GameView.BotDelay = 100f;
            var puzzle = new Puzzle("owner-ui", "Test", "BABA ROTA");
            var match = new MatchController(new[] { puzzle }, new RoundSession(puzzle, true, () => 2));
            centre.GameView.AttachMatch(match);
            Assert.IsTrue(match.Human(MatchAction.Spin));
            match.Advance(match.SpinDuration + .01f);
            Assert.IsTrue(match.Human(MatchAction.Guess, 'B'));
            Assert.IsTrue(match.Human(MatchAction.Pass));
            Send(match, 1, 1, MatchAction.Spin);
            match.Advance(match.SpinDuration + .01f);
            Send(match, 1, 2, MatchAction.Guess, 'R');
            Send(match, 1, 3, MatchAction.Spin);
            match.Advance(match.SpinDuration + .01f);
            Send(match, 1, 4, MatchAction.Guess, 'C');
            Assert.AreEqual(2, match.Session.CurrentPlayer);
            Send(match, 2, 1, MatchAction.Spin);
            match.Advance(match.SpinDuration + .01f);
            Send(match, 2, 2, MatchAction.Guess, 'T');
            yield return new WaitForSecondsRealtime(.25f);
            Assert.Greater(centre.GameView.LetterPulseScale('T'), 1f);
            centre.GameView.ConfigureStudio("SEN", true);
            Assert.AreEqual(1f, centre.GameView.LetterPulseScale('T'));
            centre.GameView.ConfigureStudio("SEN", false);

            AssertLetterHistory('B', 0, "SEN");
            AssertLetterHistory('R', 1, "ADA");
            AssertLetterHistory('C', 1, "ADA");
            AssertLetterHistory('T', 2, "EFE");
            Assert.AreEqual(StudioTheme.Hex("68DCCB"), SoloGameView.PlayerSelectionColor(0));
            Assert.AreEqual(StudioTheme.Hex("F4C66B"), SoloGameView.PlayerSelectionColor(1));
            Assert.AreEqual(StudioTheme.Hex("C7B1EF"), SoloGameView.PlayerSelectionColor(2));
            yield return CaptureStudio("g02-letter-ownership-history", 480, 900);

            Send(match, 2, 3, MatchAction.Spin);
            match.Advance(match.SpinDuration + .01f);
            yield return null;
            var restored = MatchController.Restore(match.Capture());
            centre.GameView.AttachMatch(restored);
            yield return null;
            yield return null;
            AssertLetterHistory('B', 0, "SEN");
            AssertLetterHistory('R', 1, "ADA");
            AssertLetterHistory('C', 1, "ADA");
            AssertLetterHistory('T', 2, "EFE");
            var cells = centre.GameView.GetComponentsInChildren<StudioPanel>();
            Assert.AreEqual(SoloGameView.PlayerSelectionColor(0), cells.Single(panel => panel.name == "Cell 0").Edge);
            Assert.AreEqual(SoloGameView.PlayerSelectionColor(1), cells.Single(panel => panel.name == "Cell 5").Edge);
            Assert.AreEqual(SoloGameView.PlayerSelectionColor(2), cells.Single(panel => panel.name == "Cell 7").Edge);
            Assert.AreEqual(SoloGameView.PlayerSelectionColor(0), cells.Single(panel => panel.name == "Cell 0").Top);
            Assert.AreEqual(SoloGameView.PlayerSelectionColor(1), cells.Single(panel => panel.name == "Cell 5").Top);
            Assert.AreEqual(SoloGameView.PlayerSelectionColor(2), cells.Single(panel => panel.name == "Cell 7").Top);
            foreach (char letter in "BRCT")
            {
                var key = Button(letter + " ✓");
                Assert.IsFalse(key.interactable);
                Assert.AreEqual(SoloGameView.PlayerSelectionColor(restored.Session.GuessedBy(letter)),
                    ((StudioPanel)key.targetGraphic).Top);
                StringAssert.Contains(letter.ToString(), key.GetComponentInChildren<Text>().text);
            }
            yield return CaptureStudio("g02-letter-ownership-restored", 480, 900);
            yield return CaptureStudio("g02-letter-ownership-keyboard-compact", 480, 720, AssertOwnershipKeyboardLayout);
        }

        private void AssertOwnershipKeyboardLayout()
        {
            var history = centre.GameView.GetComponentsInChildren<RectTransform>(true)
                .Single(rect => rect.name == "Letter ownership");
            var board = (RectTransform)history.parent;
            Assert.AreEqual(board.rect.height > 130f, history.gameObject.activeSelf);
            if (history.gameObject.activeSelf)
            {
                Assert.AreEqual(board.rect.height > 160f ? 56f : 28f, history.rect.height, .01f);
                AssertLetterHistory('B', 0, "SEN");
                AssertLetterHistory('R', 1, "ADA");
                AssertLetterHistory('C', 1, "ADA");
                AssertLetterHistory('T', 2, "EFE");
            }
            var boardCorners = new Vector3[4];
            board.GetWorldCorners(boardCorners);
            var safe = (RectTransform)centre.GameView.GetComponentInChildren<Canvas>().transform.Find("Safe area");
            var safeCorners = new Vector3[4];
            safe.GetWorldCorners(safeCorners);
            foreach (var key in centre.GameView.GetComponentsInChildren<Button>())
            {
                var corners = new Vector3[4];
                ((RectTransform)key.transform).GetWorldCorners(corners);
                Assert.LessOrEqual(corners[2].y, boardCorners[0].y, key.name + " overlaps board");
                Assert.GreaterOrEqual(corners[0].y, safeCorners[0].y - .01f, key.name + " below screen");
            }
        }
    }
}
