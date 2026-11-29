Shader "G03/ProCrowd"
{
    Properties{_MainTex("Supporter panorama",2D)="white"{} _Color("Light tint",Color)=(1,1,1,1)}
    SubShader
    {
        Tags{"RenderType"="Opaque"} Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;fixed4 _Color;
            struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct v2f{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                fixed3 color=tex2D(_MainTex,frac(i.uv)).rgb;
                float shade=lerp(.58,.98,pow(saturate(1-i.uv.y*.5),.6));
                                float pool=pow(sin(i.uv.x*6.2831853*.65+.8)*.5+.5,5);
                return fixed4(color*_Color.rgb*shade*(.92+pool*.25),1);
            }
            ENDCG
        }
    }
}
