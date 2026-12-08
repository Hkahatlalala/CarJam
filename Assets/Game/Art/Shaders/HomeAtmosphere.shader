Shader "CarJam/Home Atmosphere"
{
 Properties { [PerRendererData] _MainTex("Texture",2D)="white"{} _Kind("Kind",Float)=0 _StencilComp("Stencil Comparison",Float)=8 _Stencil("Stencil ID",Float)=0 _StencilOp("Stencil Operation",Float)=0 _StencilWriteMask("Stencil Write Mask",Float)=255 _StencilReadMask("Stencil Read Mask",Float)=255 _ColorMask("Color Mask",Float)=15 }
 SubShader
 {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
  Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata { float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0; };
   struct v2f { float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1; };
   float _Kind;float4 _ClipRect;
   v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}
   float puff(float2 p,float2 center,float r){return length(p-center)-r;}
   float blendCloud(float a,float b){float h=saturate(.5+.5*(b-a)/.15);return lerp(b,a,h)-.15*h*(1-h);}
   float3 puffLayer(float3 background,float2 p,float2 center,float r)
   {
    float2 q=(p-center)/r;float distance=length(q),z=sqrt(max(0,1-dot(q,q)));float3 n=normalize(float3(q,z+.001));
    float light=saturate(.44+.56*saturate(dot(n,normalize(float3(-.45,.65,.75)))));
    float shadow=exp(-pow((length(q-float2(.04,-.08))-1.02)/.13,2))*smoothstep(-.1,.65,-q.y)*.17;
    float coverage=1-smoothstep(.94,1.025,distance);
    float3 face=lerp(float3(.49,.77,.88),float3(1,1,1),light);
    return lerp(background*(1-shadow),face,coverage*.92);
   }
   float4 frag(v2f i):SV_Target
   {
    float4 c;
    if(_Kind<.5)
    {
     float glow=exp(-dot((i.uv-float2(.1,.65))*float2(1.1,1.0),(i.uv-float2(.1,.65))*float2(1.1,1.0))*2.6);
     c=float4(lerp(float3(0,.65,.98),float3(.32,.78,.96),saturate(glow*.85)),1);
    }
    else
    {
     float2 p=(i.uv-.5)*float2(2.65,1.40);
     float d=puff(p,float2(-.62,-.13),.38);d=blendCloud(d,puff(p,float2(-.30,.08),.51));d=blendCloud(d,puff(p,float2(.25,.02),.43));d=blendCloud(d,puff(p,float2(.65,-.16),.32));d=blendCloud(d,puff(p,float2(0,-.20),.39));
     float aa=max(fwidth(d),.002);float a=1-smoothstep(-aa,aa,d);
     float baseLight=saturate(.28+i.uv.y*.82-i.uv.x*.12);
     float3 cloud=lerp(float3(.49,.77,.88),float3(1,1,1),baseLight);
     cloud=puffLayer(cloud,p,float2(-.30,.08),.51);cloud=puffLayer(cloud,p,float2(-.62,-.13),.38);cloud=puffLayer(cloud,p,float2(.25,.02),.43);cloud=puffLayer(cloud,p,float2(.65,-.16),.32);cloud=puffLayer(cloud,p,float2(0,-.20),.39);
     c=float4(cloud,a);
    }
    #ifndef UNITY_COLORSPACE_GAMMA
    c.rgb=GammaToLinearSpace(c.rgb);
    #endif
    c*=i.color;
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
    #endif
    return c;
   }
   ENDCG
  }
 }
}
