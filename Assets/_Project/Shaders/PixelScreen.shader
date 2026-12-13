// An unlit screen showing a small pixel texture up close and at an angle: every texel keeps hard, even edges,
// with only the one screen pixel on each texel border blended, so text stays crisp at any scale or tilt.
// The texture must use bilinear filtering.
Shader "Beacon/PixelScreen"
{
    Properties
    {
        [MainTexture] _BaseMap ("Screen", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Unlit"

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseMap_TexelSize;
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 texel = input.uv * _BaseMap_TexelSize.zw;
                float2 seam = floor(texel + 0.5);
                float2 footprint = max(fwidth(texel), 1e-5);
                texel = seam + clamp((texel - seam) / footprint, -0.5, 0.5);
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, texel * _BaseMap_TexelSize.xy) * _BaseColor;
            }
            ENDHLSL
        }
    }
}
