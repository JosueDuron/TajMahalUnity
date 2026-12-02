Shader "TajMahal/StarfieldSky"
{
 Properties { _TopColor("Zenith",Color)=(.012,.025,.10,1) _HorizonColor("Horizon",Color)=(.10,.08,.20,1) _StarDensity("Star density",Range(80,1200))=520 _StarBrightness("Star brightness",Range(0,3))=1.25 }
 SubShader
 {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _TopColor; half4 _HorizonColor; float _StarDensity; float _StarBrightness;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;}; struct V{float4 positionHCS:SV_POSITION; float3 direction:TEXCOORD0;};
   V vert(A i){V o; o.positionHCS=TransformObjectToHClip(i.positionOS.xyz); o.direction=i.positionOS.xyz; return o;}
   float hash31(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
   half4 frag(V i):SV_Target
   {
    float3 d=normalize(i.direction); float h=saturate(d.y*.85+.18); half3 sky=lerp(_HorizonColor.rgb,_TopColor.rgb,smoothstep(0,1,h));
    float3 cell=floor(d*_StarDensity); float r=hash31(cell); float twinkle=0.82+0.18*sin(_Time.y*1.7+r*80);
    float star=step(.9978,r)*step(.05,d.y)*twinkle*_StarBrightness;
    float bright=step(.9996,r)*step(.12,d.y)*twinkle*_StarBrightness*2.0;
    sky+=star*.72+bright; return half4(sky,1);
   }
   ENDHLSL
  }
 }
}
