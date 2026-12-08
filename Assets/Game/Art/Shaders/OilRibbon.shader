Shader "CarJam/Oil Ribbon"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
   struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half life:TEXCOORD1; };
   Varyings vert(Attributes v) { Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.life=v.color.a;return o; }
   half4 frag(Varyings i):SV_Target
   {
    float wobble=.014*sin(i.uv.y*13)+.008*sin(i.uv.y*23);
    float edge=min(i.uv.x-wobble,1-i.uv.x+wobble),aa=max(fwidth(i.uv.x)*1.2,.075);
    float alpha=smoothstep(0,aa,edge)*smoothstep(0,.12,i.life);
    half3 color=lerp(half3(.006,.009,.016),half3(.018,.025,.04),smoothstep(.1,.5,edge));
    float sheen=1-smoothstep(.015,.055,abs(i.uv.x-.32-sin(i.uv.y*7)*.025));
    color=lerp(color,half3(.05,.045,.095),sheen*.6);
    return half4(color,alpha*.97);
   }
   ENDHLSL
  }
 }
}
