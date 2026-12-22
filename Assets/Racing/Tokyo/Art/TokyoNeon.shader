Shader "Tokyo Night/Neon"
{
    Properties
    {
        [HDR] _GlowColor ("Glow Color", Color) = (1, 1, 1, 1)
        [MainTexture] _GlowMap ("Glow Map", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Neon"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_GlowMap);
            SAMPLER(sampler_GlowMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                float4 _GlowMap_ST;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _GlowMap);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 glow = SAMPLE_TEXTURE2D(_GlowMap, sampler_GlowMap, input.uv).rgb * _GlowColor.rgb;
                return half4(MixFog(glow, input.fog), 1.0);
            }
            ENDHLSL
        }
    }
}
