Shader "TajMahal/ProceduralMarble"
{
 Properties { _BaseMap("Marble veining",2D)="white"{} _BumpMap("Fine surface normal",2D)="bump"{} _BaseColor("Marble tint",Color)=(0.96,0.94,0.88,1) _BumpScale("Detail",Range(0,1))=0.22 _Smoothness("Polish",Range(0,1))=0.42 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
  Pass
  {
   Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST; half4 _BaseColor; float _BumpScale; float _Smoothness;
   CBUFFER_END
   struct A{float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tangentOS:TANGENT; float2 uv:TEXCOORD0;};
   struct V{float4 positionHCS:SV_POSITION; float3 positionWS:TEXCOORD0; float3 normalWS:TEXCOORD1; float4 tangentWS:TEXCOORD2; float2 uv:TEXCOORD3;};
   V vert(A i){V o; VertexPositionInputs p=GetVertexPositionInputs(i.positionOS.xyz); VertexNormalInputs n=GetVertexNormalInputs(i.normalOS,i.tangentOS); o.positionHCS=p.positionCS; o.positionWS=p.positionWS; o.normalWS=n.normalWS; o.tangentWS=float4(n.tangentWS,i.tangentOS.w*GetOddNegativeScale()); o.uv=TRANSFORM_TEX(i.uv,_BaseMap); return o;}
   half4 frag(V i):SV_Target
   {
    half3 n0=normalize(i.normalWS); half3 t=normalize(i.tangentWS.xyz); half3 b=normalize(cross(n0,t)*i.tangentWS.w);
    half3 tn=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale); half3 N=normalize(t*tn.x+b*tn.y+n0*tn.z);
    half4 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;
    InputData d=(InputData)0; d.positionWS=i.positionWS; d.normalWS=N; d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS); d.shadowCoord=TransformWorldToShadowCoord(i.positionWS); d.bakedGI=SampleSH(N); d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionHCS);
    SurfaceData s=(SurfaceData)0; s.albedo=albedo.rgb; s.alpha=1; s.metallic=0.025; s.smoothness=_Smoothness; s.normalTS=tn; s.occlusion=1; s.specular=0.04;
    return UniversalFragmentPBR(d,s);
   }
   ENDHLSL
  }
 }
}
