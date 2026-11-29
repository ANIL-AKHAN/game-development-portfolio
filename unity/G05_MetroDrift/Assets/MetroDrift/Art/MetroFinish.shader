Shader "Hidden/MetroDrift/Finish"
{
 Properties { _MainTex("Source",2D)="white"{} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex,_BloomTex;float4 _MainTex_TexelSize;float _Bloom,_Exposure,_Vignette,_Detail;
  fixed4 threshold(v2f_img i):SV_Target {float3 c=tex2D(_MainTex,i.uv).rgb;return float4(max(0,c-.85),1);}
  fixed4 blurH(v2f_img i):SV_Target {float2 d=float2(_MainTex_TexelSize.x*2,0);return tex2D(_MainTex,i.uv)*.4+(tex2D(_MainTex,i.uv+d)+tex2D(_MainTex,i.uv-d))*.24+(tex2D(_MainTex,i.uv+d*2)+tex2D(_MainTex,i.uv-d*2))*.06;}
  fixed4 blurV(v2f_img i):SV_Target {float2 d=float2(0,_MainTex_TexelSize.y*2);return tex2D(_MainTex,i.uv)*.4+(tex2D(_MainTex,i.uv+d)+tex2D(_MainTex,i.uv-d))*.24+(tex2D(_MainTex,i.uv+d*2)+tex2D(_MainTex,i.uv-d*2))*.06;}
  float4 finish(v2f_img i):SV_Target {
   float3 c=tex2D(_MainTex,i.uv).rgb;
   if(_Detail>0){
    float2 d=abs(_MainTex_TexelSize.xy);
    float3 n=tex2D(_MainTex,i.uv+float2(0,d.y)).rgb,s=tex2D(_MainTex,i.uv-float2(0,d.y)).rgb;
    float3 e=tex2D(_MainTex,i.uv+float2(d.x,0)).rgb,w=tex2D(_MainTex,i.uv-float2(d.x,0)).rgb;
    float3 lo=min(c,min(min(n,s),min(e,w))),hi=max(c,max(max(n,s),max(e,w)));
    // Bounded local contrast before bloom: no new HDR fringe or sharpened glow.
    c=clamp(c+clamp((c-(n+s+e+w)*.25)*_Detail,-.06,.06),lo,hi);
   }
   c=(c+tex2D(_BloomTex,i.uv).rgb*_Bloom)*_Exposure;
   float3 excess=max(0,c-.8);c=min(c,.8)+excess/(1+excess)*.2;
   float2 p=i.uv-.5;c*=1-_Vignette*dot(p,p)*1.4;return float4(c,1);
  }
  ENDCG
  Pass { CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment threshold
   ENDCG }
  Pass { CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment blurH
   ENDCG }
  Pass { CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment blurV
   ENDCG }
  Pass { CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment finish
   ENDCG }
 }
 Fallback Off
}
