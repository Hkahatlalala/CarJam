Shader "CarJam/UI/Smooth HUD"
{
 Properties
 {
  [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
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
  Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; float4 data:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; float4 data:TEXCOORD1; float4 local:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
   float4 _ClipRect;
   v2f vert(appdata v)
   {
    v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;o.data=v.data;return o;
   }
   float box(float2 p,float2 halfSize,float radius)
   {
    radius=min(radius,min(halfSize.x,halfSize.y));float2 q=abs(p)-halfSize+radius;
    return length(max(q,0))+min(max(q.x,q.y),0)-radius;
   }
   float segment(float2 p,float2 a,float2 b,float radius)
   {float2 v=p-a,w=b-a;return length(v-w*saturate(dot(v,w)/dot(w,w)))-radius;}
   float star(float2 p)
   {
    float d=1e10;bool inside=false;
    [unroll]for(int k=0;k<10;k++)
    {
     float a=(90-k*36)*.01745329252,b=(90-(k+1)*36)*.01745329252;
     float2 v=float2(cos(a),sin(a))*(k%2==0?34:16.5),w=float2(cos(b),sin(b))*(k%2==0?16.5:34);
     float2 e=w-v,q=p-v,nearest=q-e*saturate(dot(q,e)/dot(e,e));d=min(d,dot(nearest,nearest));
     if((v.y>p.y)!=(w.y>p.y))if(p.x<(w.x-v.x)*(p.y-v.y)/(w.y-v.y)+v.x)inside=!inside;
    }
    return sqrt(d)*(inside?-1:1);
   }
   float triangleDistance(float2 p,float2 a,float2 b,float2 c)
   {
    float2 e0=b-a,e1=c-b,e2=a-c,v0=p-a,v1=p-b,v2=p-c;
    float2 q0=v0-e0*saturate(dot(v0,e0)/dot(e0,e0)),q1=v1-e1*saturate(dot(v1,e1)/dot(e1,e1)),q2=v2-e2*saturate(dot(v2,e2)/dot(e2,e2));
    float orientation=sign(e0.x*e2.y-e0.y*e2.x);
    float2 d=min(min(float2(dot(q0,q0),orientation*(v0.x*e0.y-v0.y*e0.x)),float2(dot(q1,q1),orientation*(v1.x*e1.y-v1.y*e1.x))),float2(dot(q2,q2),orientation*(v2.x*e2.y-v2.y*e2.x)));
    return -sqrt(d.x)*sign(d.y);
   }
   void paintLinear(inout float4 dst,float distance,float4 tint)
   {
    float alpha=saturate(.5-distance/max(fwidth(distance),.6))*tint.a;
    dst.rgb=tint.rgb*alpha+dst.rgb*(1-alpha);dst.a=alpha+dst.a*(1-alpha);
   }
   void paint(inout float4 dst,float distance,float4 tint)
   {
    #ifndef UNITY_COLORSPACE_GAMMA
    tint.rgb=UIGammaToLinear(tint.rgb);
    #endif
    paintLinear(dst,distance,tint);
   }
   float4 frag(v2f i):SV_Target
   {
    float2 size=max(i.data.zw,1),p=(i.uv.xy-.5)*size/min(size.x,size.y)*100;
    float4 c=0,navy=float4(.11,.23,.34,1),cream=float4(1,.985,.94,1),blue=float4(.21,.46,.86,1);
    if(i.data.x>13.5)
    {
     float head=triangleDistance(p,float2(-28,9),float2(0,52),float2(28,9))-5;
     float stem=box(p-float2(0,-20),float2(9,38),9);
     float arrow=min(head,stem);
     paint(c,arrow-4,float4(1,1,1,i.uv.z));
     paintLinear(c,arrow,float4(i.color.rgb,1));
    }
    else if(i.data.x>12.5)
    {
     float lift=i.data.y*10;
     float d=segment(p,float2(0,-3),float2(-14,9+lift*.4),2.6);
     d=min(d,segment(p,float2(-14,9+lift*.4),float2(-30,11+lift),2.6));
     d=min(d,segment(p,float2(0,-3),float2(14,9+lift*.4),2.6));
     d=min(d,segment(p,float2(14,9+lift*.4),float2(30,11+lift),2.6));
     paint(c,d,float4(.16,.36,.53,1));
    }
    else if(i.data.x>11.5)
    {
     float d=box(p-float2(0,-10),float2(75,19),19);
     d=min(d,length(p-float2(-40,0))-27);
     d=min(d,length(p-float2(-7,11))-35);
     d=min(d,length(p-float2(33,3))-29);
     paint(c,d,float4(.91,.97,1,1));
     float highlight=saturate((p.y+14)/40)*.24;
     paint(c,d+3,float4(1,1,1,highlight));
    }
    else if(i.data.x>10.5)
    {
     float2 q=(i.uv.xy-.5)*size;
     float d=box(q,size*.5-7,min(i.data.y,min(size.x,size.y)*.22));
     paint(c,abs(d)-6,float4(1,.80,.29,.22));
     paint(c,abs(d)-2.7,float4(1,.98,.88,1));
    }
    else if(i.data.x>9)
    {
     float width=size.x*saturate(i.uv.z);float2 localPoint=i.uv.xy*size-float2(width,size.y)*.5;
     float d=box(localPoint,float2(max(width,.001),size.y)*.5,i.data.y);
     paintLinear(c,d,float4(i.color.rgb,width>.01?1:0));
    }
    else if(i.data.x<.5)
    {
     paint(c,box(p-float2(0,-30),float2(40,7),7),float4(.11,.23,.34,.13));
     paint(c,box(p-float2(-30,-17),float2(8,15),6),navy);paint(c,box(p-float2(30,-17),float2(8,15),6),navy);
     paint(c,box(p-float2(0,13),float2(29,26),18),navy);paint(c,box(p-float2(0,14),float2(25,22),15),blue);
     paint(c,box(p-float2(0,20),float2(20,12),8),navy);paint(c,box(p-float2(0,22),float2(17,8.5),6),float4(.36,.78,.96,1));
     paint(c,segment(p,float2(-12,27),float2(7,27),1.3),float4(.86,.96,1,.85));
     paint(c,box(p-float2(0,-7),float2(36,23),13),navy);paint(c,box(p-float2(0,-6),float2(32,19),10),blue);
     paint(c,box(p-float2(0,-1),float2(25,9),8),float4(.28,.57,.96,1));paint(c,segment(p,float2(-20,4),float2(18,4),1.4),float4(.70,.85,1,.7));
     paint(c,box(p-float2(-23,-9),float2(6,4.5),3),cream);paint(c,box(p-float2(23,-9),float2(6,4.5),3),cream);
     paint(c,box(p-float2(0,-16),float2(9,2),2),navy);paint(c,segment(p,float2(-22,-24),float2(22,-24),2),cream);
     paint(c,length(p-float2(31,31))-14.5,cream);paint(c,length(p-float2(31,31))-11.5,float4(.28,.64,.22,1));
     paint(c,min(segment(p,float2(25,31),float2(29,27),1.8),segment(p,float2(29,27),float2(37,35),1.8)),cream);
    }
    else if(i.data.x<1.5)
    {
     float d=length(p)-30;
     [unroll]for(int k=0;k<8;k++){float a=k*.78539816;float2 v=float2(cos(a),sin(a));d=min(d,segment(p,v*25,v*37,6.5));}
     paint(c,max(d,16-length(p)),navy);
    }
    else if(i.data.x<2.5)paintLinear(c,triangleDistance(p,float2(-19,-28),float2(-19,28),float2(29,0))-4,float4(i.color.rgb,1));
    else if(i.data.x<3.5)
    {
     bool lit=i.data.y>.5;paint(c,star(p-float2(0,-2.5))-5,float4(.11,.23,.34,.24));
     paint(c,star(p)-4,lit?float4(.80,.49,.08,1):float4(.43,.53,.60,1));
     float glow=saturate((p.y+25)/60);
     float4 tint=lit?float4(1,.68+glow*.20,.16+glow*.18,1):float4(.70+glow*.08,.76+glow*.07,.80+glow*.06,1);
     paint(c,star(p)-1.3,tint);
    }
    else if(i.data.x<4.5)
    {
     paint(c,max(abs(length(p-float2(0,12))-20)-4,-p.y+9),float4(.39,.48,.55,1));
     paint(c,box(p-float2(0,-12),float2(29,23),8),float4(.39,.48,.55,1));
     paint(c,min(length(p-float2(0,-9))-5,segment(p,float2(0,-12),float2(0,-22),2.5)),cream);
    }
    else if(i.data.x<5.5)
    {
     paint(c,triangleDistance(p,float2(-36,5),float2(0,37),float2(36,5))-3,navy);
     paint(c,box(p-float2(0,-12),float2(27,24),6),navy);paint(c,box(p-float2(0,-18),float2(9,16),3),cream);
    }
    else if(i.data.x<6.5)
    {
     float road=min(box(p,float2(16,42),7),box(p,float2(42,16),7));
     paint(c,road-4,cream);paint(c,road,navy);
     paint(c,min(box(p-float2(0,28),float2(1.8,6),1.5),box(p-float2(0,-28),float2(1.8,6),1.5)),cream);
     paint(c,min(box(p-float2(28,0),float2(6,1.8),1.5),box(p-float2(-28,0),float2(6,1.8),1.5)),cream);
     paint(c,length(p)-8,float4(1,.78,.25,1));
    }
    else
    {
     float route=segment(p,float2(-27,-28),float2(-27,-8),4);
     route=min(route,segment(p,float2(-27,-8),float2(0,-8),4));
     route=min(route,segment(p,float2(0,-8),float2(0,25),4));
     route=min(route,segment(p,float2(0,25),float2(28,25),4));
     paint(c,route-3,cream);paint(c,route,navy);
     paint(c,length(p-float2(-27,-28))-10,navy);
     paint(c,length(p-float2(-27,-28))-6,float4(1,.78,.25,1));
     float arrow=min(segment(p,float2(17,38),float2(30,25),4),segment(p,float2(30,25),float2(17,12),4));
     paint(c,arrow-3,cream);paint(c,arrow,navy);
    }
    c.rgb=c.a>0?c.rgb/c.a:0;c.a*=i.color.a;
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    #ifdef UNITY_UI_ALPHACLIP
    clip(c.a-.001);
    #endif
    return c;
   }
   ENDCG
  }
 }
}

