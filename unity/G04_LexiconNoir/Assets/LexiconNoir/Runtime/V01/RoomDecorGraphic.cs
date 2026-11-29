using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoomDecorGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        Texture texture;
        Vector2[] vertices, texcoords;
        int[] triangles;
        Vector2[][] outlines;
        public override Texture mainTexture => texture ? texture : s_WhiteTexture;

        internal void Initialize(RoomDecorMotion.Source source, RoomDecorPolygon[] shapes,
            Vector2 worldSize, Vector2 pivot, bool clean, float sampleBand)
        {
            texture = source.Texture;
            canvasRenderer.cullTransparentMesh = false;
            outlines = new Vector2[shapes.Length][];
            var positions = new List<Vector2>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            for (int shapeIndex = 0; shapeIndex < shapes.Length; shapeIndex++)
            {
                var polygon = shapes[shapeIndex].points;
                var local = new Vector2[polygon.Length];
                var px = new Vector2[polygon.Length];
                for (int i = 0; i < polygon.Length; i++)
                {
                    px[i] = Vector2.Scale(polygon[i], worldSize);
                    local[i] = new Vector2(px[i].x - pivot.x, pivot.y - px[i].y);
                }
                outlines[shapeIndex] = local;
                var offset = positions.Count;
                float winding = Mathf.Sign(Area(px));
                for (int i = 0; i < polygon.Length; i++)
                {
                    positions.Add(local[i]);
                    var sample = px[i];
                    if (clean)
                    {
                        var previous = px[(i + px.Length - 1) % px.Length];
                        var following = px[(i + 1) % px.Length];
                        var incoming = (sample - previous).normalized;
                        var outgoing = (following - sample).normalized;
                        // Sampling is beyond the painted outline. The interior of this
                        // patch is normally occluded by the rigid foreground silhouette.
                        var n1 = new Vector2(incoming.y, -incoming.x) * winding;
                        var n2 = new Vector2(outgoing.y, -outgoing.x) * winding;
                        var direction = (n1 + n2).normalized;
                        if (direction.sqrMagnitude < .01f) direction = n1;
                        float projection = Mathf.Max(.3f, Vector2.Dot(direction, n1));
                        sample += direction * Mathf.Min(sampleBand / projection, sampleBand * 2);
                    }
                    uvs.Add(source.Uv(sample));
                }
                Triangulate(local, offset, indices);
            }
            vertices = positions.ToArray(); texcoords = uvs.ToArray(); triangles = indices.ToArray();
            color = new Color(1, 1, 1, 0);
            SetAllDirty();
        }
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            if (vertices == null) return;
            for (int i = 0; i < vertices.Length; i++) helper.AddVert(vertices[i], color, texcoords[i]);
            for (int i = 0; i < triangles.Length; i += 3) helper.AddTriangle(triangles[i], triangles[i + 1], triangles[i + 2]);
        }
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (outlines == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var p)) return false;
            foreach (var shape in outlines) if (Inside(shape, p)) return true;
            return false;
        }
        static bool Inside(Vector2[] shape, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
            {
                var a = shape[j]; var b = shape[i];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }
        static float Area(Vector2[] p)
        {
            float a = 0;
            for (int i = 0; i < p.Length; i++) a += Cross(p[i], p[(i + 1) % p.Length]);
            return a * .5f;
        }
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static void Triangulate(Vector2[] points, int offset, List<int> output)
        {
            float sign = Mathf.Sign(Area(points));
            if (Mathf.Abs(Area(points)) < .001f) throw new InvalidOperationException("Dekor silueti sıfır alanlı.");
            var remaining = new List<int>();
            for (int i = 0; i < points.Length; i++) remaining.Add(i);
            int guard = points.Length * points.Length;
            while (remaining.Count > 2 && guard-- > 0)
            {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                    if (Cross(points[b] - points[a], points[c] - points[b]) * sign <= .00001f) continue;
                    bool contains = false;
                    foreach (int q in remaining)
                    {
                        if (q == a || q == b || q == c) continue;
                        var p = points[q];
                        if (Cross(points[b] - points[a], p - points[a]) * sign >= -.00001f &&
                            Cross(points[c] - points[b], p - points[b]) * sign >= -.00001f &&
                            Cross(points[a] - points[c], p - points[c]) * sign >= -.00001f) { contains = true; break; }
                    }
                    if (contains) continue;
                    output.Add(offset + a); output.Add(offset + b); output.Add(offset + c);
                    remaining.RemoveAt(i); found = true; break;
                }
                if (!found) throw new InvalidOperationException("Dekor silueti basit bir çokgen olmalı.");
            }
            if (remaining.Count > 2) throw new InvalidOperationException("Dekor silueti üçgenlenemedi.");
        }
    }
}
