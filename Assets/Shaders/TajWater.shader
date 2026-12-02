Shader "TajMahal/ReflectiveWater"
{
 Properties { _WaterTint("Water tint", Color) = (0.035,0.18,0.23,1) _ReflectionTex("Reflection", 2D) = "black" {} _WaveScale("Wave scale", Float) = 45 _WaveStrength("Wave strength", Range(0,0.04)) = 0.008 _Opacity("Reflection strength", Range(0,1)) = 0.82 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" "RenderType"="Opaque" }
  Pass
  {
   Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_ReflectionTex); SAMPLER(sampler_ReflectionTex);
   CBUFFER_START(UnityPerMaterial)
    half4 _WaterTint; float _WaveScale; float _WaveStrength; float _Opacity;
   CBUFFER_END
   struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
   struct V { float4 positionHCS:SV_POSITION; float4 screenPos:TEXCOORD0; float3 worldPos:TEXCOORD1; };
   V Vert(A i) { V o; VertexPositionInputs p=GetVertexPositionInputs(i.positionOS.xyz); o.positionHCS=p.positionCS; o.screenPos=ComputeScreenPos(p.positionCS); o.worldPos=p.positionWS; return o; }
   half4 Frag(V i):SV_Target
   {
    float2 uv=i.screenPos.xy/max(i.screenPos.w,0.0001);
    float wave=(sin(i.worldPos.x*_WaveScale+_Time.y*1.2)+cos(i.worldPos.z*_WaveScale*0.83+_Time.y))*0.5;
    uv += float2(wave,-wave)*_WaveStrength;
    half4 reflected=SAMPLE_TEXTURE2D(_ReflectionTex,sampler_ReflectionTex,saturate(uv));
    float fresnel=0.35+0.65*saturate(abs(wave));
    return half4(lerp(_WaterTint.rgb,reflected.rgb,_Opacity*fresnel),1);
   }
   ENDHLSL
  }
 }
}
