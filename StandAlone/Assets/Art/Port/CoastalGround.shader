Shader "Nightfall/Coastal ground"
{
    Properties
    {
        _Grass("Grass verge", 2D) = "white" {}
        _Litter("Forest floor", 2D) = "white" {}
        _Rock("Rock and moss", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
            TEXTURE2D(_Litter); SAMPLER(sampler_Litter);
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            struct Attributes { float4 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half3 normal : TEXCOORD1; half3 weightsFog : TEXCOORD2; float3 ws : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.pos.xyz);
                o.pos = pos.positionCS;
                o.ws = pos.positionWS;
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.weightsFog = half3(v.color.rg, ComputeFogFactor(o.pos.z));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 grass = SAMPLE_TEXTURE2D(_Grass,sampler_Grass,i.uv / 4).rgb;
                half3 litter = SAMPLE_TEXTURE2D(_Litter,sampler_Litter,i.uv / 3.1).rgb;
                half3 rock = SAMPLE_TEXTURE2D(_Rock,sampler_Rock,i.uv / 11).rgb;
                half3 albedo = lerp(lerp(grass,litter,i.weightsFog.x),rock,i.weightsFog.y);
                half3 n = normalize(i.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half3 lit = albedo * (SampleSH(n) + sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation);
                return half4(MixFog(lit,i.weightsFog.z),1);
            }
            ENDHLSL
        }
    }
}
