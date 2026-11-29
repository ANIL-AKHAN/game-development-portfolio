using System;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StudyFurnitureGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        Texture texture;
        Action<VertexHelper> populate;
        Func<Vector2, bool> hit;

        public override Texture mainTexture => texture ? texture : s_WhiteTexture;

        internal void Initialize(Texture source, Action<VertexHelper> draw, Func<Vector2, bool> accepts)
        {
            texture = source;
            populate = draw;
            hit = accepts;
            raycastTarget = accepts != null;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            populate?.Invoke(vertices);
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) =>
            hit != null &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var point) &&
            hit(point + StudyFurnitureMotion.LayerOrigin);
    }

    // The study is painted in perspective. Project these two shallow mechanisms into
    // its existing image plane, with the original art as the material on each face.
    sealed class StudyFurnitureMotion
    {
        internal static readonly Vector2 LayerOrigin = new Vector2(-62, 36);
        internal static readonly Vector2 DrawerTravel = new Vector2(-14, -26);
        internal const float CabinetAngle = 85f;
        internal const float RightHinge = 254f;

        const float Seam = 126f;
        const float Top = -4f;
        const float Bottom = -150f;
        const float Thickness = 5f;
        static readonly Vector2 DepthProjection = new Vector2(-.25f, -.22f);
        static readonly Vector2 DrawerTopLeft = new Vector2(4, -2);
        static readonly Vector2 DrawerTopRight = new Vector2(253, -13);
        static readonly Vector2 DrawerBottomRight = new Vector2(253, -70);
        static readonly Vector2 DrawerBottomLeft = new Vector2(4, -57);
        static readonly Color WarmEdge = new Color32(155, 76, 38, 255);
        static readonly Color DarkEdge = new Color32(83, 35, 25, 255);

        readonly RectTransform root;
        readonly Sprite first, second;
        readonly StudyFurnitureGraphic depth, face, otherFace;
        float phase = -1;
        float sine, cosine = 1;

        internal static StudyFurnitureMotion Create(RoomProp owner)
        {
            var primary = owner.moving.GetComponent<UnityEngine.UI.Image>();
            var secondary = owner.secondary ? owner.secondary.GetComponent<UnityEngine.UI.Image>() : null;
            bool cabinet = owner.kind == MotionKind.Cabinet;
            if (!primary || !primary.sprite || (cabinet && (!secondary || !secondary.sprite)))
                return null;

            return new StudyFurnitureMotion(owner.transform, primary, secondary, cabinet);
        }

        StudyFurnitureMotion(Transform owner, UnityEngine.UI.Image primary, UnityEngine.UI.Image secondary, bool cabinet)
        {
            first = primary.sprite;
            second = secondary ? secondary.sprite : null;
            root = NewLayer(owner, "Furniture surfaces");
            primary.raycastTarget = false;
            primary.enabled = false;
            if (secondary)
            {
                secondary.raycastTarget = false;
                secondary.enabled = false;
            }

            if (cabinet)
            {
                Add("Fixed left trim", first.texture, DrawFixedLeft, null);
                Add("Fixed right trim", second.texture, DrawFixedRight, null);
                depth = Add("Cabinet depth and shadows", null, DrawCabinetDepth, null);
                face = Add("Painted doors and touch surface", first.texture, DrawLeftPaint, HitCabinet);
                otherFace = Add("Right door paint", second.texture, DrawRightPaint, null);
            }
            else
            {
                Add("Fixed drawer casing", first.texture, DrawFixedDrawer, null);
                depth = Add("Drawer well and rails", null, DrawDrawerDepth, null);
                face = Add("Moving drawer front", first.texture, DrawDrawerFace, HitDrawer);
            }
        }

        static RectTransform NewLayer(Transform parent, string name)
        {
            var layer = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            layer.anchorMin = layer.anchorMax = new Vector2(0, 1);
            layer.pivot = new Vector2(0, 1);
            layer.anchoredPosition = LayerOrigin;
            layer.sizeDelta = new Vector2(425, 260);
            return layer;
        }

        StudyFurnitureGraphic Add(string name, Texture texture, Action<VertexHelper> draw, Func<Vector2, bool> hit)
        {
            var layer = NewLayer(root, name);
            layer.anchoredPosition = Vector2.zero;
            var graphic = layer.gameObject.AddComponent<StudyFurnitureGraphic>();
            graphic.Initialize(texture, draw, hit);
            return graphic;
        }

        internal void SetPhase(float value)
        {
            if (value == phase) return;
            phase = value;
            float angle = phase * CabinetAngle * Mathf.Deg2Rad;
            sine = Mathf.Sin(angle);
            cosine = Mathf.Cos(angle);
            depth.SetVerticesDirty();
            face.SetVerticesDirty();
            if (otherFace) otherFace.SetVerticesDirty();
        }

        Vector2 Project(Vector2 point, bool left)
        {
            float hinge = left ? 3f : RightHinge;
            float distance = point.x - hinge;
            return new Vector2(hinge + distance * cosine, point.y) + DepthProjection * (Mathf.Abs(distance) * sine);
        }

        Vector2 EdgeOffset(bool left) =>
            (new Vector2(left ? sine : -sine, 0) - DepthProjection * cosine) * Thickness;

        bool ShowsLeftInterior => cosine + DepthProjection.x * sine < 0;

        void DrawFixedLeft(VertexHelper v)
        {
            PaintRect(v, first, 0, 0, Top, 145, 0);
            PaintRect(v, first, 0, 0, -151, 145, Bottom);
            PaintRect(v, first, 0, 0, Bottom, 3, Top);
        }

        void DrawFixedRight(VertexHelper v)
        {
            PaintRect(v, second, 146, 145, Top, 291, 0);
            PaintRect(v, second, 146, 145, -151, 291, Bottom);
            PaintRect(v, second, 146, RightHinge, Bottom, 291, Top);
        }

        void DrawLeftPaint(VertexHelper v)
        {
            if (ShowsLeftInterior)
            {
                Vector2 offset = EdgeOffset(true);
                // Sample the original plain wood in the inset, away from the handle.
                Quad(v, Project(new Vector2(3, Bottom), true) + offset, Project(new Vector2(Seam, Bottom), true) + offset,
                    Project(new Vector2(Seam, Top), true) + offset, Project(new Vector2(3, Top), true) + offset,
                    new Color32(173, 139, 124, 255), Uv(first, 0, new Vector2(30, -120)), Uv(first, 0, new Vector2(88, -120)),
                    Uv(first, 0, new Vector2(88, -26)), Uv(first, 0, new Vector2(30, -26)));
            }
            else PaintDoor(v, first, 0, 3, Seam, true);

            // Both pieces of the right handle travel with the right door.
            PaintDoor(v, first, 0, Seam, 145.5f, false);
        }

        void DrawRightPaint(VertexHelper v) => PaintDoor(v, second, 146, 145.5f, RightHinge, false);

        void DrawCabinetDepth(VertexHelper v)
        {
            if (phase <= 0) return;
            var shadow = new Color32(35, 18, 16, (byte)(75 * phase));
            Flat(v, new Vector2(3, Bottom), new Vector2(23, Bottom), new Vector2(36, Top), new Vector2(3, Top), shadow);
            Flat(v, new Vector2(RightHinge - 28, Bottom), new Vector2(RightHinge, Bottom),
                new Vector2(RightHinge, Top), new Vector2(RightHinge - 17, Top), shadow);
            DrawDoorEdge(v, true);
            DrawDoorEdge(v, false);
        }

        void DrawDoorEdge(VertexHelper v, bool left)
        {
            float hinge = left ? 3f : RightHinge;
            var hingeTop = new Vector2(hinge, Top);
            var edgeTop = Project(new Vector2(Seam, Top), left);
            var edgeBottom = Project(new Vector2(Seam, Bottom), left);
            var offset = EdgeOffset(left) * Mathf.Clamp01(phase * 10f);
            Flat(v, hingeTop, edgeTop, edgeTop + offset, hingeTop + offset, WarmEdge);
            Flat(v, edgeBottom, edgeBottom + offset, edgeTop + offset, edgeTop, DarkEdge);
        }

        void DrawFixedDrawer(VertexHelper v)
        {
            PaintRect(v, first, 0, 0, -77, DrawerTopLeft.x, 0);
            PaintRect(v, first, 0, DrawerTopRight.x, -77, 293, 0);
            Paint(v, first, 0, DrawerTopLeft, DrawerTopRight, new Vector2(DrawerTopRight.x, 0), new Vector2(DrawerTopLeft.x, 0), Vector2.zero);
            Paint(v, first, 0, new Vector2(DrawerBottomLeft.x, -77), new Vector2(DrawerBottomRight.x, -77), DrawerBottomRight, DrawerBottomLeft, Vector2.zero);
        }

        void DrawDrawerDepth(VertexHelper v)
        {
            if (phase <= 0) return;
            Vector2 offset = DrawerTravel * phase;
            Vector2 lip = Vector2.up * (4 * phase);
            var well = new Color32(54, 29, 22, 255);
            var back = new Color32(35, 21, 20, 255);

            // The well and the runners reach back to the same cabinet opening.
            Flat(v, DrawerBottomLeft, DrawerBottomRight, DrawerTopRight, DrawerTopLeft, back);
            Flat(v, DrawerTopLeft + offset, DrawerTopRight + offset, DrawerTopRight + lip, DrawerTopLeft + lip, well);
            Flat(v, DrawerTopLeft + offset, DrawerTopLeft + offset + Vector2.right * 6, DrawerTopLeft + lip + Vector2.right * 6, DrawerTopLeft + lip, WarmEdge);
            Flat(v, DrawerTopRight + offset - Vector2.right * 5, DrawerTopRight + offset, DrawerTopRight + lip, DrawerTopRight + lip - Vector2.right * 5, DarkEdge);
            Flat(v, DrawerTopLeft + offset, DrawerTopRight + offset, DrawerTopRight + offset + lip, DrawerTopLeft + offset + lip, WarmEdge);
            Flat(v, DrawerBottomRight + offset, DrawerBottomRight, DrawerTopRight, DrawerTopRight + offset, DarkEdge);
        }

        void DrawDrawerFace(VertexHelper v) =>
            Paint(v, first, 0, DrawerBottomLeft, DrawerBottomRight, DrawerTopRight, DrawerTopLeft, DrawerTravel * phase);

        bool HitCabinet(Vector2 point)
        {
            if (point.x >= 3 && point.x <= RightHinge && point.y >= Bottom && point.y <= Top) return true;
            return HitDoor(point, true, ShowsLeftInterior ? EdgeOffset(true) : Vector2.zero) ||
                   HitDoor(point, false, Vector2.zero);
        }

        bool HitDoor(Vector2 point, bool left, Vector2 offset)
        {
            float hinge = left ? 3f : RightHinge;
            return InQuad(point - offset, Project(new Vector2(hinge, Bottom), left), Project(new Vector2(Seam, Bottom), left),
                Project(new Vector2(Seam, Top), left), Project(new Vector2(hinge, Top), left));
        }

        bool HitDrawer(Vector2 point) =>
            InQuad(point - DrawerTravel * phase, DrawerBottomLeft, DrawerBottomRight, DrawerTopRight, DrawerTopLeft) ||
            InQuad(point, DrawerBottomLeft, DrawerBottomRight, DrawerTopRight, DrawerTopLeft);

        static bool InQuad(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float ab = Cross(b - a, p - a);
            float bc = Cross(c - b, p - b);
            float cd = Cross(d - c, p - c);
            float da = Cross(a - d, p - d);
            return (ab >= 0 && bc >= 0 && cd >= 0 && da >= 0) || (ab <= 0 && bc <= 0 && cd <= 0 && da <= 0);
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        void PaintDoor(VertexHelper v, Sprite sprite, float origin, float left, float right, bool leftDoor)
        {
            var a = new Vector2(left, Bottom);
            var b = new Vector2(right, Bottom);
            var c = new Vector2(right, Top);
            var d = new Vector2(left, Top);
            Quad(v, Project(a, leftDoor), Project(b, leftDoor), Project(c, leftDoor), Project(d, leftDoor),
                Color.white, Uv(sprite, origin, a), Uv(sprite, origin, b), Uv(sprite, origin, c), Uv(sprite, origin, d));
        }

        static void PaintRect(VertexHelper v, Sprite sprite, float origin, float left, float bottom, float right, float top) =>
            Paint(v, sprite, origin, new Vector2(left, bottom), new Vector2(right, bottom),
                new Vector2(right, top), new Vector2(left, top), Vector2.zero);

        static void Paint(VertexHelper v, Sprite sprite, float origin, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 offset) =>
            Quad(v, a + offset, b + offset, c + offset, d + offset, Color.white,
                Uv(sprite, origin, a), Uv(sprite, origin, b), Uv(sprite, origin, c), Uv(sprite, origin, d));

        static Vector2 Uv(Sprite sprite, float origin, Vector2 p)
        {
            Rect source = sprite.textureRect;
            float x = Mathf.Clamp((p.x - origin) * 2, 0, source.width);
            float y = Mathf.Clamp(source.height + p.y * 2, 0, source.height);
            return new Vector2((source.x + x) / sprite.texture.width, (source.y + y) / sprite.texture.height);
        }

        static void Flat(VertexHelper v, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color) =>
            Quad(v, a, b, c, d, color, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);

        static void Quad(VertexHelper v, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color,
            Vector2 uva, Vector2 uvb, Vector2 uvc, Vector2 uvd)
        {
            int index = v.currentVertCount;
            v.AddVert(a - LayerOrigin, color, uva);
            v.AddVert(b - LayerOrigin, color, uvb);
            v.AddVert(c - LayerOrigin, color, uvc);
            v.AddVert(d - LayerOrigin, color, uvd);
            v.AddTriangle(index, index + 1, index + 2);
            v.AddTriangle(index, index + 2, index + 3);
        }
    }
}
