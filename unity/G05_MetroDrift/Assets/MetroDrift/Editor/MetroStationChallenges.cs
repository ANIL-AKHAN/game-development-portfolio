using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroProjectSetup
    {
        public static void ApplyStationChallenges()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var game = Object.FindAnyObjectByType<MetroGame>();
            if (game.route.powerDistances.Length == 0)
            {
                game.route.AddStationChallenges();
                var oldCrate = game.route.items.Find(item => item.kind == ItemKind.Block && item.z == 268);
                if (oldCrate != null) oldCrate.z = 272;
                EditorUtility.SetDirty(game.route);
            }
            RebuildRoute();
            if (!game.powerChoice) BuildPowerChoice(game);
            foreach (var label in game.powerChoice.GetComponentsInChildren<Text>(true))
                label.verticalOverflow = VerticalWrapMode.Overflow;
            EditorUtility.SetDirty(game);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static void BuildLowOpening(Transform parent, RouteItem item)
        {
            bool tunnel = item.kind == ItemKind.Tunnel;
            float opening = item.y * 1.6f;
            float depth = item.length * 1.4f;
            float thickness = item.height * 1.6f;
            var casing = Mat("Platform deck", "657b81");
            var edging = Mat("Station teal", "087f86");
            var rubber = Mat("Hazard dark", "3e3440");
            var gold = Mat("Safety yellow", "e6b52e");
            var glow = Mat("ART01 warm diffuser", "fff1d8");
            var entrance = Group("Low opening entrance marker", parent);
            for (int i = 0; i < (tunnel ? 4 : 1); i++)
            {
                float panelDepth = depth / (tunnel ? 4 : 1);
                string name = tunnel ? "Tunnel roof panel " + i : "Service gate fascia";
                Box(parent, name, new Vector3(0, opening + thickness / 2, (i + .5f) * panelDepth),
                    new Vector3(1.76f, thickness, panelDepth - .015f), casing);
            }
            foreach (float z in new[] { .07f, depth - .07f })
            {
                foreach (float x in new[] { -.83f, .83f })
                {
                    Box(parent, "Jamb", new Vector3(x, opening / 2, z),
                        new Vector3(.10f, opening, .22f), edging);
                    Box(parent, "Jamb foot", new Vector3(x, .12f, z),
                        new Vector3(.13f, .24f, .24f), rubber);
                }
                Box(z < depth / 2 ? entrance : parent, "Opening edge", new Vector3(0, opening + .045f, z),
                    new Vector3(1.76f, .085f, .15f), gold);
            }
            if (tunnel)
            {
                foreach (float x in new[] { -.84f, .84f })
                {
                    Box(parent, "Tunnel side cladding", new Vector3(x, .30f, depth / 2),
                        new Vector3(.10f, .60f, depth), casing);
                    Box(parent, "Recessed guide lamp", new Vector3(x * .93f, .57f, depth / 2),
                        new Vector3(.035f, .045f, depth - .2f), glow);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                var stripe = Box(entrance, "Safety marking", new Vector3(-.68f + i * .225f, opening + .15f, -.012f),
                    new Vector3(.085f, .19f, .025f), i % 2 == 0 ? gold : rubber);
                stripe.localRotation = Quaternion.Euler(0, 0, -28);
            }
            Sign(entrance, tunnel ? "↓  ALT TÜNEL" : "↓  EĞİL", new Vector3(0, opening + .31f, -.05f), 1.20f, .24f);
        }

        static void BuildLuggageCart(Transform parent, RouteItem item)
        {
            float depth = item.length * 1.4f;
            var metal = Mat("Station metal", "59656a");
            var rubber = Mat("Hazard dark", "3e3440");
            var teal = Mat("Station teal", "087f86");
            var cream = Mat("Station cream", "ddd0ba");
            var gold = Mat("Safety yellow", "e6b52e");
            Box(parent, "Welded trolley chassis", new Vector3(0, .26f, depth / 2), new Vector3(1.38f, .12f, depth), metal);
            Box(parent, "Front safety bumper", new Vector3(0, .27f, .03f), new Vector3(1.50f, .14f, .12f), gold);
            foreach (float x in new[] { -.57f, .57f })
            {
                Box(parent, "Handle upright", new Vector3(x, .55f, depth - .12f), new Vector3(.08f, .66f, .08f), metal);
                foreach (float z in new[] { .32f, depth - .30f })
                {
                    var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "Trolley wheel";
                    wheel.transform.SetParent(parent, false);
                    wheel.transform.localPosition = new Vector3(x, .13f, z);
                    wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    wheel.transform.localScale = new Vector3(.26f, .065f, .26f);
                    wheel.GetComponent<Renderer>().sharedMaterial = rubber;
                    Object.DestroyImmediate(wheel.GetComponent<Collider>());
                }
            }
            Box(parent, "Handle grip", new Vector3(0, .87f, depth - .12f), new Vector3(1.24f, .09f, .09f), rubber);
            Box(parent, "Large suitcase", new Vector3(-.30f, .62f, depth * .39f), new Vector3(.55f, .60f, .72f), teal);
            Box(parent, "Small suitcase", new Vector3(.30f, .54f, depth * .42f), new Vector3(.49f, .44f, .64f), cream);
            foreach (float x in new[] { -.44f, -.16f, .20f, .40f })
                Box(parent, "Suitcase rib", new Vector3(x, .60f, depth * .24f - .07f), new Vector3(.045f, .40f, .045f), metal);
            Box(parent, "Luggage tag", new Vector3(-.20f, .73f, .395f), new Vector3(.12f, .15f, .028f), gold)
                .localRotation = Quaternion.Euler(0, 0, -13);
        }

        static void BuildPowerChoice(MetroGame game)
        {
            var shade = Panel("Power choice", game.safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "171322C9");
            game.powerChoice = shade.gameObject;
            var sheet = Rect("Choice cards", shade.transform, new Vector2(0, .5f), new Vector2(1, .5f),
                             new Vector2(13, -103), new Vector2(-13, 123));
            game.powerChoiceDistance = ChoiceText(sheet, "Checkpoint distance", "85 m", 13, 194, 218);
            var heading = ChoiceText(sheet, "Heading", "BİR GÜÇ SEÇ", 25, 158, 194);
            heading.fontStyle = FontStyle.Bold;
            var names = new[] { "MIKNATIS", "ÇİP ×2", "KALKAN" };
            var descriptions = new[] { "Yakın çipleri\nçeker", "Çip değerini\nikiler", "Bir darbeyi\nkarşılar" };
            var symbols = new[] { "∩", "×2", "◆" };
            var accents = new[] { "F17EB9", "FFE184", "6FE9EF" };
            var surface = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/Art01/HudPanel.png");
            game.powerButtons = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var left = new Vector2(i / 3f, 0);
                var right = new Vector2((i + 1) / 3f, 0);
                var card = Panel(names[i], sheet, left, right, new Vector2(4, 9), new Vector2(-4, 151), "362A47");
                if (surface)
                {
                    card.sprite = surface;
                    card.type = Image.Type.Sliced;
                    card.pixelsPerUnitMultiplier = 4;
                    card.color = Color.white;
                }
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                game.powerButtons[i] = button;
                var symbol = ChoiceText(card.transform, "Symbol", symbols[i], 32, 88, 135);
                symbol.color = Hex(accents[i]);
                var title = ChoiceText(card.transform, "Name", names[i], 14, 65, 88);
                title.fontStyle = FontStyle.Bold;
                ChoiceText(card.transform, "Effect", descriptions[i], 12, 24, 65);
                var key = ChoiceText(card.transform, "Keyboard shortcut", (i + 1).ToString(), 11, 5, 24);
                key.gameObject.SetActive(!EditorUserBuildSettings.activeBuildTarget.ToString().Equals("Android") &&
                                         !EditorUserBuildSettings.activeBuildTarget.ToString().Equals("iOS"));
            }
            game.powerChoice.SetActive(false);
        }

        static Text ChoiceText(Transform parent, string name, string value, int size, float from, float to)
        {
            var area = Rect(name + " area", parent, Vector2.zero, Vector2.right, new Vector2(0, from), new Vector2(0, to));
            var label = Label(name, area, value, size);
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }
    }
}
