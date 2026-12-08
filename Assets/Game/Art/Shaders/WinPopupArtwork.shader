Shader "CarJam/Win Popup Artwork"
{
    Properties { [PerRendererData] _MainTex("Artwork",2D)="white"{} _Color("Tint",Color)=(1,1,1,1)
        _StencilComp("Stencil Comparison",Float)=8 _Stencil("Stencil ID",Float)=0 _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255 _StencilReadMask("Stencil Read Mask",Float)=255 _ColorMask("Color Mask",Float)=15 }
    SubShader {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
        Pass { CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
        struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
        sampler2D _MainTex;float4 _Color;
        v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;o.uv=v.uv;return o;}
        fixed4 frag(v2f i):SV_Target {
            fixed4 c=tex2D(_MainTex,i.uv);
            // Keep the supplied complete PNG unchanged on disk. Reconstruct only its
            // baked LEVEL 1 lettering from clean blue pixels at the same height.
            float patch=smoothstep(.270,.282,i.uv.x)*(1-smoothstep(.725,.737,i.uv.x))*smoothstep(.829,.840,i.uv.y)*(1-smoothstep(.918,.928,i.uv.y));
            fixed4 left=tex2D(_MainTex,float2(.225,i.uv.y)),right=tex2D(_MainTex,float2(.797,i.uv.y));
            c=lerp(c,lerp(left,right,saturate((i.uv.x-.225)/.572)),patch);
            float amount=smoothstep(.397,.410,i.uv.x)*(1-smoothstep(.584,.600,i.uv.x))*smoothstep(.226,.237,i.uv.y)*(1-smoothstep(.325,.338,i.uv.y));
            float across=saturate((i.uv.x-.397)/.203);
            float offset=sin(across*UNITY_PI)*.005;
            fixed4 paperLeft=tex2D(_MainTex,float2(.397,i.uv.y+offset));
            fixed4 paperRight=tex2D(_MainTex,float2(.600,i.uv.y+offset));
            c=lerp(c,lerp(paperLeft,paperRight,across),amount);
            return c*i.color;
        }
        ENDCG }
    }
}
