// The ring of snowy peaks beyond the two terrains (Editor/World/Area1Mountains): kilometres away, so it takes the sun and the sky's light
// but no shadow map, and its own haze in place of the scene's fog, which would hide it whole. The haze takes the fog's colour, so it
// follows day and night.
Shader "Game/FarPeaks"
{
    Properties
    {
        _StoneMap ("Stone", 2D) = "grey" {}
        [NoScaleOffset][Normal] _StoneBump ("Stone Normal", 2D) = "bump" {}
        _Tile ("Metres Per Tile", Float) = 260
        _FineTile ("Metres Per Tile, Fine", Float) = 60
        _BumpScale ("Normal Strength", Range(0, 3)) = 1.6
        _HazeColor ("Haze Over The Fog's Colour", Color) = (0.86, 0.98, 1.16, 1)
        _HazeAt ("Metres To Two Thirds Haze", Float) = 2600
        _HazeMost ("Most Haze", Range(0, 1)) = 0.86
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+20" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "NordicStone.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _StoneMap_ST;
            half4 _HazeColor;
            float _Tile;
            float _FineTile;
            float _HazeAt;
            half _BumpScale;
            half _HazeMost;
        CBUFFER_END
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
        Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(normalOS);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            TEXTURE2D(_StoneMap); SAMPLER(sampler_StoneMap);
            TEXTURE2D(_StoneBump); SAMPLER(sampler_StoneBump);

            half3 Lean(float3 p, half3 w, half scale)
            {
                half2 x = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneBump, sampler_StoneBump, p.zy), scale).xy;
                half2 y = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneBump, sampler_StoneBump, p.xz), scale).xy;
                half2 z = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneBump, sampler_StoneBump, p.xy), scale).xy;
                return half3(0, x.y, x.x) * w.x + half3(y.x, 0, y.y) * w.y + half3(z.x, z.y, 0) * w.z;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                half3 n = normalize(input.normalWS), w = pow(abs(n), 4.0);
                w /= w.x + w.y + w.z;
                half3 bumped = normalize(n + Lean(p / _Tile, w, _BumpScale) + Lean(p / _FineTile, w, _BumpScale * 0.7));
                half broken = StoneNoise(p / 90.0) * 0.6 + StoneNoise(p / 27.0) * 0.4;
                half snow = smoothstep(0.62, 0.80, bumped.y * 0.85 + broken * 0.36 + 0.10 * smoothstep(80.0, 420.0, p.y) + 0.06 * n.z);
                half3 stone = SAMPLE_TEXTURE2D(_StoneMap, sampler_StoneMap, p.xz / _Tile).rgb * lerp(STONE_DARK, STONE_LOOK, broken);
                half3 albedo = lerp(stone, SNOW_LOOK, snow * smoothstep(20.0, 110.0, p.y));

                Light sun = GetMainLight();
                half3 lit = albedo * (sun.color * saturate(dot(bumped, sun.direction)) + SampleSH(bumped));
                float3 to = p - _WorldSpaceCameraPos;
                float far = length(to);
                half haze = _HazeMost * (1.0 - exp(-far / _HazeAt)) * lerp(1.0, 0.72, smoothstep(0.05, 0.22, to.y / far));      // thicker at the feet
                half3 air = unity_FogColor.rgb * _HazeColor.rgb * (1.0 + 0.5 * pow(saturate(dot(to / far, sun.direction)), 6.0) * saturate(Luminance(sun.color)));
                return half4(lerp(lit, air, haze), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormalWS = saturate(PackNormalOctQuadEncode(normalWS) * 0.5 + 0.5);
                return half4(PackFloat2To888(octNormalWS), 0.0);
                #else
                return half4(normalWS, 0.0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
