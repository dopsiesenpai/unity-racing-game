Shader "Ridge/Verge Motion"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" }
  Pass
  {
   ZWrite Off ZTest Equal Cull Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   float _PassShutter;
   struct Input { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Output { float4 position:SV_POSITION; float depth:TEXCOORD0; };
   Output Vert(Input v)
   {
       UNITY_SETUP_INSTANCE_ID(v);
       Output o;
       o.position=TransformObjectToHClip(v.vertex.xyz);
       o.depth=o.position.w;
       return o;
   }
   half4 Frag(Output i):SV_Target
   {
       float2 uv=GetNormalizedScreenSpaceUV(i.position);
       float2 offset=uv-float2(.5,.49);
       float side=smoothstep(.145,.46,abs(offset.x));
       float exposure=_PassShutter*side*saturate(14/max(i.depth,1));
       clip(exposure-.015);
       float2 delta=offset*exposure*.058;
       half3 color=0;
       [unroll] for(int k=-4;k<=4;k++)
           color+=SampleSceneColor(saturate(uv+delta*(k*.25)));
       return half4(color/9,.86*saturate(exposure*3));
   }
   ENDHLSL
  }
 }
}
