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
        public IEnumerator MorMintStudioShowsProfileBackdropAndMintWinnerPodium()
        {
            Click("Profilim");
            yield return null;
            Assert.AreEqual(CentreScreen.Profile, centre.ScreenState);
            var backdrop = root.GetComponentsInChildren<StudioPanel>()
                .Single(panel => panel.name == "Menu Studio Background");
            Assert.AreEqual(StudioTheme.Hex("1D1830"), backdrop.Top);
            Assert.AreEqual(StudioTheme.Hex("302047"), backdrop.Bottom);

            var careerButton = Button("KARİYER YOLUM");
            var hitArea = (RectTransform)careerButton.transform;
            var face = careerButton.targetGraphic.rectTransform;
            Canvas.ForceUpdateCanvases();

            Assert.That(hitArea.rect.height, Is.EqualTo(68f).Within(.01f));
            Assert.AreSame(hitArea, face);

            var nearTopEdge = new Vector2(hitArea.rect.center.x, hitArea.rect.yMax - 1f);
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, hitArea.TransformPoint(nearTopEdge));

            var pointer = new PointerEventData(EventSystem.current)
            {
                position = screenPoint,
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(careerButton, hits[0].gameObject.GetComponentInParent<Button>());
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            yield return null;
            Assert.AreEqual(CentreScreen.Career, centre.ScreenState);

            Click("YARIŞMAYA KATIL");
            yield return null;
            centre.GameView.AttachMatch(FinishedMatch(false, true));
            yield return null;
            yield return null;
            Assert.AreEqual(CentreScreen.Results, centre.ScreenState);

            var panels = root.GetComponentsInChildren<StudioPanel>();
            var winner = panels.Single(panel => panel.name == "Podium Seat 0");
            var cap = panels.Single(panel => panel.name == "Podium Cap 0");
            Color winnerMint = StudioTheme.Hex("8AF4DC");
            Assert.That(cap.rectTransform.rect.height, Is.EqualTo(18f).Within(.01f));
            Assert.AreEqual(winnerMint, cap.Top);
            Assert.AreEqual(winnerMint, winner.Top);
            Assert.AreEqual(StudioTheme.Hex("68CFBC"), winner.Bottom);
            Assert.IsTrue(winner.GetComponentsInChildren<Text>().Any(label => label.text == "1"));
            Assert.IsTrue(winner.GetComponentsInChildren<Text>().Any(label => label.text == "100"));
            for (var seat = 1; seat < 3; seat++)
            {
                var otherCap = panels.Single(panel => panel.name == $"Podium Cap {seat}");
                Assert.AreNotEqual(winnerMint, otherCap.Top);
            }

            Click("YENİDEN YARIŞ");
            yield return null;
            centre.GameView.AttachMatch(FinishedMatch(false));
            yield return null;
            yield return null;

            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(label => label.text.StartsWith("BERABERE")));
            var tiedPodiums = root.GetComponentsInChildren<StudioPanel>()
                .Where(panel => panel.name.StartsWith("Podium Seat ")).ToArray();
            Assert.That(tiedPodiums, Has.Length.EqualTo(3));
            foreach (var podium in tiedPodiums)
            {
                Assert.That(podium.rectTransform.rect.height, Is.EqualTo(tiedPodiums[0].rectTransform.rect.height).Within(.01f));
                Assert.IsTrue(podium.GetComponentsInChildren<Text>().Any(label => label.text == "1"));
            }
        }
    }
}
