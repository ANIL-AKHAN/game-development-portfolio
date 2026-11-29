using UnityEngine;

namespace G03.Modern
{
    internal static class ModernProUI
    {
        private static Sprite rounded;
        private static readonly Font[] fonts=new Font[3];
        internal static Font Font(int role)
        {
            role=Mathf.Clamp(role,0,2);
            if(!fonts[role])fonts[role]=Resources.Load<Font>("G03ProArt/Fonts/BarlowSemiCondensed-"+(role==2?"BoldItalic":role==1?"SemiBold":"Regular"));
            return fonts[role];
        }
        internal static Sprite Rounded
        {
            get
            {
                if(rounded)return rounded;
                const int size=64;const float radius=7;
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="G03 Modern Pro rounded surface",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {
                    float dx=Mathf.Max(radius-x-.5f,x+.5f-(size-radius));
                    float dy=Mathf.Max(radius-y-.5f,y+.5f-(size-radius));
                    float distance=new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dy)).magnitude-radius;
                    pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(.5f-distance));
                }
                texture.SetPixels(pixels);texture.Apply(false,true);
                rounded=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(11,11,11,11));rounded.name="G03 Modern Pro surface";return rounded;
            }
        }
    }
}
