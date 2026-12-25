Shader "Ridge/Hot steel"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
  Pass
  {
   Cull Off ZWrite Off Blend SrcAlpha One
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Output { float4 position:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
   Output Vert(float4 vertex:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
   {
       Output o;
       o.position=TransformObjectToHClip(vertex.xyz);
       o.uv=uv;
       o.color=color;
       return o;
   }
   half4 Frag(Output i):SV_Target
   {
       float2 r=i.uv*2-1;
       float core=saturate(1-dot(r,r));
       return half4(i.color.rgb*(1.5+4*core*core),i.color.a*core);
   }
   ENDHLSL
  }
 }
}
