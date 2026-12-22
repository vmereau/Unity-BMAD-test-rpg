// A smoke column seen from far off. URP's lit particles turn it black from the side away from the sun, because a
// billboard has one normal; smoke scatters light through, so here the sun counts from every side and night still dims it.
Shader "Game/Smoke"
{
    Properties
    {
        _BaseMap ("Puff (alpha)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Sun ("Sun Share", Range(0, 1)) = 0.45
        _Through ("Glow Toward The Sun", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Sun;
                half _Through;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half3 light : TEXCOORD1; float fog : TEXCOORD2; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 p = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(p);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color * _BaseColor;
                Light sun = GetMainLight();
                half through = pow(saturate(dot(normalize(p - GetCameraPositionWS()), sun.direction)), 4.0);
                // Grey smoke under the deep blue night sky read as blue paint: only the sky's brightness counts.
                half sky = Luminance(SampleSH(half3(0, 1, 0)));
                output.light = sky + sun.color * (_Sun + _Through * through);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 puff = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * input.color;
                puff.rgb = MixFog(puff.rgb * input.light, input.fog);
                return puff;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
