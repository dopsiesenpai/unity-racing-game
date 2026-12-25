Shader "R33/LensScatter"
{
    Properties { _Glow ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Glow;
            CBUFFER_END
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Output o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv * 2 - 1;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float r = dot(i.uv,i.uv);
                return half4(_Glow.rgb * saturate(exp2(-7*r)-.008),0);
            }
            ENDHLSL
        }
    }
}
