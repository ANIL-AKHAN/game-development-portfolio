using UnityEngine;

namespace LexiconNoir.V01
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SceneFurnitureGraphic : UnityEngine.UI.MaskableGraphic, ICanvasRaycastFilter
    {
        public enum PieceKind { InvitationBox, ServiceDrawer, CashDrawer }

        readonly struct Quad
        {
            public readonly Vector2 A, B, C, D;
            public Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                A = a; B = b; C = c; D = d;
            }
            public Quad Shift(Vector2 offset) => new Quad(A + offset, B + offset, C + offset, D + offset);
        }

        static readonly Quad BoxInnerWood = Points(796, 302, 887, 304, 895, 250, 803, 248);
        static readonly Quad BoxOuterWood = Points(507, 382, 633, 372, 679, 382, 556, 395);
        static readonly Quad BoxRimWood = Points(802, 248, 893, 249, 891, 254, 801, 253);
        static readonly Quad BoxBody = Points(771, 312, 890, 304, 891, 334, 770, 345);
        static readonly Quad ServiceFace = Points(882, 430, 1076, 444, 1072, 500, 882, 487);
        static readonly Quad ServiceFaceWood = Points(836, 470, 1049, 484, 1047, 539, 836, 523);
        static readonly Quad ServiceInsideWood = Points(891, 444, 1060, 451, 1051, 472, 878, 460);
        static readonly Quad CashFace = Points(576, 398, 687, 384, 686, 424, 575, 444);
        static readonly Quad CashInsideWood = Points(793, 309, 871, 307, 856, 317, 782, 314);

        Texture2D painting;
        PieceKind piece;
        Vector2 origin;

        public float Phase { get; private set; }
        public float OpeningAngle => piece == PieceKind.InvitationBox ? 45f * Phase : 0f;
        public Vector2 SlideOffset => SlideTravel * Phase;
        public Vector2 FixedAnchor => piece == PieceKind.InvitationBox ? LidHingeLeft : Front.A;
        public Vector2 MovingEdge => piece == PieceKind.InvitationBox ? LidHingeLeft + LidProjection : Front.A + SlideOffset;
        public override Texture mainTexture => painting ? painting : s_WhiteTexture;

        static Vector2 LidHingeLeft => new Vector2(796, 302);
        static Vector2 LidHingeRight => new Vector2(890, 305);
        Quad Front => piece == PieceKind.ServiceDrawer ? ServiceFace : CashFace;
        Vector2 SlideTravel => piece == PieceKind.ServiceDrawer ? new Vector2(-34, 29)
            : piece == PieceKind.CashDrawer ? new Vector2(-13, 16) : Vector2.zero;
        Vector2 LidProjection
        {
            get
            {
                float radians = OpeningAngle * Mathf.Deg2Rad;
                // The horizontal depth and vertical lift project onto the same painted plane.
                return new Vector2(-23, 15) * Mathf.Cos(radians) + new Vector2(0, -49) * Mathf.Sin(radians);
            }
        }

        public void Initialize(Texture2D roomPainting, PieceKind furniture, Vector2 center)
        {
            painting = roomPainting;
            piece = furniture;
            origin = center;
            SetAllDirty();
        }

        public void SetPhase(float value)
        {
            if (Mathf.Approximately(Phase, value)) return;
            Phase = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            if (!painting) return;
            if (piece == PieceKind.InvitationBox) DrawLid(mesh);
            else DrawDrawer(mesh);
        }

        Quad LidFace => new Quad(LidHingeLeft, LidHingeRight, LidHingeRight + LidProjection, LidHingeLeft + LidProjection);

        void DrawLid(UnityEngine.UI.VertexHelper mesh)
        {
            Quad lid = LidFace;
            bool innerVisible = LidProjection.y < 2;
            var lip = new Vector2(0, 4);
            // The trim travels with the moving edge. The rear edge is the fixed hinge axis.
            var depth = new Quad(lid.D, lid.C, lid.C + lip, lid.D + lip);
            Draw(mesh, depth, BoxRimWood, new Color32(139, 86, 58, 255));
            Draw(mesh, lid, innerVisible ? BoxInnerWood : BoxOuterWood, Color.white);

            if (innerVisible)
            {
                Vector2 offset = LidProjection * .19f;
                var hingeShade = new Quad(lid.A, lid.B, lid.B + offset, lid.A + offset);
                Draw(mesh, hingeShade, BoxRimWood, new Color32(66, 27, 14, 115), new Color32(66, 27, 14, 0));
            }
            else
            {
                Vector2 seam = LidProjection.normalized * 1.2f;
                Draw(mesh, new Quad(lid.D - seam, lid.C - seam, lid.C, lid.D), BoxRimWood, Color.white);
            }
        }

        void DrawDrawer(UnityEngine.UI.VertexHelper mesh)
        {
            bool service = piece == PieceKind.ServiceDrawer;
            Quad frame = Front;
            Quad front = frame.Shift(SlideOffset);
            Quad lining = service ? ServiceInsideWood : CashInsideWood;

            if (Phase > 0)
            {
                if (!service)
                    Draw(mesh, frame, lining, new Color32(60, 44, 38, 255));

                var floor = new Quad(frame.A, frame.B, front.B, front.A);
                Draw(mesh, floor, lining, new Color32(127, 94, 77, 255), new Color32(209, 166, 139, 255));

                Vector2 innerRise = new Vector2(1, -Mathf.Min(5f, SlideOffset.y * .28f));
                var side = new Quad(frame.B, front.B, front.C, frame.C);
                Draw(mesh, side, lining, new Color32(126, 88, 66, 255), new Color32(82, 56, 43, 255));
                Draw(mesh, new Quad(frame.B + innerRise, front.B + innerRise, front.B, frame.B), lining,
                    new Color32(177, 145, 117, 255), new Color32(124, 90, 67, 255));
                Draw(mesh, new Quad(frame.A + innerRise, frame.A, front.A, front.A + innerRise), lining,
                    new Color32(144, 104, 77, 255));

                var shadow = new Quad(front.D, front.C, front.C + new Vector2(0, 5), front.D + new Vector2(0, 5));
                Draw(mesh, shadow, lining, new Color32(32, 19, 15, 95), new Color32(32, 19, 15, 0));
            }

            Draw(mesh, front, service ? ServiceFaceWood : CashFace, Color.white);
        }

        void Draw(UnityEngine.UI.VertexHelper mesh, Quad shape, Quad source, Color shade) =>
            Draw(mesh, shape, source, shade, shade);

        void Draw(UnityEngine.UI.VertexHelper mesh, Quad shape, Quad source, Color top, Color bottom)
        {
            int index = mesh.currentVertCount;
            AddVertex(mesh, shape.A, source.A, top);
            AddVertex(mesh, shape.B, source.B, top);
            AddVertex(mesh, shape.C, source.C, bottom);
            AddVertex(mesh, shape.D, source.D, bottom);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }

        void AddVertex(UnityEngine.UI.VertexHelper mesh, Vector2 point, Vector2 sample, Color shade)
        {
            Vector2 delta = point - origin;
            var uv = new Vector2(sample.x / painting.width, 1f - sample.y / painting.height);
            mesh.AddVert(new Vector3(delta.x, -delta.y), color * shade, uv);
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera camera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, camera, out var local)) return false;
            var point = origin + new Vector2(local.x, -local.y);
            if (piece == PieceKind.InvitationBox)
                return Contains(BoxBody, point) || Contains(LidFace, point);
            Quad frame = Front;
            Quad front = frame.Shift(SlideOffset);
            return Contains(front, point) || Contains(frame, point) || (Phase > 0 && Contains(new Quad(frame.A, frame.B, front.B, front.A), point));
        }

        static Quad Points(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy) =>
            new Quad(new Vector2(ax, ay), new Vector2(bx, by), new Vector2(cx, cy), new Vector2(dx, dy));

        static bool Contains(Quad quad, Vector2 point)
        {
            float ab = Cross(quad.B - quad.A, point - quad.A);
            float bc = Cross(quad.C - quad.B, point - quad.B);
            float cd = Cross(quad.D - quad.C, point - quad.C);
            float da = Cross(quad.A - quad.D, point - quad.D);
            return (ab >= 0 && bc >= 0 && cd >= 0 && da >= 0) || (ab <= 0 && bc <= 0 && cd <= 0 && da <= 0);
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
