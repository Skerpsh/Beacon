// Lit surface with a retro look: per-pixel Lambert lighting, URP shadows and fog,
// plus PS1-style vertex snapping to the low-resolution grid published by RetroCamera.
// Supports the main light and per-object additional lights (Forward rendering path).
// The ground can paint gravel and worn earth from a world-space mask, so roads lie exactly on the terrain,
// and shows bare rock, facet by facet, wherever it is too steep for grass. Water ripples and reflects the sky.
Shader "Beacon/RetroLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 0)
        _VertexSnap ("Vertex Snap", Range(0, 1)) = 1
        [Toggle] _UseVertexColor ("Tint by Vertex Color", Float) = 0
        [Toggle(_GROUND_MASK)] _GroundMaskOn ("Paint Ground from Mask", Float) = 0
        [NoScaleOffset] _GroundMask ("Ground Mask (R: 0 grass, 0.5 track, 1 gravel)", 2D) = "black" {}
        _GroundMaskRect ("Ground Mask Rect (min x, min z, 1/width, 1/depth)", Vector) = (0, 0, 1, 1)
        [NoScaleOffset] _GravelMap ("Gravel Texture", 2D) = "white" {}
        _GravelTiling ("Gravel Tiling per Metre", Float) = 0.25
        _GravelColor ("Gravel Color", Color) = (0.45, 0.42, 0.37, 1)
        _TrackColor ("Track Color (A: cover)", Color) = (0.3, 0.25, 0.19, 0.85)
        _FaceColor ("Steep Face Color", Color) = (0.5, 0.47, 0.42, 1)
        [NoScaleOffset] _FaceMap ("Steep Face Texture", 2D) = "white" {}
        _FaceTiling ("Steep Face Tiling per Metre", Float) = 0.12
        [Toggle(_WATER)] _WaterOn ("Water Surface (Albedo is the ripple texture)", Float) = 0
        _RippleTiling ("Ripple Tiling per Metre", Float) = 0.09
        _Reflection ("Sky Reflection", Range(0, 1)) = 0.85
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _GROUND_MASK
            #pragma shader_feature_local_fragment _WATER

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_GroundMask);
            SAMPLER(sampler_GroundMask);
            TEXTURE2D(_GravelMap);
            SAMPLER(sampler_GravelMap);
            TEXTURE2D(_FaceMap);
            SAMPLER(sampler_FaceMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _VertexSnap;
                half _UseVertexColor;
                float4 _GroundMaskRect;
                float _GravelTiling;
                half4 _GravelColor;
                half4 _TrackColor;
                half4 _FaceColor;
                float _FaceTiling;
                float _RippleTiling;
                half _Reflection;
            CBUFFER_END

            // x, y: target resolution, z: global snap strength. Set by RetroCamera; zero when inactive.
            float4 _RetroParams;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 tint : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 SnapToGrid(float4 positionCS)
            {
                float strength = _VertexSnap * _RetroParams.z;
                if (strength <= 0 || positionCS.w <= 0) return positionCS;
                float2 grid = _RetroParams.xy * 0.5;
                float2 ndc = positionCS.xy / positionCS.w;
                float2 snapped = round(ndc * grid) / grid;
                positionCS.xy = lerp(ndc, snapped, strength) * positionCS.w;
                return positionCS;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float4 positionCS = TransformWorldToHClip(output.positionWS);
                output.fogFactor = ComputeFogFactor(positionCS.z);
                output.positionCS = SnapToGrid(positionCS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                // Meshes without a color stream may read zeros, so the tint is opt-in per material.
                output.tint = lerp(half3(1, 1, 1), input.color.rgb, _UseVertexColor);
                return output;
            }

            half3 Lambert(Light light, half3 normalWS)
            {
                half attenuation = light.distanceAttenuation * light.shadowAttenuation;
                return light.color * (attenuation * saturate(dot(normalWS, light.direction)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 normalWS = normalize(input.normalWS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb * input.tint;

                #if defined(_GROUND_MASK)
                // 0 grass, 0.5 a worn track, 1 gravel; the edges of gravel pass through earth, as real road edges do.
                half mask = SAMPLE_TEXTURE2D(_GroundMask, sampler_GroundMask, (input.positionWS.xz - _GroundMaskRect.xy) * _GroundMaskRect.zw).r;
                half gravel = saturate(mask * 2 - 1);
                half3 grit = SAMPLE_TEXTURE2D(_GravelMap, sampler_GravelMap, input.positionWS.xz * _GravelTiling).rgb;
                half cover = smoothstep(0.05, 0.45, mask) * lerp(_TrackColor.a, 1, gravel);
                albedo = lerp(albedo, grit * lerp(_TrackColor.rgb, _GravelColor.rgb, gravel), cover);

                // Faces too steep for grass are bare rock: lit facet by facet and textured across the face rather than
                // smeared down it, so a cliff reads as broken stone instead of a smooth sheet.
                float3 facet = normalize(cross(ddy(input.positionWS), ddx(input.positionWS)));
                facet = dot(facet, normalWS) < 0 ? -facet : facet; // derivatives run differently on different graphics APIs
                half steep = smoothstep(0.8, 0.6, min(normalWS.y, facet.y));
                float2 across = abs(facet.x) > abs(facet.z) ? input.positionWS.zy : input.positionWS.xy;
                half3 face = SAMPLE_TEXTURE2D(_FaceMap, sampler_FaceMap, across * _FaceTiling).rgb
                    * (0.7 + 0.6 * SAMPLE_TEXTURE2D(_FaceMap, sampler_FaceMap, across * (_FaceTiling * 0.29) + 0.37).g); // no visible repeat
                albedo = lerp(albedo, face * _FaceColor.rgb, steep);
                normalWS = normalize(lerp(normalWS, facet, steep));
                #endif

                #if defined(_WATER)
                // Wind ripples: two layers of the texture drift across each other and tilt the surface.
                float2 ripples = input.positionWS.xz * _RippleTiling;
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, ripples * float2(1.0, 2.5) + _Time.y * float2(0.011, 0.023)).r;
                half b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, ripples * float2(1.7, 3.9) - _Time.y * float2(0.017, 0.013)).r;
                normalWS = normalize(half3((a - 0.5) * 0.35, 1, (b - 0.5) * 0.35));
                albedo = _BaseColor.rgb;
                #endif

                half3 lighting = SampleSH(normalWS);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord, input.positionWS, half4(1, 1, 1, 1));
                lighting += Lambert(mainLight, normalWS);

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint lightIndex = 0u; lightIndex < lightCount; ++lightIndex)
                {
                    lighting += Lambert(GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1)), normalWS);
                }
                #endif

                half3 color = albedo * lighting + _EmissionColor.rgb;

                #if defined(_WATER)
                // The sky (the fog's colour, a little darkened by the water) shows more the flatter you look, and the sun glints.
                half3 view = normalize(_WorldSpaceCameraPos - input.positionWS);
                half fresnel = 0.05 + 0.95 * pow(1 - saturate(dot(view, normalWS)), 5);
                color = lerp(color, unity_FogColor.rgb * 0.8, fresnel * _Reflection);
                half3 halfway = normalize(mainLight.direction + view);
                color += mainLight.color * (pow(saturate(dot(normalWS, halfway)), 60) * mainLight.shadowAttenuation * 0.2);
                #endif

                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Shadows, depth and lightmap baking reuse URP's own passes; they read the same property names.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/Meta"
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
