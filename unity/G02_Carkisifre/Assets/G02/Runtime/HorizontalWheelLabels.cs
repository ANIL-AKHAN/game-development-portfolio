using UnityEngine;
using UnityEngine.UI;

namespace G02
{
    public sealed class HorizontalWheelLabels : MonoBehaviour
    {
        private RectTransform[] labels;
        private Canvas canvas;

        public void Configure(Font font)
        {
            canvas = GetComponentInParent<Canvas>();
            var disk = (RectTransform)transform;
            float diameter = Mathf.Min(disk.rect.width, disk.rect.height);
            labels = new RectTransform[Wheel.Count];
            for (int i = 0; i < Wheel.Count; i++)
            {
                var label = new GameObject("Wheel label " + i, typeof(RectTransform), typeof(Text));
                label.transform.SetParent(transform, false);
                var rect = (RectTransform)label.transform;
                float angle = Wheel.CenterAngle(i) * Mathf.Deg2Rad;
                float orbit = diameter * .35f;
                float width = 2 * orbit * Mathf.Sin(Wheel.SweepAngle(i) * Mathf.Deg2Rad * .5f) * .94f;
                rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
                rect.pivot = Vector2.one * .5f;
                rect.sizeDelta = new Vector2(Mathf.Max(16, width), 28);
                rect.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * orbit;
                var text = label.GetComponent<Text>();
                text.font = font;
                text.text = Wheel.Label(i);
                text.fontSize = Mathf.Clamp(Mathf.RoundToInt(diameter / (Wheel.IsBankrupt(i) ? 30 : 22)), 8, 18);
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = Wheel.IsBankrupt(i) ? 6 : 8;
                text.resizeTextMaxSize = text.fontSize;
                text.alignment = TextAnchor.MiddleCenter;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.color = WheelGraphic.CasinoLabelColor(i);
                text.raycastTarget = false;
                labels[i] = rect;
            }
            Align();
        }

        private void LateUpdate() { Align(); }

        public void Align()
        {
            if (labels == null) return;
            Quaternion horizontal = canvas == null ? Quaternion.identity : canvas.transform.rotation;
            foreach (var label in labels)
                if (label != null) label.rotation = horizontal;
        }
    }
}
