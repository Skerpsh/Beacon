// Full-screen UI material that presents the low-resolution world target:
// ordered (Bayer) dithering, color quantization in sRGB space and a soft vignette.
Shader "Beacon/RetroScreen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "black" {}
        _ColorSteps ("Color Steps per Channel", Range(2, 256)) = 24
        _DitherStrength ("Dither Strength", Range(0, 1)) = 1
        _Vignette ("Vignette", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            half _ColorSteps;
            half _DitherStrength;
            half _Vignette;

            static const half Bayer4x4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb;
                color = LinearToSRGB(saturate(color));

                uint2 pixel = (uint2)(input.uv * _MainTex_TexelSize.zw) % 4u;
                half threshold = (Bayer4x4[pixel.y * 4u + pixel.x] + 0.5) / 16.0 - 0.5;
                half steps = _ColorSteps - 1;
                color = floor(color * steps + 0.5 + threshold * _DitherStrength) / steps;

                half2 centered = input.uv * 2 - 1;
                color *= 1 - _Vignette * saturate(dot(centered, centered) * 0.5);

                return half4(SRGBToLinear(saturate(color)), 1);
            }
            ENDHLSL
        }
    }
}
