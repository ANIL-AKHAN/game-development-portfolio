using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    // Shared uGUI artwork surface; portraits override its source with a real rig render.
    [RequireComponent(typeof(CanvasRenderer))]
    public class ModernArtwork : MaskableGraphic
    {
        public string ResourceKey="hero";
        public Rect SourceCrop=new Rect(0,0,1,1);
        public Vector2 FocalPoint=new Vector2(.5f,.5f);
        protected override void Awake(){base.Awake();useLegacyMeshGeneration=false;raycastTarget=false;}
        protected virtual Texture Source => Resources.Load<Texture2D>("G03ProArt/"+ResourceKey);
        protected virtual Rect Crop => SourceCrop;
        public virtual bool HasArtwork => Source;
        public override Texture mainTexture => Source ? Source : Texture2D.whiteTexture;
        // Native/offscreen capture prepares dynamic portrait sources through virtual dispatch.
        public virtual void Prepare3D(){SetAllDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Texture source=Source;Rect r=rectTransform.rect;
            if(!source||r.width<=0||r.height<=0)return;
            Rect crop=Crop;float aspect=source.width*crop.width/(source.height*crop.height),target=r.width/r.height;
            float w=crop.width,h=crop.height;
            if(target>aspect)h*=aspect/target;else w*=target/aspect;
            Rect uv=new Rect(new Vector2(crop.xMin+(crop.width-w)*Mathf.Clamp01(FocalPoint.x),crop.yMin+(crop.height-h)*Mathf.Clamp01(FocalPoint.y)),new Vector2(w,h));
            vh.AddVert(new Vector2(r.xMin,r.yMin),color,new Vector2(uv.xMin,uv.yMin));
            vh.AddVert(new Vector2(r.xMax,r.yMin),color,new Vector2(uv.xMax,uv.yMin));
            vh.AddVert(new Vector2(r.xMax,r.yMax),color,new Vector2(uv.xMax,uv.yMax));
            vh.AddVert(new Vector2(r.xMin,r.yMax),color,new Vector2(uv.xMin,uv.yMax));
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
        }
    }
}

