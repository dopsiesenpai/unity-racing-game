Shader "Hidden/Ridge/GlossySSR"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Trace
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D_X(_RidgeSurface);
            float _MinimumSmoothness, _Strength;

            half4 Trace(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv=input.texcoord;
                half4 base=SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,uv,0);
                half4 surface=SAMPLE_TEXTURE2D_X_LOD(_RidgeSurface,sampler_PointClamp,uv,0);
                if(surface.a<=_MinimumSmoothness || dot(surface.xyz,surface.xyz)<.5) return base;
                float depth=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
                #endif
                float3 origin=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
                float3 normal=normalize(surface.xyz);
                float3 eye=GetWorldSpaceNormalizeViewDir(origin);
                float3 ray=reflect(-eye,normal);
                float facing=dot(normal,eye);
                if(facing<=0 || distance(origin,_WorldSpaceCameraPos)>75) return base;
                float3 start=origin+normal*.045;
                float previous=0;
                [loop] for(int i=1;i<=24;++i)
                {
                    float travel=.065*i+.047*i*i;
                    float4 clip=TransformWorldToHClip(start+ray*travel);
                    if(clip.w<=0)break;
                    float2 p=clip.xy/clip.w*float2(.5,.5*_ProjectionParams.x)+.5;
                    if(any(p<=0)||any(p>=1))break;
                    float gap=clip.w-LinearEyeDepth(SampleSceneDepth(p),_ZBufferParams);
                    if(previous<0 && gap>=0 && gap<.16+.044*travel){
                        float2 edge=min(p,1-p);
                        float confidence=saturate(min(edge.x,edge.y)*12)*smoothstep(_MinimumSmoothness,_MinimumSmoothness+.14,surface.a);
                        half3 hit=SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,p,0).rgb;
                        float fresnel=.25+.75*pow(1-saturate(facing),4);
                        float weight=confidence*_Strength*fresnel*saturate(dot(hit,half3(.22,.7,.08))*50);
                        base.rgb=lerp(base.rgb,min(hit,6),weight);
                        break;
                    }
                    previous=gap;
                }
                return base;
            }
            ENDHLSL
        }
    }
}
