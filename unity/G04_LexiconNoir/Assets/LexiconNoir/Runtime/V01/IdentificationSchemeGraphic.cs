using UnityEngine;

namespace LexiconNoir.V01
{
    // An explicitly labelled comparison diagram. It never paints over the real source photograph.
    [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
    public sealed class IdentificationSchemeGraphic : UnityEngine.UI.MaskableGraphic
    {
        public bool SailKnown { get; private set; }
        public bool SailMark { get; private set; }
        public bool BaseKnown { get; private set; }
        public int GrooveCount { get; private set; }
        static readonly Color Ink = new Color32(132, 98, 57, 255);
        static readonly Color Fill = new Color32(246, 225, 183, 255);
        public void Configure(bool sailKnown, bool sailMark, bool baseKnown, int grooves)
        { SailKnown = sailKnown; SailMark = sailKnown && sailMark; BaseKnown = baseKnown; GrooveCount = baseKnown ? Mathf.Clamp(grooves, 0, 2) : 0; raycastTarget = false; SetVerticesDirty(); }
        Vector2 Point(float x, float y) => new Vector2(rectTransform.rect.xMin + x * rectTransform.rect.width, rectTransform.rect.yMin + y * rectTransform.rect.height);
        static void Quad(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int start = mesh.currentVertCount; mesh.AddVert(a, color, Vector2.zero); mesh.AddVert(b, color, Vector2.zero); mesh.AddVert(c, color, Vector2.zero); mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }
        static void Line(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
        { var normal = new Vector2(-(b - a).y, (b - a).x).normalized * width / 2; Quad(mesh, a - normal, a + normal, b + normal, b - normal, color); }
        void Polygon(UnityEngine.UI.VertexHelper mesh, params Vector2[] vertices)
        {
            int first = mesh.currentVertCount; foreach (var vertex in vertices) mesh.AddVert(vertex, Fill, Vector2.zero);
            for (int i = 1; i + 1 < vertices.Length; i++) mesh.AddTriangle(first, first + i, first + i + 1);
            for (int i = 0; i < vertices.Length; i++) Line(mesh, vertices[i], vertices[(i + 1) % vertices.Length], 2, Ink);
        }
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            Polygon(mesh, Point(.17f, .31f), Point(.83f, .31f), Point(.74f, .21f), Point(.27f, .21f));
            Line(mesh, Point(.24f, .275f), Point(.77f, .275f), 1, Ink);
            Line(mesh, Point(.51f, .31f), Point(.51f, .81f), 2.4f, Ink);
            Polygon(mesh, Point(.48f, .76f), Point(.48f, .36f), Point(.27f, .36f));
            Polygon(mesh, Point(.55f, .76f), Point(.76f, .36f), Point(.55f, .36f));
            Polygon(mesh, Point(.78f, .60f), Point(.89f, .36f), Point(.78f, .36f));
            Polygon(mesh, Point(.35f, .15f), Point(.65f, .15f), Point(.65f, .10f), Point(.35f, .10f));
            Line(mesh, Point(.41f, .21f), Point(.39f, .15f), 2, Ink); Line(mesh, Point(.60f, .21f), Point(.62f, .15f), 2, Ink);
            if (SailKnown && SailMark) Polygon(mesh, Point(.38f, .53f), Point(.405f, .50f), Point(.38f, .47f), Point(.355f, .50f));
            if (!SailKnown)
            {
                // A neutral inspection patch; the UI labels this region with a question mark.
                var center = Point(.385f, .51f); float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .10f;
                for (int i = 0; i < 20; i++) { float a = i * Mathf.PI * 2 / 20, b = (i + 1) * Mathf.PI * 2 / 20; Line(mesh, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, 1, Ink); }
            }
            if (BaseKnown)
                for (int i = 0; i < GrooveCount; i++) { float x = .5f + (i - (GrooveCount - 1) / 2f) * .10f; Line(mesh, Point(x, .10f), Point(x, .055f), 3, Ink); }
        }
    }
}
