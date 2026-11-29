using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private static ModernArtwork Artwork(Transform parent,string name,float x,float y,float w,float h,string asset,Rect? crop=null)
        {
            var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<ModernArtwork>();
            image.ResourceKey=asset;image.SourceCrop=crop??new Rect(0,0,1,1);image.raycastTarget=false;image.SetAllDirty();return image;
        }
        private static void Shade(Transform parent,float x,float y,float w,float h,float top,float bottom)
        {
            var shade=Rect("Artwork contrast fade",parent,x,y,w,h).gameObject.AddComponent<ModernArtShade>();shade.TopAlpha=top;shade.BottomAlpha=bottom;shade.raycastTarget=false;
        }
        private static void Crest(Transform parent,float x,float y,float w,float h,Color tint,string letter)
        {
            var crest=Rect("Club crest",parent,x,y,w,h).gameObject.AddComponent<ModernClubCrest>();crest.color=tint;crest.raycastTarget=false;
            // Original shield and stripes are geometry; no placeholder letter.
        }
    }
}
