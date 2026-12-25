Shader "Ridge/Air drag"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+60" }
  Pass
  {
   Cull Off ZWrite Off ZTest Always Blend SrcAlpha One
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float _AirSpeed;
   float _Travel;
   struct Output { float4 position:SV_POSITION; };
   Output Vert(float4 vertex:POSITION)
   {
       Output o;
       o.position=float4(vertex.xy,0,1);
       return o;
   }
   half4 Frag(Output i):SV_Target
   {
       float2 p=GetNormalizedScreenSpaceUV(i.position)-float2(.5,.49);
       float side=smoothstep(.29,.50,abs(p.x));
       clip(side-.001);
       float radius=abs(p.x);
       float slope=p.y/radius;
       float lane=slope*14+step(0,p.x)*43;
       float seed=frac(sin(floor(lane)*31.19)*531.1);
       float phase=frac(radius*2.65+seed*8-_Travel);
       float curl=(radius-.3)*(radius-.3)*4*(seed-.5);
       float width=abs(frac(lane)-.5+curl);
       float streak=exp(-width*width*510)*smoothstep(.06,.32,phase)*(1-smoothstep(.32,.49,phase));
       float strength=side*_AirSpeed*streak*step(.61,seed)*(.0015+.005*seed);
       return half4(.59,.72,.83,strength);
   }
   ENDHLSL
  }
 }
}







