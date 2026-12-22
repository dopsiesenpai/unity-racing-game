Shader "Tokyo Night/City Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input { float4 positionOS : POSITION; };
            struct Output { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Output Vertex(Input input)
            {
                Output output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                    lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }

            half4 Fragment(Output input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float horizon = exp(-max(0, d.y) * 7.0);
                float3 sky = lerp(float3(.006,.012,.036), float3(.068,.087,.135), horizon);
                float2 uv = float2(atan2(d.x, d.z) * .159155 + .5, asin(d.y) * .31831 + .5);
                float2 cloud = uv * float2(46, 78);
                float wisps = Noise(cloud) * .6 + Noise(cloud * 2.05) * .28 + Noise(cloud * 4.17) * .12;
                float mist = smoothstep(.48, .78, wisps) * smoothstep(-.015,.18,d.y) * (1.0 - smoothstep(.4,.82,d.y));
                sky += float3(.057,.071,.103) * mist;

                float2 star = uv * float2(1040, 590);
                float chance = Hash(floor(star));
                float spark = 1.0 - smoothstep(.058, .24, length(frac(star) - .5));
                sky += spark * step(.993, chance) * float3(.36,.43,.56) * smoothstep(.12,.48,d.y) * (1.0 - mist);

                float3 moonDirection = normalize(float3(.06,.205,1));
                float moonDistance = length(d - moonDirection);
                float halo = exp(-moonDistance * 22.0);
                float disc = 1 - smoothstep(.011,.013,moonDistance);
                float maria = Noise((d.xy - moonDirection.xy) * 710);
                sky += float3(.12,.19,.33) * halo + disc * lerp(.89,1.48,maria) * float3(.85,.91,1);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
