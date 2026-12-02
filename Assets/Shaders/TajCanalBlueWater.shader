Shader "TajMahal/CanalBlueWater"
{
    Properties
    {
        _DeepColor ("Deep Blue", Color) = (0.005, 0.055, 0.62, 1)
        _ShallowColor ("Water Blue", Color) = (0.015, 0.24, 0.96, 1)
        _WaterPattern ("Water Pattern", 2D) = "white" {}
        _PatternTiling ("Pattern Tiling", Float) = 5
        _WaveSpeed ("Wave Speed", Float) = 0.04
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" "RenderType"="Opaque" }
        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_WaterPattern); SAMPLER(sampler_WaterPattern);
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                float _PatternTiling;
                float _WaveSpeed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 worldPos : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = p.positionCS;
                output.worldPos = p.positionWS;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv * _PatternTiling + float2(_Time.y * _WaveSpeed, -_Time.y * _WaveSpeed * .63);
                half pattern = SAMPLE_TEXTURE2D(_WaterPattern, sampler_WaterPattern, uv).r;
                half wave = saturate(.35 + pattern * .35 + sin((input.worldPos.x + input.worldPos.z) * .11 + _Time.y) * .15);
                return half4(lerp(_DeepColor.rgb, _ShallowColor.rgb, wave), 1);
            }
            ENDHLSL
        }
    }
}
