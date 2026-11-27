Shader "Nightfall/Harbour Water"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position);
                output.clip = TransformWorldToHClip(output.world);
                output.fog = ComputeFogFactor(output.clip.z);
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 blend = frac(p);
                blend = blend * blend * (3.0 - 2.0 * blend);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1,0)), blend.x),
                    lerp(Hash(cell + float2(0,1)), Hash(cell + 1), blend.x), blend.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float t = _Time.y;
                // Two drifting capillary ripple fields vary direction locally.
                // Filter their amplitude by projected size towards the horizon.
                float low = Noise(p * .10 + float2(t * .018, 0));
                float2 warp = float2(low, Noise(p * .18 + 17.3)) * 1.6;
                float2 a = float2(dot(p, float2(.84, .54)), dot(p, float2(-.54, .84)));
                float2 b = float2(dot(p, float2(.54, -.84)), dot(p, float2(.84, .54)));
                a = a * float2(2.4, .82) + warp + float2(t * .29, t * .08);
                b = b * float2(3.7, 1.3) - warp + float2(-t * .23, t * .11);
                float fine = 1.0 - smoothstep(.16, .85, max(fwidth(p.x), fwidth(p.y)));
                float rippleA = (Noise(a) - .5) * fine;
                float rippleB = (Noise(b) - .5) * fine;
                half3 normal = normalize(half3(.11 * rippleA, 1, .09 * rippleB));
                half3 eye = GetWorldSpaceNormalizeViewDir(input.world);
                half sky = pow(saturate(1 - dot(normal, eye)), 3);
                half shallow = exp(-abs(p.x + 60) / 25);
                half3 water = lerp(half3(.052, .146, .169), half3(.073, .210, .202), shallow);
                half3 colour = lerp(water, half3(.43, .56, .60), .74 * sky);
                colour += .007 * (low - .5) + .011 * rippleA + .009 * rippleB;
                half fog = InitializeInputDataFog(float4(input.world, 1), input.fog);
                return half4(MixFog(colour, fog), 1);
            }
            ENDHLSL
        }
    }
}
