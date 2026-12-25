Shader "Ridge/StudioFloor"
{
    Properties { _Reflection ("Car reflection", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Reflection);
            SAMPLER(sampler_Reflection);
            struct Output { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            Output Vert(float3 position:POSITION)
            {
                Output o;
                o.pos=TransformObjectToHClip(position);
                o.p=position.xy*50;
                return o;
            }
            float3 Frag(Output i):SV_Target
            {
                float2 p=i.p;
                float r=length(p);
                float w=max(.002,fwidth(r));
                float3 base=float3(.006,.005,.009);
                float3 floorColor=base+float3(.065,.078,.11)*exp(-.14*r*r);
                float2 box=max(abs(p)-float2(.72,1.6),0);
                floorColor*=1-.94*exp(-8*dot(box,box));
                float2 tire=abs(p)-float2(.88,1.36);
                floorColor*=1-.99*exp(-75*dot(tire,tire));
                float rimDistance=abs(r-3.16);
                float3 red=float3(1,.029,.05);
                float ticks=abs(frac(atan2(p.y,p.x)*15.27887)-.5);
                floorColor+=.13*step(.45,ticks)*smoothstep(2.99,3.09,r);
                float3 outer=base+float3(.012,.009,.015)*exp(-2*abs(r-3.2));
                float3 surface=lerp(floorColor,outer,smoothstep(3.12,3.14,r));
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                uv.y=1-uv.y;
                float3 reflection=SAMPLE_TEXTURE2D_LOD(_Reflection,sampler_Reflection,uv,1.45).rgb;
                surface+=reflection*.19*(1-smoothstep(2.6,3.13,r));
                return surface+red*(.48*exp(-rimDistance*17)+.85*saturate(1-rimDistance/(w+.012)));
            }
            ENDHLSL
        }
    }
}
