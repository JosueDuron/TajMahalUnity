Shader "TajMahal/DaySkybox"
{
    Properties
    {
        _HorizonColor ("Horizon", Color) = (0.70,0.84,0.94,1)
        _ZenithColor ("Zenith", Color) = (0.25,0.52,0.82,1)
        _GroundColor ("Ground", Color) = (0.42,0.43,0.40,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _HorizonColor;
            fixed4 _ZenithColor;
            fixed4 _GroundColor;
            struct Attributes { float4 vertex : POSITION; };
            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = input.vertex.xyz;
                return output;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                float y = normalize(input.direction).y;
                float horizon = smoothstep(-0.04, 0.34, y);
                float zenith = smoothstep(0.12, 0.95, y);
                fixed3 upper = lerp(_HorizonColor.rgb, _ZenithColor.rgb, zenith);
                fixed3 color = lerp(_GroundColor.rgb, upper, horizon);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
