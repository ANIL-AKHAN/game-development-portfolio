using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    /// <summary>Procedural map decoration only; navigation and unlock rules live elsewhere.</summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
    public sealed class CaseMapGraphic : UnityEngine.UI.MaskableGraphic
    {
        public bool node;
        bool selected, active, solved, locked;
        Vector2[] points = System.Array.Empty<Vector2>();
        static readonly Color Surface = new Color32(36, 73, 90, 255);
        static readonly Color Line = new Color32(140, 168, 172, 255);

        public void SetNode(bool isSelected, bool isActive, bool isSolved, bool isLocked)
        {
            node = true; selected = isSelected; active = isActive; solved = isSolved; locked = isLocked;
            SetVerticesDirty();
        }

        public void SetPath(Vector2[] value) { points = value; SetVerticesDirty(); }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();
            if (node)
            {
                var center = rectTransform.rect.center;
                float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f - 6;
                Disc(vh, center, radius, locked ? new Color32(34, 53, 64, 255) : Surface);
                Ring(vh, center, radius, 2, selected ? RoomApplication.Accent : Line);
                if (selected) Ring(vh, center, radius + 6, 2.5f, RoomApplication.Accent);
                else if (active || solved) Ring(vh, center, radius - 5, 1, active ? RoomApplication.Accent : Line);
                return;
            }
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 from = points[i - 1], delta = points[i] - from;
                float length = delta.magnitude;
                if (length < 1) continue;
                if (Mathf.Abs(delta.y) > 1)
                {
                    // The row-turn runs outside the labels rather than through the case name/status.
                    float direction = from.x >= 0 ? 1 : -1;
                    float edge = direction > 0 ? rectTransform.rect.xMax - 3 : rectTransform.rect.xMin + 3;
                    var upper = new Vector2(edge, from.y); var lower = new Vector2(edge, points[i].y);
                    Dashed(vh, from + Vector2.right * direction * 40, upper);
                    Dashed(vh, upper, lower);
                    Dashed(vh, lower, points[i] + Vector2.right * direction * 40);
                }
                else { var direction = delta / length; Dashed(vh, from + direction * 40, points[i] - direction * 40); }
            }
        }

        void Dashed(UnityEngine.UI.VertexHelper vh, Vector2 from, Vector2 to)
        {
            var delta = to - from; float length = delta.magnitude;
            if (length < .1f) return;
            var direction = delta / length; var side = new Vector2(-direction.y, direction.x) * 1.3f;
            for (float at = 0; at < length; at += 14)
            {
                var a = from + direction * at; var b = from + direction * Mathf.Min(at + 6, length);
                Quad(vh, a - side, a + side, b + side, b - side, new Color(Line.r, Line.g, Line.b, .55f));
            }
        }

        void Disc(UnityEngine.UI.VertexHelper vh, Vector2 center, float radius, Color tint)
        {
            const int count = 64;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count, b = (i + 1) * Mathf.PI * 2 / count;
                int index = vh.currentVertCount;
                vh.AddVert(center, tint * color, Vector2.zero);
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, tint * color, Vector2.zero);
                vh.AddVert(center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, tint * color, Vector2.zero);
                vh.AddTriangle(index, index + 1, index + 2);
            }
        }

        void Ring(UnityEngine.UI.VertexHelper vh, Vector2 center, float radius, float width, Color tint)
        {
            const int count = 64;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count, b = (i + 1) * Mathf.PI * 2 / count;
                var x = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var y = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                Quad(vh, center + x * radius, center + x * (radius - width), center + y * (radius - width), center + y * radius, tint);
            }
        }

        void Quad(UnityEngine.UI.VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int index = vh.currentVertCount;
            vh.AddVert(a, tint * color, Vector2.zero); vh.AddVert(b, tint * color, Vector2.zero);
            vh.AddVert(c, tint * color, Vector2.zero); vh.AddVert(d, tint * color, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2); vh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
