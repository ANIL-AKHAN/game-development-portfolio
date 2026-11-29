using System;
using G03.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Runtime
{
    // Code-native 2D sprites with a receiving-player-to-goal perspective.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PitchGraphic : MaskableGraphic, IPointerDownHandler, IDragHandler,
        IPointerUpHandler, IEndDragHandler, IInitializePotentialDragHandler
    {
        public CareerSession Session;
        public Func<bool> CanAim;
        public Func<bool> AnimationPaused;
        public Action<Point2> Shoot;
        public Point2 Pull { get; private set; }
        public bool Dragging { get; private set; }
        private int pointerId;
        private Point2 start;
        private VertexHelper mesh;
        private readonly Actor[] actors = new Actor[4];
        private ShotVisualState motion;
        private double resultAge;
        private static readonly Color LineColor = RetroUI.Hex(0xE2E8D7);
        public override Texture mainTexture { get { return RetroPitchArt.Atlas; } }

        // Shared by input and rendering: zooming the camera cannot change the intended shot.
        public Vector2 Project(Point2 point)
        {
            Rect r = rectTransform.rect;
            Point2 p = GoalCamera.Project(point, Session != null ? Session.PositionIndex : 0);
            return new Vector2(r.xMin + (float)p.x * r.width, r.yMin + (float)p.y * r.height);
        }

        private Point2 Unproject(Vector2 local)
        {
            Rect r = rectTransform.rect;
            return GoalCamera.Unproject(new Point2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height),
                Session != null ? Session.PositionIndex : 0);
        }

        private Point2 EventPoint(PointerEventData e)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out local);
            return Unproject(local);
        }

        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData e)
        {
            if (Dragging || Session == null || Session.Shot == null || !CanAim() || e.button != PointerEventData.InputButton.Left) return;
            Point2 p = EventPoint(e);
            // Touch area includes a generous radius around the small visual ball.
            if ((Project(p) - Project(Session.Shot.Position)).magnitude > 38) return;
            pointerId = e.pointerId;
            start = p;
            Pull = new Point2();
            Dragging = true;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Dragging || e.pointerId != pointerId) return;
            Pull = GoalCamera.AimPull(EventPoint(e) - start, Session.PositionIndex);
            SetVerticesDirty();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!Dragging || e.pointerId != pointerId) return;
            Pull = GoalCamera.AimPull(EventPoint(e) - start, Session.PositionIndex);
            Point2 shot = Pull;
            bool valid = CanAim();
            CancelAim();
            if (valid) Shoot(shot);
        }

        public void OnEndDrag(PointerEventData e) { if (Dragging && e.pointerId == pointerId) CancelAim(); }
        public void CancelAim() { Dragging = false; Pull = new Point2(); SetVerticesDirty(); }
        protected override void OnDisable() { CancelAim(); base.OnDisable(); }

        private void Update()
        {
            if (Session != null && Session.Shot != null && Session.Shot.Outcome != ShotOutcome.None &&
                (AnimationPaused == null || !AnimationPaused())) resultAge += Time.unscaledDeltaTime;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); mesh = vh;
            if (rectTransform.rect.width <= 0 || rectTransform.rect.height <= 0) return;
            // Fill the cropped camera view, rather than fitting an entire small pitch into a frame.
            Point2 cameraOrigin = CareerSession.OriginFor(Session != null ? Session.PositionIndex : 0);
            double nearX = cameraOrigin.x - .12 * (ShotSimulation.GoalX - cameraOrigin.x);
            // Subdivide the ground so texture depth follows the perspective without a diagonal UV seam.
            for (int row = 0; row < 20; row++)
                for (int col = 0; col < 8; col++)
                {
                    double x1 = nearX + (150 - nearX) * row / 20, x2 = nearX + (150 - nearX) * (row + 1) / 20;
                    double y1 = -50 + 164.0 * col / 8, y2 = -50 + 164.0 * (col + 1) / 8;
                    float u1 = (float)(((x1 + 50) / 200 * 511 + .5) / 1024);
                    float u2 = (float)(((x2 + 50) / 200 * 511 + .5) / 1024);
                    float v1 = (float)(((y1 + 50) / 164 * 511 + .5) / 1024);
                    float v2 = (float)(((y2 + 50) / 164 * 511 + .5) / 1024);
                    TexturedQuad(Project(new Point2(x1,y1)),Project(new Point2(x2,y1)),
                        Project(new Point2(x2,y2)),Project(new Point2(x1,y2)),new Rect(u1,v1,u2-u1,v2-v1),Color.white);
                }
            DrawStadiumEdge();
            FieldBox(0, 0, ShotSimulation.GoalX, 64);
            FieldBox(56, 8, ShotSimulation.GoalX, 56);
            FieldBox(78, 18, ShotSimulation.GoalX, 46);
            Disc(Project(new Point2(68, 32)), 1.8f, LineColor);
            for (int i = 0; i < 48; i++)
            {
                double a = Math.PI / 2 + i * Math.PI / 48;
                double b = Math.PI / 2 + (i + 1) * Math.PI / 48;
                Point2 first = new Point2(68 + Math.Cos(a) * 17, 32 + Math.Sin(a) * 17);
                Point2 second = new Point2(68 + Math.Cos(b) * 17, 32 + Math.Sin(b) * 17);
                if (first.x <= 56 && second.x <= 56) Segment(Project(first), Project(second), 2, LineColor);
            }
            DrawGoalNet();

            ShotSimulation shot = Session != null ? Session.Shot : null;
            motion = ShotMotion.Sample(shot, resultAge);
            double time = shot != null ? shot.Time + resultAge : 0;
            Point2 origin = CareerSession.OriginFor(Session != null ? Session.PositionIndex : 0);
            // Painter's order: higher screen feet are drawn first. Props have no collision behavior.
            int cameraPosition = Session != null ? Session.PositionIndex : 0;
            Point2 leftRunner = GoalCamera.Unproject(new Point2(.2,.45),cameraPosition);
            Point2 rightRunner = GoalCamera.Unproject(new Point2(.8,.52),cameraPosition);
            actors[0] = new Actor(leftRunner + new Point2(Math.Sin(time*1.7)*1.5,Math.Cos(time*1.7)*.5),1,false);
            actors[1] = new Actor(rightRunner + new Point2(Math.Sin(time*1.7+2)*1.5,Math.Cos(time*1.7+2)*.5),1,false);
            actors[2] = new Actor(new Point2(ShotSimulation.GoalX, ShotSimulation.KeeperY(shot != null ? shot.Time : 0)), 2, false);
            // Keep the enlarged striker's feet just behind the ground-plane ball.
            double activeX = origin.x - 1.2 + .3 * motion.approach;
            double activeDepth = (activeX-origin.x)/(ShotSimulation.GoalX-origin.x);
            actors[3] = new Actor(new Point2(activeX,origin.y+(32-origin.y)*activeDepth+.2),0,true);
            for (int i = 0; i < actors.Length - 1; i++)
                for (int j = i + 1; j < actors.Length; j++)
                    if (Project(actors[i].position).y < Project(actors[j].position).y)
                    { Actor swap = actors[i]; actors[i] = actors[j]; actors[j] = swap; }
            foreach (Actor actor in actors) Player(actor, time);
            DrawGoalFrame();
            Point2 ball = Session != null && Session.Shot != null ? Session.Shot.Position : origin;
            if (Dragging && Pull.Length > 1.2)
            {
                Point2 direction = Pull * (-1 / Pull.Length);
                double length = 12 + ShotSimulation.PowerFromPull(Pull) * 22;
                for (int i = 0; i < 9; i++)
                    Segment(Project(ball + direction * (length * i / 9)),
                        Project(ball + direction * (length * (i + .55) / 9)), 2.5f, RetroUI.Action);
                Vector2 tip = Project(ball + direction * length);
                Vector2 axis = (tip - Project(ball)).normalized;
                Vector2 side = new Vector2(-axis.y, axis.x);
                Quad(tip, tip - axis * 11 + side * 5, tip - axis * 8, tip - axis * 11 - side * 5, RetroUI.Action);
            }
            Vector2 ballScreen = Project(ball);
            if (shot != null && shot.Outcome == ShotOutcome.Saved)
            {
                float scale = ActorScale(2);
                Vector2 held = Project(new Point2(ShotSimulation.GoalX, ShotSimulation.KeeperY(shot.Time))) + new Vector2(0, 17 * scale);
                ballScreen = Vector2.Lerp(ballScreen, held, (float)motion.recovery);
            }
            Ellipse(ballScreen + new Vector2(2, -2), 6, 2.6f, new Color(0, 0, 0, .3f));
            Disc(ballScreen, 5.2f, RetroUI.Hex(0xCED4CC));
            Disc(ballScreen + new Vector2(-.7f, .7f), 4.3f, Color.white);
            Disc(ballScreen, 1.6f, RetroUI.Background);
            Disc(ballScreen + new Vector2(3, 1.8f), 1.1f, RetroUI.Background);
            Disc(ballScreen + new Vector2(-2.3f, -2.2f), 1, RetroUI.Background);
        }

        private struct Actor
        {
            public Point2 position;
            public int kit;
            public bool active;
            public Actor(Point2 p, int k, bool a) { position = p; kit = k; active = a; }
        }

        private void Player(Actor actor, double time)
        {
            Vector2 p = Project(actor.position);
            float scale = ActorScale(actor.kit);
            if (actor.kit == 2 && motion.diveVisible)
            {
                DrawKeeperDive(scale);
                return;
            }
            Ellipse(p + new Vector2(4, -1), 12 * scale, 3.5f * scale, new Color(.05f, .1f, .03f, .30f));
            if (actor.active) EllipseRing(p, 14 * scale, 5 * scale, RetroUI.Action);
            int frame = actor.active ? motion.playerFrame : actor.kit == 2 ? motion.keeperFrame : ShotMotion.RunFrame(time);
            Vector2 corner = p - new Vector2(RetroPitchArt.SpriteWidth / 2f, RetroPitchArt.FootPadding) * scale;
            Vector2 size = new Vector2(RetroPitchArt.SpriteWidth, RetroPitchArt.SpriteHeight) * scale;
            TexturedQuad(corner, corner + new Vector2(size.x, 0), corner + size, corner + new Vector2(0, size.y),
                RetroPitchArt.SpriteUV(actor.kit, frame), Color.white);
            if (actor.active)
            {
                Vector2 top = p + new Vector2(0, 35 * scale);
                Quad(top, top + new Vector2(-3, 5), top + new Vector2(3, 5), top, RetroUI.Action);
            }
        }

        private float ActorScale(int kit)
        {
            float baseScale = Mathf.Clamp(rectTransform.rect.width / 355f, .8f, 1.8f);
            return baseScale * (kit == 0 ? 1.7f : kit == 1 ? 1.45f : 1.25f);
        }

        private void DrawKeeperDive(float scale)
        {
            Vector2 start = Project(motion.keeperStart);
            Vector2 target = Project(motion.keeperTarget);
            Vector2 initialHands = start + new Vector2(0, 17 * scale);
            Vector2 direction = (target - initialHands).normalized;
            if (direction.sqrMagnitude < .01f) direction = Vector2.down;
            Vector2 hand = Vector2.Lerp(initialHands, target, (float)motion.dive);
            Vector2 restingHands = Project(new Point2(ShotSimulation.GoalX,
                ShotSimulation.KeeperY(Session.Shot.Time))) + new Vector2(0, 17 * scale);
            hand = Vector2.Lerp(hand, restingHands, (float)motion.recovery);
            Vector2 body = hand - direction * (27 * scale);
            EllipseAlong(body + new Vector2(2, -2), direction, 22 * scale, 4 * scale, new Color(.03f, .08f, .02f, .32f));
            float angle = Mathf.Atan2(direction.y, direction.x);
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            Vector2 anchor = new Vector2(58, 24);
            Vector2 a = Rotated(-anchor * scale, c, s) + hand;
            Vector2 b = Rotated((new Vector2(RetroPitchArt.SpriteWidth, 0) - anchor) * scale, c, s) + hand;
            Vector2 d = Rotated((new Vector2(0, RetroPitchArt.SpriteHeight) - anchor) * scale, c, s) + hand;
            Vector2 top = Rotated((new Vector2(RetroPitchArt.SpriteWidth, RetroPitchArt.SpriteHeight) - anchor) * scale, c, s) + hand;
            TexturedQuad(a, b, top, d, RetroPitchArt.SpriteUV(2, motion.keeperFrame), Color.white);
        }

        private static Vector2 Rotated(Vector2 p, float c, float s)
        { return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); }

        private void EllipseAlong(Vector2 p, Vector2 axis, float width, float height, Color color)
        {
            Vector2 side = new Vector2(-axis.y, axis.x);
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10;
                Quad(p, p + axis * (Mathf.Cos(a) * width) + side * (Mathf.Sin(a) * height),
                    p + axis * (Mathf.Cos(b) * width) + side * (Mathf.Sin(b) * height), p, color);
            }
        }

        private void DrawStadiumEdge()
        {
            FieldQuad(101, -20, 117, 84, RetroUI.Hex(0x46544B));
            FieldQuad(101, -20, 103, 84, new Color(.06f, .10f, .04f, .25f));
            // Narrow original stadium boards and a pixel crowd beyond the goal line.
            for (int i = -2; i < 18; i++)
            {
                Color panel = i % 2 == 0 ? RetroUI.Hex(0x34484A) : RetroUI.Hex(0x46544B);
                FieldQuad(101, i * 5, 104, i * 5 + 4.7, panel);
                Segment(Project(new Point2(101.3, i * 5 + 1)), Project(new Point2(101.3, i * 5 + 3.5)), 1.3f, RetroUI.Muted);
            }
            for (int row = 0; row < 3; row++)
                for (int col = -2; col < 35; col++)
                {
                    Vector2 p = Project(new Point2(107 + row * 3, col * 2.5 + row));
                    Color shirt = (row + col) % 3 == 0 ? RetroUI.Home : (row + col) % 3 == 1 ? RetroUI.Muted : RetroUI.Away;
                    Quad(p, p + new Vector2(4, 0), p + new Vector2(4, 5), p + new Vector2(0, 5), shirt);
                    Disc(p + new Vector2(2, 7), 1.8f, RetroUI.Hex(0xC79C75));
                }
        }

        private void GoalPoints(out Vector2 a, out Vector2 b, out Vector2 c, out Vector2 d, out Vector2 lift)
        {
            a = Project(new Point2(ShotSimulation.GoalX, ShotSimulation.GoalBottom));
            b = Project(new Point2(ShotSimulation.GoalX, ShotSimulation.GoalTop));
            c = Project(new Point2(ShotSimulation.GoalX + 7, ShotSimulation.GoalTop));
            d = Project(new Point2(ShotSimulation.GoalX + 7, ShotSimulation.GoalBottom));
            float scale = rectTransform.rect.width / 408f;
            lift = new Vector2(0, 42) * scale;
        }

        private void DrawGoalNet()
        {
            Vector2 a, b, c, d, lift;
            GoalPoints(out a, out b, out c, out d, out lift);
            Quad(a + new Vector2(5, -3), b + new Vector2(5, -3), c + new Vector2(5, -3), d + new Vector2(5, -3), new Color(0, 0, 0, .16f));
            NetPanel(d, c, c + lift, d + lift, 12, 4);
            NetPanel(a + lift, b + lift, c + lift, d + lift, 12, 4);
            NetPanel(a, d, d + lift, a + lift, 4, 4);
        }

        private void NetPanel(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int across, int deep)
        {
            Color net = new Color(.82f, .88f, .77f, .85f);
            Quad(a, b, c, d, new Color(.30f, .42f, .29f, .20f));
            for (int i = 0; i <= across; i++)
                Segment(Vector2.Lerp(a, b, i / (float)across), Vector2.Lerp(d, c, i / (float)across), 1f, net);
            for (int i = 0; i <= deep; i++)
                Segment(Vector2.Lerp(a, d, i / (float)deep), Vector2.Lerp(b, c, i / (float)deep), 1f, net);
        }

        private void DrawGoalFrame()
        {
            Vector2 a, b, c, d, lift;
            GoalPoints(out a, out b, out c, out d, out lift);
            Segment(d, d + lift, 2, RetroUI.Hex(0xAAB5AA));
            Segment(c, c + lift, 2, RetroUI.Hex(0xAAB5AA));
            Segment(d + lift, c + lift, 2, RetroUI.Hex(0xC7D3C8));
            Segment(a + new Vector2(2, -1), a + lift + new Vector2(2, -1), 4, new Color(0, 0, 0, .3f));
            Segment(a, a + lift, 3.5f, Color.white);
            Segment(b, b + lift, 3.5f, Color.white);
            Segment(a + lift, b + lift, 3.5f, Color.white);
        }

        private void FieldBox(double x1, double y1, double x2, double y2)
        {
            Vector2 a = Project(new Point2(x1, y1)), b = Project(new Point2(x2, y1));
            Vector2 c = Project(new Point2(x2, y2)), d = Project(new Point2(x1, y2));
            Segment(a, b, 1.8f, LineColor); Segment(b, c, 1.8f, LineColor);
            Segment(c, d, 1.8f, LineColor); Segment(d, a, 1.8f, LineColor);
        }

        private void FieldQuad(double x1, double y1, double x2, double y2, Color color)
        { Quad(Project(new Point2(x1, y1)), Project(new Point2(x2, y1)), Project(new Point2(x2, y2)), Project(new Point2(x1, y2)), color); }

        private void Segment(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * width / 2;
            Quad(a - n, b - n, b + n, a + n, color);
        }

        private void Ring(Vector2 p, float radius, Color color)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                Segment(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                    p + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, 1.4f, color);
            }
        }

        private void EllipseRing(Vector2 p, float width, float height, Color color)
        {
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16;
                Segment(p + new Vector2(Mathf.Cos(a) * width, Mathf.Sin(a) * height),
                    p + new Vector2(Mathf.Cos(b) * width, Mathf.Sin(b) * height), 1.8f, color);
            }
        }

        private void Ellipse(Vector2 p, float width, float height, Color color)
        {
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10;
                Quad(p, p + new Vector2(Mathf.Cos(a) * width, Mathf.Sin(a) * height),
                    p + new Vector2(Mathf.Cos(b) * width, Mathf.Sin(b) * height), p, color);
            }
        }

        private void Disc(Vector2 p, float radius, Color color)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6;
                Quad(p, p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                    p + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, p, color);
            }
        }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int first = mesh.currentVertCount;
            Vector2 white = RetroPitchArt.WhiteUV;
            mesh.AddVert(a, color, white); mesh.AddVert(b, color, white);
            mesh.AddVert(c, color, white); mesh.AddVert(d, color, white);
            mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void TexturedQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Rect uv, Color color)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(a, color, new Vector2(uv.xMin, uv.yMin));
            mesh.AddVert(b, color, new Vector2(uv.xMax, uv.yMin));
            mesh.AddVert(c, color, new Vector2(uv.xMax, uv.yMax));
            mesh.AddVert(d, color, new Vector2(uv.xMin, uv.yMax));
            mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
