// Camera-facing additive halo for obstruction lights. Grows with distance and mostly ignores fog,
// so far towers read as blinking red points through the haze. Do not mark these objects static:
// static batching bakes the transform and breaks the billboard.
Shader "Beacon/BeaconGlow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.08, 0.03, 1)
        _Intensity ("Intensity", Float) = 1
        _Size ("Size (m)", Float) = 0.8
        _DistanceGrowth ("Size Growth per Meter", Float) = 0.01
        _FogPenetration ("Fog Penetration", Range(0, 1)) = 0.8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                float _Size;
                float _DistanceGrowth;
                half _FogPenetration;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                float size = _Size * (1 + distance(centerWS, GetCameraPositionWS()) * _DistanceGrowth);
                float3 positionVS = TransformWorldToView(centerWS) + float3(input.positionOS.xy * size, 0);
                output.positionCS = TransformWViewToHClip(positionVS);
                output.uv = input.uv * 2 - 1;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half falloff = saturate(1 - length(input.uv));
                half glow = falloff * falloff * 0.6 + pow(falloff, 10) * 4;
                half visibility = lerp(ComputeFogIntensity(input.fogFactor), 1, _FogPenetration);
                return half4(_Color.rgb * (_Intensity * glow * visibility), 0);
            }
            ENDHLSL
        }
    }
}
