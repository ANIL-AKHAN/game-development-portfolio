Shader "G03/ProRain"
{
    Properties{_Color("Rain glint",Color)=(.62,.80,.89,.68)}
    SubShader
    {
        Tags{"Queue"="Transparent" "RenderType"="Transparent"}
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct v2f{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float softEnd=smoothstep(0,.16,i.uv.y)*(1-smoothstep(.82,1,i.uv.y));
                float softEdge=smoothstep(0,.22,i.uv.x)*(1-smoothstep(.78,1,i.uv.x));
                return fixed4(_Color.rgb*1.25,_Color.a*softEnd*softEdge);
            }
            ENDCG
        }
    }
}
