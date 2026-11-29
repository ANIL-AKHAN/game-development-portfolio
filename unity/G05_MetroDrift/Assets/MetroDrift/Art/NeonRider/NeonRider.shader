Shader "MetroDrift/Neon Rider"
{
    Properties
    {
        _Color ("Cloth tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Fabric normal", 2D) = "bump" {}
        _BumpScale ("Fabric detail", Range(0,1)) = 0.22
        _Glossiness ("Smoothness", Range(0,1)) = 0.28
        _Metallic ("Metallic", Range(0,1)) = 0
        [HDR] _EmissionColor ("Accent emission", Color) = (0,0,0,1)
        _PatternTex ("Luminous seams", 2D) = "black" {}
        _PatternStrength ("Seam brightness", Range(0,3)) = 0
        _WardrobePatternTint ("Wardrobe pattern recolor", Range(0,1)) = 0
        _WardrobeNeonA ("Wardrobe cyan replacement", Color) = (.04,.86,1,1)
        _WardrobeNeonB ("Wardrobe magenta replacement", Color) = (1,.035,.58,1)
        _RimCyan ("Cyan side", Color) = (0.04,0.86,1,1)
        _RimMagenta ("Magenta side", Color) = (1,0.035,0.58,1)
        _RimStrength ("Edge light", Range(0,2)) = 0.68
        _RimPower ("Edge falloff", Range(1,8)) = 3.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap, _PatternTex;
        fixed4 _Color;
        half _BumpScale, _Glossiness, _Metallic, _RimStrength, _RimPower, _PatternStrength;
        half4 _EmissionColor, _RimCyan, _RimMagenta;
        half _WardrobePatternTint;
        half4 _WardrobeNeonA,_WardrobeNeonB;
        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float2 uv_PatternTex;
            float3 viewDir;
            float3 worldNormal;
            INTERNAL_DATA
        };
        void surf(Input input, inout SurfaceOutputStandard output)
        {
            output.Albedo = tex2D(_MainTex, input.uv_MainTex).rgb * _Color.rgb;
            output.Normal = UnpackScaleNormal(tex2D(_BumpMap, input.uv_BumpMap), _BumpScale);
            output.Metallic = _Metallic;
            output.Smoothness = _Glossiness;
            half rim = pow(1 - saturate(dot(normalize(input.viewDir), output.Normal)), _RimPower);
            half side = saturate(WorldNormalVector(input, output.Normal).x * .8 + .5);
            half3 pattern=tex2D(_PatternTex,input.uv_PatternTex).rgb;
            half3 recolored=_WardrobeNeonA.rgb*pattern.g+_WardrobeNeonB.rgb*pattern.r;
            half3 seams=lerp(pattern,recolored,saturate(_WardrobePatternTint));
            output.Emission = lerp(_RimCyan.rgb, _RimMagenta.rgb, side) * rim * _RimStrength +
                              _EmissionColor.rgb + seams * _PatternStrength;
            output.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Standard"
}
