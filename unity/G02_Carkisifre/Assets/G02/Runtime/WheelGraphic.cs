using UnityEngine;
using UnityEngine.UI;
namespace G02
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WheelGraphic:MaskableGraphic
    {
        public static readonly Color[] Sectors = {
            StudioTheme.Hex("3573B8"), StudioTheme.Hex("51C8BF"), StudioTheme.Hex("8252AD"),
            StudioTheme.Hex("8BBCE5"), StudioTheme.Hex("E6B25D"), StudioTheme.Hex("4086C9"),
            StudioTheme.Hex("664093"), StudioTheme.Hex("B51830"), StudioTheme.Hex("B51830"),
            StudioTheme.Hex("51C8BF"), StudioTheme.Hex("E6B25D"), StudioTheme.Hex("3573B8")
        };
        private static readonly Color[] CasinoEnamel = {
            StudioTheme.Hex("2361AA"),StudioTheme.Hex("138E97"),StudioTheme.Hex("69429F"),
            StudioTheme.Hex("D39F3C"),StudioTheme.Hex("3D81BC"),StudioTheme.Hex("247B9F"),
            StudioTheme.Hex("533284"),StudioTheme.Hex("A4132D"),StudioTheme.Hex("A4132D"),
            StudioTheme.Hex("138B8A"),StudioTheme.Hex("C79738"),StudioTheme.Hex("3968A2")
        };

        private static readonly Color CasinoLabelInk = StudioTheme.Hex("160E21");
        private static readonly Color CasinoLabelIvory = StudioTheme.Hex("FFF6FF");
        private static readonly Color ChromeShadow = StudioTheme.Hex("465362");
        private static readonly Color ChromeBody = StudioTheme.Hex("A1AFBC");
        private static readonly Color ChromeGlint = StudioTheme.Hex("E5EDF3");
        private static readonly Color BulbRail = StudioTheme.Hex("172331");
        private static readonly Color RailHighlight = StudioTheme.Hex("34485D");
        private static readonly Color BulbSocket = StudioTheme.Hex("536575");
        private static readonly Color BulbCore = StudioTheme.Hex("F4F8FB");
        private static readonly Color BulbGlow = new Color(.76f, .88f, 1f, .26f);
        private static readonly Color ClearBulbGlow = new Color(.76f, .88f, 1f, 0f);
        private static readonly Vector2 LightDirection = new Vector2(-.6f, .8f);
        private static readonly float[] EnamelRadii = { 0f, .38f, .44f, .59f, .74f, .839f, .858f, .875f };
        private static readonly float[] EnamelExposure = { -.32f, -.25f, -.09f, .05f, .09f, .14f, .02f, -.24f };
        private const int RimSegments = 256;
        private const int EnamelSegments = 24;
        private const int BulbSegments = 48;

        private bool casinoStyle;
        public bool CasinoStyle
        {
            get { return casinoStyle; }
            set
            {
                if (casinoStyle == value) return;
                casinoStyle = value;
                if(value)SapphireWheelArtwork.EnsureBezel(rectTransform);
                SetVerticesDirty();
                SetMaterialDirty();
            }
        }

        public override Texture mainTexture { get { return CasinoStyle&&SapphireWheelArtwork.Face!=null?SapphireWheelArtwork.Face:base.mainTexture; } }

        public static Color CasinoLabelColor(int sector)
        {
            return sector==3||sector==10?CasinoLabelInk:CasinoLabelIvory;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float r = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            if (r <= 0f) return;
            Vector2 c = rectTransform.rect.center;
            if (CasinoStyle)
            {
                if(SapphireWheelArtwork.Face!=null){SapphireWheelArtwork.Quad(mesh,rectTransform.rect,color);return;}
                DrawCasinoWheel(mesh, c, r);
                return;
            }
            float sectorRadius = Mathf.Max(0f, r - 16f);
            Disk(mesh,c,r,StudioTheme.GoldShade);Disk(mesh,c,r-3,StudioTheme.Gold);Disk(mesh,c,r-7,StudioTheme.Navy);
            for(int i=0;i<Wheel.Count;i++)for(int j=0;j<12;j++){
                float start = Wheel.StartAngle(i);
                float sweep = Wheel.SweepAngle(i);
                float a=(start+j*sweep/12f+(j==0?.3f:0))*Mathf.Deg2Rad,b=(start+(j+1)*sweep/12f-(j==11?.3f:0))*Mathf.Deg2Rad;int v=mesh.currentVertCount;
                mesh.AddVert(c,Color.Lerp(Sectors[i],Color.white,.22f),Vector2.zero);
                mesh.AddVert(c+Polar(a)*sectorRadius,Sectors[i],Vector2.zero);mesh.AddVert(c+Polar(b)*sectorRadius,Sectors[i],Vector2.zero);mesh.AddTriangle(v,v+1,v+2);
            }
            for(int i=0;i<36;i++){
                Vector2 bulb=c+Polar(i*Mathf.PI*2/36)*(r-11);Disk(mesh,bulb,2.7f,StudioTheme.Gold);Disk(mesh,bulb+new Vector2(-.4f,.5f),1.5f,StudioTheme.Ivory);
            }
        }

        private static void DrawCasinoWheel(VertexHelper mesh, Vector2 center, float radius)
        {
            Color clearChrome = ChromeShadow;
            clearChrome.a = 0f;
            Ring(mesh, center, radius * .997f, radius, ChromeShadow, clearChrome, RimSegments);
            Ring(mesh, center, radius * .992f, radius * .997f, ChromeGlint, ChromeShadow, RimSegments, .24f);
            Ring(mesh, center, radius * .982f, radius * .992f, ChromeBody, ChromeGlint, RimSegments, .26f);
            Ring(mesh, center, radius * .974f, radius * .982f, ChromeShadow, ChromeBody, RimSegments, .25f);
            Ring(mesh, center, radius * .969f, radius * .974f, ChromeGlint, ChromeShadow, RimSegments, .25f);
            Ring(mesh, center, radius * .941f, radius * .969f, BulbRail, RailHighlight, RimSegments, .13f);
            Ring(mesh, center, radius * .914f, radius * .941f, RailHighlight, BulbRail, RimSegments, .1f);
            Ring(mesh, center, radius * .903f, radius * .914f, BulbRail, RailHighlight, RimSegments, .12f);
            Ring(mesh, center, radius * .895f, radius * .903f, ChromeBody, ChromeShadow, RimSegments, .32f);
            Ring(mesh, center, radius * .887f, radius * .895f, ChromeGlint, ChromeBody, RimSegments, .28f);
            Ring(mesh, center, radius * .879f, radius * .887f, ChromeShadow, ChromeGlint, RimSegments, .28f);
            Ring(mesh, center, radius * .875f, radius * .879f, ChromeShadow, ChromeBody, RimSegments, .15f);

            for (int sector = 0; sector < Wheel.Count; sector++)
            {
                float start = Wheel.StartAngle(sector) * Mathf.Deg2Rad;
                float end = start + Wheel.SweepAngle(sector) * Mathf.Deg2Rad;
                DrawEnamel(mesh, center, radius, CasinoEnamel[sector], start, end);
                // A dark recess and two bevel faces give each separator a crisp edge.
                ArcStrip(mesh, center, radius * .32f, radius * .875f, ChromeShadow, ChromeShadow, start - .008f, start + .008f, 1);
                ArcStrip(mesh, center, radius * .32f, radius * .875f, ChromeBody, ChromeBody, start - .0045f, start + .001f, 1, .22f);
                ArcStrip(mesh, center, radius * .32f, radius * .875f, ChromeGlint, ChromeGlint, start + .001f, start + .003f, 1, .18f);
            }

            const int bulbCount = 24;
            for (int bulb = 0; bulb < bulbCount; bulb++)
            {
                float angle = bulb * (Mathf.PI * 2f / bulbCount);
                Vector2 socket = center + Polar(angle) * (radius * .937f);
                Ring(mesh, socket, radius * .021f, radius * .043f, BulbGlow, ClearBulbGlow, BulbSegments);
                Ring(mesh, socket, radius * .018f, radius * .024f, ChromeGlint, BulbSocket, BulbSegments, .3f);
                Ring(mesh, socket, radius * .014f, radius * .018f, BulbCore, ChromeBody, BulbSegments, .14f);
                Ring(mesh, socket, 0f, radius * .014f, Color.white, BulbCore, BulbSegments);
                Ring(mesh, socket + LightDirection * (radius * .004f), 0f, radius * .005f, Color.white, BulbCore, 24);
            }
        }

        private static void DrawEnamel(VertexHelper mesh, Vector2 center, float radius, Color enamel, float start, float end)
        {
            int first = mesh.currentVertCount;
            for (int row = 0; row < EnamelRadii.Length; row++)
            {
                for (int column = 0; column <= EnamelSegments; column++)
                {
                    float across = (float)column / EnamelSegments;
                    float angle = Mathf.Lerp(start, end, across);
                    Vector2 direction = Polar(angle);
                    float dome = Mathf.Sin(across * Mathf.PI);
                    float edgeShade = -.15f * Mathf.Pow(1f - dome, 3f);
                    float reflection = .09f * Mathf.Pow(Mathf.Max(0f, Vector2.Dot(direction, LightDirection)), 6f);
                    Color face = Expose(enamel, EnamelExposure[row] + edgeShade + reflection);
                    mesh.AddVert(center + direction * (radius * EnamelRadii[row]), face, Vector2.zero);
                    if (row == 0 || column == 0) continue;
                    int previous = first + (row - 1) * (EnamelSegments + 1) + column - 1;
                    int current = previous + EnamelSegments + 1;
                    mesh.AddTriangle(previous, current, current + 1);
                    mesh.AddTriangle(previous, current + 1, previous + 1);
                }
            }
        }

        private static Color Expose(Color surface, float amount)
        {
            Color adjusted = amount >= 0f
                ? Color.Lerp(surface, Color.white, amount)
                : Color.Lerp(surface, Color.black, -amount);
            adjusted.a = surface.a;
            return adjusted;
        }

        private static void Ring(VertexHelper mesh, Vector2 center, float inner, float outer,
            Color innerColor, Color outerColor, int segments, float reflection = 0f)
        {
            ArcStrip(mesh, center, inner, outer, innerColor, outerColor, 0f, Mathf.PI * 2f, segments, reflection);
        }

        private static void ArcStrip(VertexHelper mesh, Vector2 center, float inner, float outer,
            Color innerColor, Color outerColor, float start, float end, int segments, float reflection = 0f)
        {
            int first = mesh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                Vector2 point = Polar(Mathf.Lerp(start, end, (float)i / segments));
                float lighting = Vector2.Dot(point, LightDirection);
                float specular = Mathf.Pow(Mathf.Max(0f, lighting), 10f);
                float exposure = reflection * (.35f * lighting + .65f * specular);
                mesh.AddVert(center + point * inner, Expose(innerColor, exposure), Vector2.zero);
                mesh.AddVert(center + point * outer, Expose(outerColor, exposure), Vector2.zero);
                if (i == 0) continue;
                int previous = first + (i - 1) * 2;
                mesh.AddTriangle(previous, previous + 1, previous + 3);
                mesh.AddTriangle(previous, previous + 3, previous + 2);
            }
        }

        private static Vector2 Polar(float a){return new Vector2(Mathf.Sin(a),Mathf.Cos(a));}
        private static void Disk(VertexHelper mesh,Vector2 c,float r,Color color,int segments=96)
        {
            if (r <= 0f) return;
            for(int i=0;i<segments;i++){
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;int v=mesh.currentVertCount;
                mesh.AddVert(c,color,Vector2.zero);mesh.AddVert(c+Polar(a)*r,color,Vector2.zero);mesh.AddVert(c+Polar(b)*r,color,Vector2.zero);mesh.AddTriangle(v,v+1,v+2);
            }
        }
    }
}
