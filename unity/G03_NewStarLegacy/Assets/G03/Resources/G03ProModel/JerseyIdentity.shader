Shader "G03/JerseyIdentity"
{
    Properties
    {
        _Color ("Shirt Tint", Color) = (1,1,1,1)
        _MainTex ("Football Fabric", 2D) = "white" {}
        _BumpMap ("Fabric Normal", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0,2)) = 1
        _MetallicGlossMap ("Metallic / Smoothness", 2D) = "white" {}
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = .22
        _GlyphAtlas ("Identity Font Atlas", 2D) = "white" {}
        _PrintColor ("Printed Ink", Color) = (.90,.95,.86,1)
        _PrintOutlineColor ("Printed Ink Outline", Color) = (.025,.075,.055,1)
        _ClubTint ("Club Embroidery", Color) = (.07,.25,.17,1)
        _ClubVisible ("Show Club", Float) = 1
        _PrintCenter ("Rest Torso Centre", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        Cull Back ZWrite On ZTest LEqual
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.0
        #pragma multi_compile_local __ _NORMALMAP
        #pragma multi_compile_local __ _METALLICGLOSSMAP
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex,_BumpMap,_MetallicGlossMap,_GlyphAtlas;
        fixed4 _Color,_PrintColor,_PrintOutlineColor,_ClubTint;
        float4 _GlyphAtlas_TexelSize;
        half _Metallic,_Glossiness,_BumpScale,_ClubVisible;
        float4 _PrintCenter;
        float4 _GlyphRect[10],_GlyphUV[10],_GlyphBasis[10];
        struct Input { float2 uv_MainTex;float4 identity; };
        void vert(inout appdata_full v,out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            // UV3 is the neutral skinned surface point + front/back normal sign.
            // It deforms with the original triangles, never as a separate billboard.
            o.identity=v.texcoord2;
        }
        float SampleGlyph(float2 glyphCoord,int glyph)
        {
            if(any(glyphCoord<0) || any(glyphCoord>1))return 0;
            float2 uv=_GlyphUV[glyph].xy+glyphCoord.x*_GlyphBasis[glyph].xy+glyphCoord.y*_GlyphBasis[glyph].zw;
            return tex2D(_GlyphAtlas,uv).a;
        }
        float2 GlyphCoverage(float2 position,float side)
        {
            if(side>.2)position.x=2*_PrintCenter.x-position.x;
            float2 ink=0;
            [unroll] for(int glyph=0;glyph<10;glyph++)
            {
                float4 r=_GlyphRect[glyph];
                if(r.z>.00001 && r.w>.00001 && side*_GlyphUV[glyph].z>.2)
                {
                    float2 glyphPoint=(position-r.xy)/r.zw;
                    float4 basis=_GlyphBasis[glyph];
                    float2 glyphPixels=float2(length(basis.xy/_GlyphAtlas_TexelSize.xy),length(basis.zw/_GlyphAtlas_TexelSize.xy));
                    float2 stroke=5.4/max(glyphPixels,float2(1,1));
                    if(all(glyphPoint>=-stroke) && all(glyphPoint<=1+stroke))
                    {
                        float fill=SampleGlyph(glyphPoint,glyph);
                        float edge=max(max(SampleGlyph(glyphPoint+float2(stroke.x,0),glyph),SampleGlyph(glyphPoint-float2(stroke.x,0),glyph)),max(SampleGlyph(glyphPoint+float2(0,stroke.y),glyph),SampleGlyph(glyphPoint-float2(0,stroke.y),glyph)));
                        ink=max(ink,float2(fill,max(fill,edge)));
                    }
                }
            }
            return ink;
        }
        float CrestCoverage(float2 position,float side)
        {
            if(side<.2 || _ClubVisible<.5)return 0;
            float2 q=(position-(_PrintCenter.xy+float2(-.095,1.425)))/float2(.058,.068)+.5;
            if(any(q<0) || any(q>1))return 0;
            float halfWidth=q.y<.30?lerp(.025,.44,q.y/.30):.44;
            float x=abs(q.x-.5);
            float border=(x<halfWidth && (x>halfWidth-.065 || q.y>.89 || q.y<.075));
            float stripe=0;
            [unroll] for(int i=0;i<3;i++)
            {
                float left=.25+i*.18;
                stripe=max(stripe,(q.x>left && q.x<left+.095 && q.y>.32 && q.y<.76)?1:0);
            }
            return saturate(max(border,stripe));
        }
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            fixed4 fabric=tex2D(_MainTex,IN.uv_MainTex)*_Color;
            float2 ink=GlyphCoverage(IN.identity.xy,IN.identity.w);
            fabric.rgb=lerp(fabric.rgb,_PrintOutlineColor.rgb,ink.y);
            fabric.rgb=lerp(fabric.rgb,_PrintColor.rgb,ink.x);
            fabric.rgb=lerp(fabric.rgb,_ClubTint.rgb,CrestCoverage(IN.identity.xy,IN.identity.w));
            o.Albedo=fabric.rgb;o.Alpha=1;o.Metallic=_Metallic;o.Smoothness=_Glossiness;
            #if defined(_METALLICGLOSSMAP)
                fixed4 surface=tex2D(_MetallicGlossMap,IN.uv_MainTex);o.Metallic=surface.r;o.Smoothness=surface.a*_Glossiness;
            #endif
            #if defined(_NORMALMAP)
                o.Normal=UnpackScaleNormal(tex2D(_BumpMap,IN.uv_MainTex),_BumpScale);
            #endif
        }
        ENDCG
    }
    Fallback "Standard"
}

