using UnityEngine;
using UnityEngine.UI;

namespace G02
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WheelHubGraphic : MaskableGraphic
    {
        private static readonly Color Face = StudioTheme.Hex("364E66");
        private static readonly Color Shade = StudioTheme.Hex("172331");
        private static readonly Color Chrome = StudioTheme.Hex("A1AFBC");
        private static readonly Color Glint = StudioTheme.Hex("E5EDF3");
        private static readonly Color Groove = StudioTheme.Hex("465362");
        private static readonly Vector2 LightDirection = new Vector2(-.6f, .8f);
        public override Texture mainTexture { get { return SapphireWheelArtwork.Hub!=null?SapphireWheelArtwork.Hub:base.mainTexture; } }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(SapphireWheelArtwork.Hub!=null){SapphireWheelArtwork.Quad(mesh,rectTransform.rect,color);return;}
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            if (radius <= 0) return;
            Vector2 center = rectTransform.rect.center;
            Band(mesh, center, 0, radius * .63f, Face, Face);
            Band(mesh, center, radius * .63f, radius * .86f, Face, Shade);
            Band(mesh, center, radius * .86f, radius * .89f, Shade, Groove);
            Band(mesh, center, radius * .89f, radius * .91f, Groove, Glint);
            Band(mesh, center, radius * .91f, radius * .94f, Glint, Chrome);
            Band(mesh, center, radius * .94f, radius * .97f, Chrome, Groove);
            Band(mesh, center, radius * .97f, radius * .995f, Glint, Chrome);
            Color clearChrome = Chrome;
            clearChrome.a = 0;
            Band(mesh, center, radius * .995f, radius, Chrome, clearChrome);
        }

        private static void Band(VertexHelper mesh, Vector2 center, float inner, float outer, Color inside, Color outside)
        {
            const int segments = 256;
            int first = mesh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float reflection = Mathf.Pow(Mathf.Max(0, Vector2.Dot(radial, LightDirection)), 6);
                Color innerColor = inner == 0 ? inside : Color.Lerp(inside, Glint, reflection * .1f);
                Color outerColor = Color.Lerp(outside, Glint, reflection * .18f);
                innerColor.a = inside.a;
                outerColor.a = outside.a;
                mesh.AddVert(center + radial * inner, innerColor, Vector2.zero);
                mesh.AddVert(center + radial * outer, outerColor, Vector2.zero);
                if (i == 0) continue;
                int index = first + (i - 1) * 2;
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index + 2, index + 1, index + 3);
            }
        }
    }
}
