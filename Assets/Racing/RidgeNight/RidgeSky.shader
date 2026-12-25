Shader "Ridge/Mountain night"
{
 SubShader
 {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Varyings { float4 clip : SV_POSITION; float3 dir : TEXCOORD0; };
   Varyings Vert(float4 vertex : POSITION)
   {
       Varyings o;
       o.clip = TransformObjectToHClip(vertex.xyz);
       o.dir = vertex.xyz;
       return o;
   }
   float Ridge(float a)
   {
       return .095 + .065*sin(3*a) + .042*cos(7*a) + .017*sin(23*a)
           + .009*sin(57*a) + .003*cos(143*a) + .002*sin(337*a);
   }
   half4 Frag(Varyings i) : SV_Target
   {
       float3 d = normalize(i.dir);
       float a = atan2(d.z,d.x);
       float3 fog = unity_FogColor.rgb;
       float3 sky = lerp(float3(.012,.013,.014),float3(.001,.0012,.0014),smoothstep(0,.55,d.y));
       float farPeak = smoothstep(-.002,.002,d.y - Ridge(a+2)*1.4);
       float nearPeak = smoothstep(-.002,.002,d.y - Ridge(a));
       float3 result = lerp(fog,lerp(fog*1.45,sky,farPeak),nearPeak);
       return half4(lerp(fog,result,smoothstep(0,.07,d.y)),1);
   }
   ENDHLSL
  }
 }
}
