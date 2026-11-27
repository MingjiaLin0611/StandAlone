Shader "Nightfall/Saki Menu Toon"
{
    Properties
    {
        [MainTexture] _BaseMap("Base colour", 2D) = "white" {}
        [NoScaleOffset] _ShadowMap("Painted shadow (black is shade)", 2D) = "white" {}
        [NoScaleOffset] _HighlightMap("Painted highlight", 2D) = "black" {}
        _ShadowTint("Shade multiplier", Color) = (0.72, 0.76, 0.87, 1)
        _HighlightStrength("Highlight strength", Range(0, 1)) = 0.5
        _BandStart("Shade starts at N dot L", Range(-1, 1)) = -0.05
        _BandWidth("Light transition width", Range(0.01, 1)) = 0.22
        _Cutoff("Alpha cutoff", Range(0, 1)) = 0.3
        [HideInInspector] _BaseColor("Base tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        ZWrite On

        HLSLINCLUDE
        #define _ALPHATEST_ON 1
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

        TEXTURE2D(_ShadowMap);
        SAMPLER(sampler_ShadowMap);
        TEXTURE2D(_HighlightMap);
        SAMPLER(sampler_HighlightMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half _HighlightStrength;
            half _BandStart;
            half _BandWidth;
            half _Cutoff;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Menu Toon"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex ToonVertex
            #pragma fragment ToonFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings ToonVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 ToonFragment(Varyings input) : SV_Target
            {
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(base.a - _Cutoff);
                Light key = GetMainLight();
                half incidence = dot(NormalizeNormalPerPixel(input.normalWS), key.direction);
                half band = smoothstep(_BandStart, _BandStart + _BandWidth, incidence);
                half keyStrength = saturate(Max3(key.color.r, key.color.g, key.color.b));

                // The artist painted permanent shade at the roots, ears and below the chin.
                // White areas can turn into shade as the surface turns away from the key.
                half paintedLight = SAMPLE_TEXTURE2D(_ShadowMap, sampler_ShadowMap, input.uv).r;
                half lit = paintedLight * band * keyStrength;
                half3 colour = base.rgb * lerp(_ShadowTint.rgb, half3(1, 1, 1), lit);
                half highlight = SAMPLE_TEXTURE2D(_HighlightMap, sampler_HighlightMap, input.uv).r;
                // Match the pale blue overlay of the Blender hair material. Retain
                // some painted sheen even when a strand turns away from the light.
                const half3 sheen = half3(0.649, 0.698, 0.720);
                half3 overlay = lerp(2 * colour * sheen, 1 - 2 * (1 - colour) * (1 - sheen),
                                     step(0.5, colour));
                colour = lerp(colour, overlay, highlight * lerp(0.65, 1, band) * keyStrength * _HighlightStrength);
                return half4(colour, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/UnlitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
