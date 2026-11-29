using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ExpandedRoomMotionGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        Texture2D painting;
        Vector2 size, origin;
        Vector2[] points;
        readonly List<int> triangles = new List<int>();
        float uvAngle;
        ExpandedRoomMotionTileRect tile;
        ExpandedRoomMotionPolygon[] hitPolygons;
        bool softLight;
        ExpandedRoomMotionEllipse ellipse;
        public override Texture mainTexture => painting ? painting : s_WhiteTexture;
        public IReadOnlyList<Vector2> Outline => points;
        public Vector2 CoordinateSize => size;
        public Vector2 Origin => origin;
        public float UvAngle => uvAngle;
        public ExpandedRoomMotionTileRect CropRect => tile;
        public bool IsSoftLight => softLight;

        public void Initialize(Texture2D texture, Vector2 dimensions, Vector2 pivot, Vector2[] normalizedPoints)
        {
            painting = texture; size = dimensions; origin = pivot;
            // Resting artwork is transparent but must retain its uGUI raycast geometry.
            canvasRenderer.cullTransparentMesh = false;
            points = (Vector2[])normalizedPoints.Clone();
            triangles.Clear();
            SetAllDirty();
        }
        public void SetTile(ExpandedRoomMotionTileRect crop, ExpandedRoomMotionPolygon[] silhouettes)
        {
            tile = crop; hitPolygons = silhouettes;
            if (painting) painting.wrapMode = TextureWrapMode.Clamp;
            SetVerticesDirty();
        }
        public void SetSoftLight(Vector2[] outline)
        {
            softLight = true;
            // The calibrated outline bounds refer to the glass core, not the lamp body.
            Vector2 lo = outline[0], hi = outline[0];
            foreach (var p in outline) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            ellipse = new ExpandedRoomMotionEllipse { center = (lo + hi) * .5f, radius = (hi - lo) * .5f };
            SetVerticesDirty();
        }
        public void SetSpin(float angle, ExpandedRoomMotionEllipse shape)
        {
            if (Mathf.Approximately(uvAngle, angle) && ellipse == shape) return;
            uvAngle = angle; ellipse = shape; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!painting || points == null) return;
            if (softLight) { PopulateLight(vh); return; }
            if (tile != null)
            {
                if (ellipse != null) { PopulateSpin(vh); return; }
                AddVertex(vh, new Vector2(tile.x, tile.y), 1);
                AddVertex(vh, new Vector2(tile.x + tile.w, tile.y), 1);
                AddVertex(vh, new Vector2(tile.x + tile.w, tile.y + tile.h), 1);
                AddVertex(vh, new Vector2(tile.x, tile.y + tile.h), 1);
                vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
                return;
            }
            if (triangles.Count == 0) Triangulate();
            foreach (var point in points) AddVertex(vh, point, 1);
            for (int i = 0; i < triangles.Count; i += 3) vh.AddTriangle(triangles[i], triangles[i + 1], triangles[i + 2]);
        }
        void PopulateSpin(VertexHelper vh)
        {
            // A filled ellipse keeps a stable wheel/record footprint while only its source UVs rotate.
            const int segments = 96;
            AddVertex(vh, ellipse.center, 1);
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments;
                AddVertex(vh, ellipse.center + Vector2.Scale(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), ellipse.radius), 1);
                if (i > 0) vh.AddTriangle(0, i, i + 1);
            }
        }
        void PopulateLight(VertexHelper vh)
        {
            const int segments = 64, rings = 10;
            AddVertex(vh, ellipse.center, .7f);
            for (int ring = 1; ring <= rings; ring++)
            {
                float r = ring / (float)rings;
                float feather = .7f * (1 - r * r) * (1 - r * r);
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2 / segments;
                    AddVertex(vh, ellipse.center + Vector2.Scale(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), ellipse.radius) * r, feather);
                    int current = 1 + (ring - 1) * segments + i;
                    int next = 1 + (ring - 1) * segments + (i + 1) % segments;
                    if (ring == 1) vh.AddTriangle(0, current, next);
                    else
                    {
                        vh.AddTriangle(current - segments, current, next);
                        vh.AddTriangle(current - segments, next, next - segments);
                    }
                }
            }
        }
        void AddVertex(VertexHelper vh, Vector2 point, float alpha)
        {
            var uvPoint = point;
            if (!softLight && ellipse != null && Mathf.Abs(uvAngle) > .00001f)
            {
                float radians = -uvAngle * Mathf.Deg2Rad, c = Mathf.Cos(radians), s = Mathf.Sin(radians);
                var p = point - ellipse.center;
                p = new Vector2(p.x / ellipse.radius.x, p.y / ellipse.radius.y);
                uvPoint = ellipse.center + Vector2.Scale(new Vector2(c * p.x - s * p.y, s * p.x + c * p.y), ellipse.radius);
            }
            Vector2 uv = tile == null ? new Vector2(uvPoint.x, 1 - uvPoint.y) :
                new Vector2((uvPoint.x - tile.x) / tile.w, 1 - (uvPoint.y - tile.y) / tile.h);
            var tint = color; tint.a *= alpha;
            vh.AddVert(new Vector3(point.x * size.x - origin.x, origin.y - point.y * size.y), tint, uv);
        }
        void Triangulate()
        {
            triangles.Clear();
            var remaining = new List<int>();
            float area = 0;
            for (int i = 0; i < points.Length; i++) { remaining.Add(i); area += Cross(points[i], points[(i + 1) % points.Length]); }
            float sign = area >= 0 ? 1 : -1;
            int guard = points.Length * points.Length;
            while (remaining.Count > 2 && guard-- > 0)
            {
                bool clipped = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], d = remaining[(i + 1) % remaining.Count];
                    if (Cross(points[b] - points[a], points[d] - points[b]) * sign <= 1e-10f) continue;
                    bool contains = false;
                    foreach (int index in remaining)
                    {
                        if (index == a || index == b || index == d) continue;
                        var p = points[index];
                        if (Cross(points[b] - points[a], p - points[a]) * sign >= -1e-10f &&
                            Cross(points[d] - points[b], p - points[b]) * sign >= -1e-10f &&
                            Cross(points[a] - points[d], p - points[d]) * sign >= -1e-10f) { contains = true; break; }
                    }
                    if (contains) continue;
                    triangles.Add(a); triangles.Add(b); triangles.Add(d);
                    remaining.RemoveAt(i); clipped = true; break;
                }
                if (!clipped) throw new System.InvalidOperationException("Motion silhouette must be a simple nondegenerate polygon.");
            }
        }
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (points == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var local)) return false;
            Vector2 p = new Vector2((local.x + origin.x) / size.x, (origin.y - local.y) / size.y);
            if (hitPolygons != null)
            {
                foreach (var polygon in hitPolygons)
                    if (HitsOutline(polygon.points, p, screenPoint, eventCamera)) return true;
                return false;
            }
            return HitsOutline(points, p, screenPoint, eventCamera);
        }
        bool HitsOutline(Vector2[] outline, Vector2 p, Vector2 screenPoint, Camera eventCamera)
        {
            bool hit = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                var a = outline[i]; var b = outline[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) hit = !hit;
            }
            if (hit) return true;
            const float toleranceSquared = 10 * 10;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = ScreenPoint(outline[j], eventCamera), b = ScreenPoint(outline[i], eventCamera);
                Vector2 edge = b - a;
                float t = edge.sqrMagnitude > .00001f
                    ? Mathf.Clamp01(Vector2.Dot(screenPoint - a, edge) / edge.sqrMagnitude) : 0;
                if ((screenPoint - (a + edge * t)).sqrMagnitude <= toleranceSquared) return true;
            }
            return false;
        }
        Vector2 ScreenPoint(Vector2 point, Camera eventCamera) => RectTransformUtility.WorldToScreenPoint(eventCamera,
            rectTransform.TransformPoint(new Vector3(point.x * size.x - origin.x, origin.y - point.y * size.y, 0)));
    }
}
