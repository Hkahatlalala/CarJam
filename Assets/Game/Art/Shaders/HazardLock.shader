Shader "CarJam/HazardLockBase"
{
    Properties
    {
        _Yellow ("Safety yellow", Color) = (1, .77, .08, 1)
        _Black ("Charcoal", Color) = (.09, .115, .14, 1)
        _Pitch ("Stripe pair width", Float) = .255
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 local : TEXCOORD0; float3 normal : TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
                half4 _Yellow;
                half4 _Black;
                float _Pitch;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.local = input.positionOS.xyz;
                output.normal = input.normalOS;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float wave = sin((input.local.x + input.local.z) * 6.2831853 / _Pitch);
                float edge = max(fwidth(wave), .001);
                half stripe = smoothstep(-edge, edge, wave);
                half3 color = lerp(_Black.rgb, _Yellow.rgb, stripe);
                // The top is the safety marking; the rounded sides retain gentle volume.
                half shade = .67 + .33 * saturate(normalize(input.normal).y);
                return half4(color * shade, 1);
            }
            ENDHLSL
        }
    }
}
