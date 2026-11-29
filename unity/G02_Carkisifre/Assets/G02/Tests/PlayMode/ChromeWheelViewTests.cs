using System.Collections;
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
        private static void AssertHorizontalWheelLabels(Transform disk)
        {
            var labels = disk.GetComponentsInChildren<Text>();
            Assert.That(labels, Has.Length.EqualTo(Wheel.Count));
            CollectionAssert.AreEquivalent(Enumerable.Range(0, Wheel.Count).Select(Wheel.Label), labels.Select(label => label.text));
            Canvas.ForceUpdateCanvases();
            foreach (var label in labels)
            {
                Assert.Greater(Vector3.Dot(label.rectTransform.right, Vector3.right), .9999f, label.name);
                Assert.Greater(label.cachedTextGenerator.vertexCount, 0, "Invisible wheel label " + label.text);
                Assert.IsFalse(label.raycastTarget);
            }
        }

        private static RawImage SapphireLayer(Transform parent, string name)
        {
            return parent.GetComponentsInChildren<RawImage>().Single(image => image.name == name);
        }

        private static void AssertSapphireTexture(Texture texture, int size = 4096)
        {
            Assert.IsInstanceOf<Texture2D>(texture);
            Assert.AreEqual(size, texture.width);
            Assert.AreEqual(size, texture.height);
            var image = (Texture2D)texture;
            Assert.Greater(image.mipmapCount, 1);
            Assert.IsFalse(image.isReadable);
            Assert.AreEqual(FilterMode.Trilinear, texture.filterMode);
            Assert.AreEqual(TextureWrapMode.Clamp, texture.wrapMode);
        }

        private static void AssertFixedSapphireLayers(Transform parent)
        {
            var bezel = SapphireLayer(parent, "Sapphire Bezel");
            var pointer = SapphireLayer(parent, "Sapphire Pointer");
            var hub = parent.GetComponentInChildren<WheelHubGraphic>();
            var canvas = parent.GetComponentInParent<Canvas>() ?? parent.GetComponentInChildren<Canvas>();
            Assert.Less(Quaternion.Angle(canvas.transform.rotation, bezel.transform.rotation), .01f);
            Assert.Less(Quaternion.Angle(canvas.transform.rotation, pointer.transform.rotation), .01f);
            Assert.Less(Quaternion.Angle(canvas.transform.rotation, hub.transform.rotation), .01f);
            Assert.IsFalse(bezel.raycastTarget);
            Assert.IsFalse(pointer.raycastTarget);
            Assert.IsFalse(hub.raycastTarget);
            AssertSapphireTexture(bezel.texture);
            AssertSapphireTexture(pointer.texture, 512);
        }

        [UnityTest]
        public IEnumerator ChromeWheelLabelsRemainHorizontalInLobbyDragAndCoast()
        {
            yield return Capture("g02-chrome-lobby-compact", 480, 720);
            var lobbyDisk = root.GetComponentsInChildren<WheelGraphic>().Single(wheel => wheel.name == "Lobby Wheel");
            AssertHorizontalWheelLabels(lobbyDisk.transform);
            AssertSapphireTexture(lobbyDisk.mainTexture);
            AssertSapphireTexture(root.GetComponentsInChildren<WheelHubGraphic>()
                .Single(hub => hub.name == "Lobby Wheel Hub").mainTexture, 1024);
            AssertFixedSapphireLayers(root.transform);
            Assert.AreEqual(StudioTheme.Hex("B51830"), WheelGraphic.Sectors[7]);
            Assert.AreEqual(WheelGraphic.Sectors[7], WheelGraphic.Sectors[8]);
            Assert.Greater(WheelGraphic.CasinoLabelColor(7).grayscale, .8f);
            Assert.Greater(WheelGraphic.CasinoLabelColor(8).grayscale, .8f);

            yield return StartGestureMatch();
            var wheelInput = root.GetComponentInChildren<WheelSpinInput>();
            AssertHorizontalWheelLabels(wheelInput.transform);
            AssertSapphireTexture(wheelInput.GetComponent<WheelGraphic>().mainTexture);
            AssertSapphireTexture(centre.GameView.GetComponentInChildren<WheelHubGraphic>().mainTexture, 1024);
            AssertFixedSapphireLayers(centre.GameView.transform);
            Assert.AreEqual(StudioTheme.Hex("172236"),
                centre.GameView.GetComponentsInChildren<Text>().Single(label => label.text == "Dokun").color);
            yield return CaptureStudio("g02-sapphire-idle", 480, 900);
            wheelInput = root.GetComponentInChildren<WheelSpinInput>();
            Vector3 pointerPosition = SapphireLayer(centre.GameView.transform, "Sapphire Pointer").transform.position;
            var pointer = BeginGesturePress(wheelInput);
            DragWheelTo(wheelInput, pointer, 75f);
            yield return null;
            AssertHorizontalWheelLabels(wheelInput.transform);
            AssertFixedSapphireLayers(centre.GameView.transform);
            Assert.Less(Vector3.Distance(pointerPosition,
                SapphireLayer(centre.GameView.transform, "Sapphire Pointer").transform.position), .01f);
            yield return new WaitForSecondsRealtime(.02f);
            DragWheelTo(wheelInput, pointer, 110f);
            ExecuteEvents.Execute(wheelInput.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            yield return null;
            Assert.AreEqual(Phase.Spinning, centre.Match.Session.State);
            // Sample after the bezel's LateUpdate, with only the face update frozen.
            centre.GameView.enabled = false;
            yield return null;
            wheelInput = root.GetComponentInChildren<WheelSpinInput>();
            float previous = wheelInput.transform.eulerAngles.z;
            AssertHorizontalWheelLabels(wheelInput.transform);
            AssertFixedSapphireLayers(centre.GameView.transform);
            centre.GameView.enabled = true;
            centre.Match.Advance(.2f);
            yield return null;
            centre.GameView.enabled = false;
            yield return null;
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(previous, wheelInput.transform.eulerAngles.z)), .1f);
            AssertHorizontalWheelLabels(wheelInput.transform);
            AssertFixedSapphireLayers(centre.GameView.transform);
            Assert.Less(Vector3.Distance(pointerPosition,
                SapphireLayer(centre.GameView.transform, "Sapphire Pointer").transform.position), .01f);
            centre.GameView.enabled = true;
            yield return CaptureStudio("g02-chrome-wheel-coast", 480, 900);
            AssertHorizontalWheelLabels(root.GetComponentInChildren<WheelSpinInput>().transform);
        }
    }
}
