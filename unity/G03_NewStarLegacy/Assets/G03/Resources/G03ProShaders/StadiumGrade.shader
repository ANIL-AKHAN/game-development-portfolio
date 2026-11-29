Shader "Hidden/G03/StadiumGrade"
{
    Properties{_MainTex("Source",2D)="white"{}}
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;float4 _MainTex_TexelSize;float _Exposure,_Contrast;fixed4 _ShadowTint;
            float3 film(float3 x){return saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));}
            float3 bloomAt(float2 uv){float3 c=tex2D(_MainTex,uv).rgb;return max(0,c-.95);}
            fixed4 frag(v2f_img i):SV_Target
            {
                float2 step=_MainTex_TexelSize.xy*2.4;
                float3 c=tex2D(_MainTex,i.uv).rgb;
                float3 glow=bloomAt(i.uv+step)+bloomAt(i.uv-step)+bloomAt(i.uv+float2(step.x,-step.y))+bloomAt(i.uv+float2(-step.x,step.y));
                c+=glow*.075;
                                // The project uses gamma rendering. Keep midtones neutral; only a
                // small shoulder compresses HDR lamps instead of lifting the entire pitch.
                c*=max(.01,_Exposure);
                c=lerp(c,film(c),.20);
                c=(c-.5)*_Contrast+.5;
                float shadow=1-saturate(dot(c,float3(.2126,.7152,.0722))*1.25);
                c*=lerp(float3(1,1,1),_ShadowTint.rgb,shadow*.65);
                float luma=dot(c,float3(.2126,.7152,.0722));
                c=lerp(luma.xxx,c,1.02);
                c+=float3(-.012,.004,.008)*(1-luma)*.45;
                float2 q=i.uv-.5;float vignette=1-dot(q,q)*.20;
                return fixed4(saturate(c*vignette),1);
            }
            ENDCG
        }
    }
}
