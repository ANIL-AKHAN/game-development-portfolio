Shader "LexiconNoir/UI/CoolRoom"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _GradeStrength ("Palette Strength", Range(0,1)) = 1
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "CoolRoom"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                half4 mask : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _MainTex_ST;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            half _GradeStrength;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                float2 pixelSize = o.vertex.w;
                pixelSize /= abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 clipRect = clamp(_ClipRect, -2e10, 2e10);
                o.mask = half4(v.vertex.xy * 2 - clipRect.xy - clipRect.zw,
                    0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize.xy)));
                return o;
            }

            half3 CoolPalette(half3 c)
            {
                // Select the orange cast in wood, keeping brighter yellow brass.
                half redLead = saturate((c.r - max(c.g, c.b)) * 5);
                half orangePart = saturate((c.g - c.b) * 8);
                half brass = smoothstep(0.72h, 0.88h, c.g / max(c.r, 0.001h));
                half wood = redLead * orangePart * (1 - brass);
                half redCloth = redLead * (1 - orangePart);
                half teal = saturate((c.g - c.r) * 5) * saturate((c.b - c.r) * 5);
                half3 result = lerp(c, c * half3(0.76h, 0.84h, 1.10h) + half3(0,0,0.085h), wood);
                half woodLuma = dot(result, half3(0.299h,0.587h,0.114h));
                result = lerp(result, woodLuma.xxx, wood * 0.10h);
                result = lerp(result, result * half3(0.82h, 0.92h, 1.08h) + half3(0.005h,0,0.085h), redCloth);
                half clothLuma = dot(result, half3(0.299h,0.587h,0.114h));
                result = lerp(result, clothLuma.xxx, redCloth * 0.08h);
                result = lerp(result, result * half3(0.99h, 0.94h, 1.035h), teal * 0.85h);
                // Gentle slate shading, not a blue overlay on the whole painting.
                half neutral = saturate(1 - (max(c.r,max(c.g,c.b)) - min(c.r,min(c.g,c.b))) * 5);
                half shade = (1 - dot(c, half3(0.299h,0.587h,0.114h))) * neutral;
                result += half3(-0.004h,0.002h,0.012h) * shade;
                return saturate(lerp(c, result, _GradeStrength));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half4 c = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;
                c.rgb = CoolPalette(c.rgb);
                #ifdef UNITY_UI_CLIP_RECT
                half2 mask = saturate((_ClipRect.zw - _ClipRect.xy - abs(i.mask.xy)) * i.mask.zw);
                c.a *= mask.x * mask.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001h);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
