using System;
using UnityEngine;

namespace LexiconNoir.V01
{
    // Small, resolution-independent detail illustrations. They never replace the room or source artwork.
    public sealed class MechanicDiagramGraphic : UnityEngine.UI.MaskableGraphic
    {
        public int kind, offset, turns, markedHole = -1, strip = -1;
        public int[] values;
        public string[] route;
        UnityEngine.UI.VertexHelper mesh;
        Rect bounds;
        static Color Ink => new Color32(44, 57, 57, 255);
        static Color Gold => new Color32(209, 128, 30, 255);
        static Color Sheet => new Color32(250, 233, 196, 255);
        Vector2 P(float x, float y) => new Vector2(bounds.xMin + x * bounds.width, bounds.yMin + y * bounds.height);
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear(); mesh = vh; bounds = rectTransform.rect;
            switch (kind)
            {
                case 1:
                    Circle(P(.16f, .72f), 18, Ink, false); Line(P(.16f, .72f), P(.16f, .83f), 2, Ink); Line(P(.16f, .72f), P(.23f, .72f), 2, Ink);
                    Box(.38f, .58f, .92f, .88f, Sheet, Ink); Arrow(P(.27f, .72f), P(.37f, .72f), Gold);
                    Box(.06f, .13f, .28f, .42f, Sheet, Ink); Arrow(P(.32f, .27f), P(.48f, .27f), Gold); Box(.53f, .13f, .92f, .42f, Sheet, Ink);
                    for (int i = 0; i < 3; i++) Line(P(.58f, .21f + i * .07f), P(.86f, .21f + i * .07f), 1, new Color32(129, 109, 79, 180));
                    break;
                case 2: Tags(); break;
                case 3: Route(); break;
                case 4:
                    Box(.07f, .10f, .45f, .94f, Sheet, Ink); Box(.55f, .10f, .93f, .94f, Sheet, Gold);
                    for (int i = 0; i < 5; i++) { float y = .2f + i * .11f; Line(P(.12f, y), P(.40f, y), 2, Ink); Line(P(.60f, y), P(.88f, y), 2, Ink); }
                    Box(.59f, .72f, .89f, .88f, new Color32(240, 191, 104, 255), Gold); break;
                case 5:
                    Box(.06f, .10f, .40f, .90f, Sheet, Ink); Box(.60f, .10f, .94f, .90f, Sheet, Ink);
                    Line(P(.12f, .70f), P(.34f, .70f), 2, Ink); Line(P(.66f, .70f), P(.88f, .70f), 2, Ink);
                    Arrow(P(.43f, .5f), P(.57f, .5f), Gold);
                    Circle(P(.23f, .40f), 18, Gold, false); Circle(P(.77f, .40f), 18, Gold, false); break;
                case 7: Circuit(); break;
            }
        }
        void Tags()
        {
            var center = P(.5f, .50f); float width = bounds.width * .72f, height = Mathf.Min(bounds.height * .56f, width * .50f);
            var shape = new[] { new Vector2(-.5f, -.5f), new Vector2(.40f, -.5f), new Vector2(.5f, -.29f), new Vector2(.5f, .29f), new Vector2(.40f, .5f), new Vector2(-.5f, .5f) };
            Vector2 At(Vector2 point, bool moving)
            {
                point = new Vector2(point.x * width, point.y * height);
                if (moving) { float angle = turns * Mathf.PI * .5f; point = new Vector2(point.x * Mathf.Cos(angle) - point.y * Mathf.Sin(angle), point.x * Mathf.Sin(angle) + point.y * Mathf.Cos(angle)); point.x += offset * bounds.width / 100f; }
                return center + point;
            }
            Polygon(Array.ConvertAll(shape, p => At(p, false)), new Color32(207, 181, 137, 170));
            for (int i = 0; i < shape.Length; i++) Line(At(shape[i], false), At(shape[(i + 1) % shape.Length], false), 3, Ink);
            for (int i = 0; i < shape.Length; i++) Line(At(shape[i], true), At(shape[(i + 1) % shape.Length], true), 3, Gold);
            int a = values != null && values.Length >= 2 ? values[0] : 20, b = values != null && values.Length >= 2 ? values[1] : 45;
            Vector2 h0 = At(new Vector2(a / 100f - .5f, 0), false), h1 = At(new Vector2(b / 100f - .5f, 0), true);
            Circle(h0, 12, Ink, false); Circle(h1, 12, Gold, false); Line(h0, h1, 1, new Color32(96, 81, 55, 160));
            if (markedHole >= 0) { var marked = markedHole == 0 ? h0 : h1; Circle(marked, 20, markedHole == 1 ? Gold : new Color32(168, 69, 48, 255), false); Line(marked + Vector2.left * 24, marked + Vector2.right * 24, 1, Gold); Line(marked + Vector2.down * 24, marked + Vector2.up * 24, 1, Gold); }
        }
        void Route()
        {
            var ids = new[] { "service", "corridor", "cabinet", "outside" };
            var positions = new[] { P(.14f, .69f), P(.50f, .69f), P(.86f, .69f), P(.50f, .18f) };
            for (int i = 0; i < 2; i++) Line(positions[i], positions[i + 1], 1, new Color32(130, 120, 90, 150));
            for (int i = 0; route != null && i + 1 < route.Length; i++)
            {
                int from = Array.IndexOf(ids, route[i]), to = Array.IndexOf(ids, route[i + 1]); if (from >= 0 && to >= 0) Arrow(positions[from], positions[to], Gold);
            }
            for (int i = 0; i < ids.Length; i++)
            {
                bool selected = route != null && Array.IndexOf(route, ids[i]) >= 0; Circle(positions[i], 22, Sheet, true); Circle(positions[i], 22, selected ? Gold : Ink, false);
                if (i == 0) { BoxAt(positions[i], 16, 21, Ink); Line(positions[i] + new Vector2(-5, 4), positions[i] + new Vector2(5, 4), 1, Sheet); }
                else if (i == 1) { Line(positions[i] + new Vector2(-12, -8), positions[i] + new Vector2(12, -8), 2, Ink); Line(positions[i] + new Vector2(-12, 8), positions[i] + new Vector2(12, 8), 2, Ink); }
                else if (i == 2) { BoxAt(positions[i], 24, 25, Ink); Line(positions[i] + Vector2.down * 12, positions[i] + Vector2.up * 12, 1, Sheet); }
                else { Line(positions[i] + new Vector2(-8, -8), positions[i] + new Vector2(8, 8), 2, Ink); Line(positions[i] + new Vector2(8, -8), positions[i] + new Vector2(-8, 8), 2, Ink); }
            }
        }
        void Circuit()
        {
            var source = P(.12f, .65f); var contact = P(.5f, .65f); var motor = P(.88f, .65f);
            Arrow(source, contact, Ink); Arrow(contact, motor, Ink);
            foreach (var point in new[] { source, contact, motor }) { Circle(point, 23, Sheet, true); Circle(point, 23, Ink, false); }
            Polygon(new[] { source + new Vector2(3, 16), source + new Vector2(-9, 0), source + new Vector2(1, 0), source + new Vector2(-4, -16), source + new Vector2(10, 3), source + new Vector2(1, 3) }, Gold);
            Line(contact + new Vector2(-13, -3), contact + new Vector2(10, strip == 1 ? 10 : -3), 4, Ink);
            if (strip == 1) { var point = contact + new Vector2(7, 4); BoxAt(point, 9, 30, Gold); }
            else Box(.38f, .10f, .60f, .25f, Gold, Ink);
            Circle(motor, 10, Gold, false); for (int i = 0; i < 8; i++) { float angle = i * Mathf.PI / 4; var delta = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)); Line(motor + delta * 10, motor + delta * 17, 3, Ink); }
        }
        void Box(float x0, float y0, float x1, float y1, Color fill, Color line)
        {
            var points = new[] { P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1) }; Polygon(points, fill); for (int i = 0; i < 4; i++) Line(points[i], points[(i + 1) % 4], 1.5f, line);
        }
        void BoxAt(Vector2 center, float width, float height, Color fill) => Polygon(new[] { center + new Vector2(-width / 2, -height / 2), center + new Vector2(width / 2, -height / 2), center + new Vector2(width / 2, height / 2), center + new Vector2(-width / 2, height / 2) }, fill);
        void Arrow(Vector2 from, Vector2 to, Color value) { Line(from, to, 3, value); var direction = (to - from).normalized; var cross = new Vector2(-direction.y, direction.x); Polygon(new[] { to, to - direction * 10 + cross * 5, to - direction * 10 - cross * 5 }, value); }
        void Line(Vector2 from, Vector2 to, float width, Color value) { var d = to - from; if (d.sqrMagnitude < .001f) return; var n = new Vector2(-d.y, d.x).normalized * width * .5f; Polygon(new[] { from + n, to + n, to - n, from - n }, value); }
        void Circle(Vector2 center, float radius, Color value, bool fill)
        {
            const int count = 40;
            for (int i = 0; i < count; i++) { float a = i * Mathf.PI * 2 / count, b = (i + 1) * Mathf.PI * 2 / count; var p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius; var q = center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius; if (fill) Polygon(new[] { center, p, q }, value); else Line(p, q, 2, value); }
        }
        void Polygon(Vector2[] points, Color value)
        {
            int start = mesh.currentVertCount; foreach (var point in points) mesh.AddVert(new Vector3(point.x, point.y), value, Vector2.zero); for (int i = 1; i + 1 < points.Length; i++) mesh.AddTriangle(start, start + i, start + i + 1);
        }
    }
}
