using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace G03.Runtime
{
    internal static class RetroUI
    {
        // Semantic roles matching the selected retro gray-panel, green-pitch concept.
        public static readonly Color Background = Hex(0x303536);
        public static readonly Color Surface = Hex(0x42474B);
        public static readonly Color Rim = Hex(0xBFC4C6);
        public static readonly Color Ink = Hex(0xFAFAFA);
        public static readonly Color Muted = Hex(0xDBE1DF);
        public static readonly Color Action = Hex(0xF5CF61);
        public static readonly Color OnAction = Hex(0x202520);
        public static readonly Color Home = Hex(0x76273B);
        public static readonly Color Away = Hex(0x254F91);
        public static readonly Color Pitch = Hex(0x3C743D);
        private static Font font;

        public static Color Hex(uint rgb)
        { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f); }

        // Position coordinates use a top-left origin and fractions of the parent safe area.
        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(x, 1 - y - h);
            rt.anchorMax = new Vector2(x + w, 1 - y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color fill)
        {
            var rt = Rect(name, parent, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = fill;
            return image;
        }

        public static Image Bevel(Transform parent, string name, float x, float y, float w, float h, Color fill)
        {
            var frame = Panel(parent, name, x, y, w, h, Rim);
            var inner = Panel(frame.transform, "Inset", 0, 0, 1, 1, fill);
            inner.rectTransform.offsetMin = new Vector2(2, 3);
            inner.rectTransform.offsetMax = new Vector2(-2, -2);
            inner.raycastTarget = false;
            return frame;
        }

        public static Text Label(Transform parent, string text, float x, float y, float w, float h,
            int size = 20, Color? color = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var rt = Rect("Text", parent, x, y, w, h);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.color = color ?? Ink;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }

        public static Button Button(Transform parent, string text, float x, float y, float w, float h,
            UnityAction action, bool primary = false, int size = 20)
        {
            var image = Bevel(parent, text, x, y, w, h, primary ? Action : Surface);
            Label(image.transform, text, .04f, .04f, .92f, .92f, size, primary ? OnAction : Ink);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var colors = button.colors;
            colors.highlightedColor = new Color(.9f, .9f, .9f);
            colors.pressedColor = new Color(.65f, .65f, .65f);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        public static Image Meter(Transform parent, string title, float x, float y, float w, float value)
        {
            var panel = Bevel(parent, title, x, y, w, .06f, Surface);
            Label(panel.transform, title, .05f, .08f, .55f, .84f, 15, Ink, TextAnchor.MiddleLeft);
            Panel(panel.transform, "Track", .61f, .24f, .34f, .52f, Background);
            var fill = Panel(panel.transform, "Fill", .61f, .24f, .34f * Mathf.Clamp01(value), .52f, Action);
            return fill;
        }
    }
}
