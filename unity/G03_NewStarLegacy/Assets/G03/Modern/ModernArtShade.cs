using UnityEngine;
using UnityEngine.UI;
namespace G03.Modern
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ModernArtShade : MaskableGraphic
    {
        public float TopAlpha=.04f,BottomAlpha=1;
        protected override void Awake(){base.Awake();useLegacyMeshGeneration=false;raycastTarget=false;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Rect r=rectTransform.rect;Color bottom=ModernApplication.Bg,top=bottom;
            bottom.a=BottomAlpha;top.a=TopAlpha;
            vh.AddVert(new Vector2(r.xMin,r.yMin),bottom,Vector2.zero);vh.AddVert(new Vector2(r.xMax,r.yMin),bottom,Vector2.zero);
            vh.AddVert(new Vector2(r.xMax,r.yMax),top,Vector2.zero);vh.AddVert(new Vector2(r.xMin,r.yMax),top,Vector2.zero);
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
        }
    }
}
