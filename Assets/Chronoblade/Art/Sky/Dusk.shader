Shader "Chronoblade/Dusk"
{
    Properties { [NoScaleOffset] _Panorama ("Panorama", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex SkyVertex
            #pragma fragment SkyPixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Panorama);
            SAMPLER(sampler_Panorama);
            struct Sky { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Sky SkyVertex(float4 vertex : POSITION)
            {
                Sky result;
                result.position = TransformObjectToHClip(vertex.xyz);
                result.direction = vertex.xyz;
                return result;
            }
            half4 SkyPixel(Sky input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float2 uv = float2(atan2(d.x, d.z) / TWO_PI, asin(clamp(d.y, -1.0, 1.0)) / PI) + 0.5;
                half3 sky = SAMPLE_TEXTURE2D(_Panorama, sampler_Panorama, uv).rgb;
                return half4(sky * (1.12h + 1.45h * smoothstep(.72h, 1.h, sky.g)), 1);
            }
            ENDHLSL
        }
    }
}
