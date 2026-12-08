Shader "CarJam/Oil Puddle"
{
 Properties { _Life ("Remaining life", Range(0,1)) = 1 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
  Pass
  {
   Name "OilPuddle"
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
   struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
   CBUFFER_START(UnityPerMaterial)
    float _Life;
   CBUFFER_END
   Varyings vert(Attributes v) { Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o; }
   half4 frag(Varyings i):SV_Target
   {
    float2 p=(i.uv-.5)*2;
    float d=min(length((p-float2(-.18,.02))/float2(.68,.60))-1,
                length((p-float2(.30,-.08))/float2(.48,.44))-1);
    d=min(d,length((p-float2(-.27,-.34))/float2(.36,.32))-1);
    float aa=max(fwidth(d),.005);
    float alpha=(1-smoothstep(-aa,aa,d))*smoothstep(0,.12,_Life);
    half3 color=lerp(half3(.008,.013,.025),half3(.02,.03,.055),saturate(p.y+.4));
    float sheen=(1-smoothstep(.015,.055,abs(length((p-float2(-.1,.04))*float2(.9,1.15))-.45)))*smoothstep(-.05,.2,p.y);
    color=lerp(color,half3(.06,.04,.12),sheen*.5);
    float shine=1-smoothstep(.02,.075,length((p-float2(-.34,.30))*float2(.65,1.8)));
    color=lerp(color,half3(.66,.77,.88),shine*.75);
    return half4(color,alpha*.96);
   }
   ENDHLSL
  }
 }
}
