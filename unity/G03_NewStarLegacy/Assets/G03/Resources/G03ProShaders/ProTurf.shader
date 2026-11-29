Shader "G03/ProTurf"
{
    Properties
    {
        _MainTex("Photographic turf",2D)="white"{}
        _BumpMap("Fine turf normal",2D)="bump"{}
        _Color("Pitch tone",Color)=(1,1,1,1)
        _TileMeters("Metres per tile",Float)=1.35
        _Wetness("Wet surface",Range(0,1))=0
        _Snow("Snow dusting",Range(0,1))=0
    }
    SubShader
    {
        Tags{"RenderType"="Opaque"} LOD 250
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex,_BumpMap;fixed4 _Color;half _Wetness,_Snow;float _TileMeters;
        struct Input {float3 worldPos;};
        float hash21(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        float smoothNoise(float2 p)
        {
            float2 cell=floor(p),blend=frac(p);blend=blend*blend*(3-2*blend);
            return lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),blend.x),lerp(hash21(cell+float2(0,1)),hash21(cell+float2(1,1)),blend.x),blend.y);
        }
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            float2 uv=IN.worldPos.xz/max(.1,_TileMeters);
            fixed3 tex=tex2D(_MainTex,uv).rgb;
            float stripe=smoothstep(.1,.9,sin(IN.worldPos.z*.76)*.5+.5);
            float mowing=lerp(.93,1.065,stripe);
            float lowNoise=smoothNoise(IN.worldPos.xz*.47);
            float wear=smoothstep(.78,1,lowNoise)*.055;
            fixed3 base=tex*_Color.rgb*mowing;
            base=lerp(base,fixed3(.20,.24,.14),wear);
            float snow=_Snow*smoothstep(.30,.90,tex.g+lowNoise*.2);
            o.Albedo=lerp(base,fixed3(.68,.73,.69),snow);
            float3 n=tex2D(_BumpMap,uv*4).xyz*2-1;
            o.Normal=normalize(float3(n.xy*lerp(.38,.18,_Wetness),1));
            float wetPatch=smoothstep(.55,.90,lowNoise)*_Wetness;
            o.Metallic=.01+wetPatch*.05;
            o.Smoothness=lerp(.10,.77,wetPatch);
            o.Occlusion=.95;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
