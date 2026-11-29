using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift.Editor
{
    public static class MetroNeonPowerCards
    {
        const string SpriteFolder = "Assets/MetroDrift/Art/NeonPowers/";

        public static void Apply(MetroGame game)
        {
            if (!game || game.powerButtons == null || game.powerButtons.Length != 3)
                throw new InvalidOperationException("Neon power cards require the three existing power buttons.");

            string[] files = { "magnet.png", "double.png", "shield.png" };
            for (int i = 0; i < game.powerButtons.Length; i++)
            {
                var button = game.powerButtons[i];
                if (!button) throw new InvalidOperationException("A power card button is missing.");
                var card = button.GetComponent<RectTransform>();
                DisableChild(card, "Effect area");
                DisableChild(card, "Symbol area");
                DisableChild(card, "Keyboard shortcut area");

                var oldIcon = card.Find("Neon icon");
                var icon = oldIcon ? oldIcon.GetComponent<Image>() :
                    new GameObject("Neon icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                if (!icon) throw new InvalidOperationException("The neon icon child must contain an Image.");
                icon.transform.SetParent(card, false);
                icon.gameObject.SetActive(true);
                icon.sprite = ImportSprite(SpriteFolder + files[i]);
                icon.type = Image.Type.Simple;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = Color.white;
                var iconRect = icon.rectTransform;
                iconRect.anchorMin = new Vector2(.06f, .29f);
                iconRect.anchorMax = new Vector2(.94f, .96f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;

                var nameArea = card.Find("Name area") as RectTransform;
                if (!nameArea) throw new InvalidOperationException("A power card title area is missing.");
                nameArea.gameObject.SetActive(true);
                nameArea.anchorMin = new Vector2(.02f, .055f);
                nameArea.anchorMax = new Vector2(.98f, .275f);
                nameArea.offsetMin = Vector2.zero;
                nameArea.offsetMax = Vector2.zero;
                var name = nameArea.GetComponentInChildren<Text>(true);
                if (!name) throw new InvalidOperationException("A power card title is missing.");
                name.gameObject.SetActive(true);
                name.fontSize = 14;
                name.fontStyle = FontStyle.Bold;
                name.alignment = TextAnchor.MiddleCenter;
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                name.verticalOverflow = VerticalWrapMode.Overflow;
                name.raycastTarget = false;
                name.color = Color.white;

                // The existing Button remains the full-card touch target.
                EditorUtility.SetDirty(button);
                EditorUtility.SetDirty(icon);
                EditorUtility.SetDirty(name);
                EditorUtility.SetDirty(card);
            }
            EditorUtility.SetDirty(game);
        }

        static Sprite ImportSprite(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Power icon texture is missing: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new InvalidOperationException("Power icon sprite could not be imported: " + path);
            return sprite;
        }

        static void DisableChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child) child.gameObject.SetActive(false);
        }
    }
}
