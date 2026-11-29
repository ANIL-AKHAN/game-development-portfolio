using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroArt04
    {
        const string Art = MetroProjectSetup.Root + "Art/Art04/";

        [MenuItem("Metro Drift/Art/Apply warm station")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game = Object.FindAnyObjectByType<MetroGame>();
            var view = game.presentation;
            ReplaceRider(view);
            for (int i = 0; i < view.courseObjects.Length; i++)
            {
                var item = game.route.items[i];
                var position = view.courseObjects[i].position;
                position.y = MetroPresentation.ItemHeight(item, view.heightScale);
                view.courseObjects[i].position = position;
            }
            MetroArt04Station.Apply(view);
            TuneCharacter(view);
            TuneCamera(view);
            TuneHud(game);
            EditorUtility.SetDirty(game);
            EditorUtility.SetDirty(view);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static void ReplaceRider(MetroPresentation view)
        {
            var old = view.rider;
            var rider = MetroProjectSetup.CreateRider();
            rider.SetParent(old.parent, false);
            rider.SetLocalPositionAndRotation(old.localPosition, old.localRotation);
            if (view.multiplierHalo) view.multiplierHalo.SetParent(rider, false);
            view.rider = rider;
            view.body = rider.Find("Body");
            view.board = rider.Find("Board pivot");
            view.shield = rider.Find("Shield");
            Object.DestroyImmediate(old.gameObject);
        }

        static void TuneCharacter(MetroPresentation view)
        {
            foreach (var renderer in view.body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                foreach (var material in renderer.sharedMaterials)
                {
                    if (!material || !material.HasProperty("_Glossiness")) continue;
                    string name = material.name;
                    float smoothness = .24f;
                    if (name == "Cargo_Indigo" || name == "Hair_Chestnut") smoothness = .18f;
                    if (name == "Shoes_Coral" || name == "Knee_Pads") smoothness = .37f;
                    material.SetFloat("_Glossiness", smoothness);
                    EditorUtility.SetDirty(material);
                }
            }
        }

        static void TuneCamera(MetroPresentation view)
        {
            view.cameraDistance = 6.85f;
            view.cameraHeight = 2.82f;
            view.cameraAimHeight = 1.04f;
            view.cameraLookAhead = 10f;
            view.stancePitch = 12f;
            view.stanceYaw = -19f;
            view.followCamera.fieldOfView = 51;
            view.followCamera.renderingPath = RenderingPath.Forward;
            view.followCamera.allowHDR = true;
            view.followCamera.allowMSAA = true;
            var finish = view.followCamera.GetComponent<MetroImageFinish>();
            finish.bloom = .27f;
            finish.exposure = 1.03f;
            finish.vignette = .055f;
        }

        static void TuneHud(MetroGame game)
        {
            var sprite = HudPanel();
            foreach (var name in new[] { "Score", "Journey", "Chips" })
            {
                var image = game.safeArea.Find(name).GetComponent<Image>();
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2;
                image.color = Color.white;
            }
            var score = game.scoreText.transform.parent.GetComponent<RectTransform>();
            var chip = game.chipsText.transform.parent.GetComponent<RectTransform>();
            var distance = game.journeyText.transform.parent.GetComponent<RectTransform>();
            SetOffsets(score, 11, -66, 92, -12);
            SetOffsets(chip, -89, -66, -11, -12);
            SetOffsets(distance, 101, -65, -98, -12);
            SetOffsets(game.pauseButton.GetComponent<RectTransform>(), -61, -119, -12, -70);
            SetOffsets(game.stationText.rectTransform, 12, -89, -67, -69);
            SetOffsets(game.powerText.transform.parent.GetComponent<RectTransform>(), 12, -115, -69, -91);
            SetOffsets(game.pickupText.rectTransform, 12, -140, -12, -119);
            SetOffsets(game.scoreText.rectTransform, 9, 1, -9, -18);
            SetOffsets(game.chipsText.rectTransform, 9, 1, -9, -18);
            SetOffsets(game.journeyText.rectTransform, 10, 11, -10, -3);
            game.journeyText.fontStyle = FontStyle.BoldAndItalic;
            game.journeyText.fontSize = 14;
            game.journeyText.verticalOverflow = VerticalWrapMode.Overflow;
            foreach (var value in new[] { game.scoreText, game.chipsText })
            {
                value.fontSize = 23;
                value.resizeTextForBestFit = true;
                value.resizeTextMinSize = 13;
                value.resizeTextMaxSize = 23;
            }
            foreach (var button in game.powerButtons)
            {
                var title = button.transform.Find("Name area/Name")?.GetComponent<Text>();
                var effect = button.transform.Find("Effect area/Effect")?.GetComponent<Text>();
                if (title) title.fontStyle = FontStyle.Bold;
                if (effect && effect.text.Contains("ikiler")) effect.text = "Çip değerini\nikiye katlar";
            }
        }

        static void SetOffsets(RectTransform node, float left, float bottom, float right, float top)
        {
            node.offsetMin = new Vector2(left, bottom);
            node.offsetMax = new Vector2(right, top);
        }

        static Sprite HudPanel()
        {
            Directory.CreateDirectory(Art);
            string path = Art + "SlantedHud.png";
            var bitmap = new Texture2D(256, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 256; x++)
            {
                var q = new Vector2(Mathf.Abs(x - 127.5f - .15f * (y - 63.5f)) - 103,
                                    Mathf.Abs(y - 63.5f) - 45);
                float edge = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude +
                             Mathf.Min(Mathf.Max(q.x, q.y), 0) - 16;
                var top = new Color(.24f, .17f, .34f);
                var bottom = new Color(.13f, .10f, .22f);
                var border = Color.Lerp(new Color(.13f, .87f, .92f), new Color(.77f, .33f, .82f),
                                        Mathf.SmoothStep(.03f, .94f, Mathf.Clamp01((x + y) / 360f)));
                Color value = Color.Lerp(bottom, top, y / 127f);
                value = Color.Lerp(value, border, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-3.4f, -.3f, edge)));
                value.a = Mathf.Clamp01(.65f - edge);
                bitmap.SetPixel(x, y, value);
            }
            bitmap.Apply();
            File.WriteAllBytes(path, bitmap.EncodeToPNG());
            Object.DestroyImmediate(bitmap);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(42, 25, 42, 25);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
