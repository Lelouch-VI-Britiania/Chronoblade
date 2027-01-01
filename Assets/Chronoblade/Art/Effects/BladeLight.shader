Shader "Chronoblade/Blade Light"
{
    Properties
    {
        _Intensity ("Intensity", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : TEXCOORD0;
                half edge : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.color = half4(color.rgb * _Intensity, color.a);
                output.edge = uv.x;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // UV.x runs from -1 to +1 across every ribbon, shard and wake.
                half coverage = 1.0h - smoothstep(0.0h, 1.0h, abs(input.edge));
                return half4(input.color.rgb, input.color.a * coverage);
            }
            ENDHLSL
        }
    }
}
