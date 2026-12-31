// Rock models of Area 1's mountains in the same stone as the terrain's cliffs (NordicStone.hlsl): textures projected from the world's three
// axes, two sizes of relief, moss and snow by height and slope. No UVs are needed; a model's own normal map (UV) can add its shape.
// _Local: 1 for a rock that moves (the loose rock), its texture then follows it.
Shader "Game/NordicRock"
{
    Properties
    {
        _StoneMap ("Stone", 2D) = "grey" {}
        [NoScaleOffset][Normal] _StoneBump ("Stone Normal", 2D) = "bump" {}
        [NoScaleOffset] _StoneRelief ("Stone Occlusion, Roughness, Height", 2D) = "white" {}
        _StoneTile ("Metres Per Tile", Float) = 5
        _CragTile ("Metres Per Tile, Large Relief", Float) = 19
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        _CragScale ("Large Relief Strength", Range(0, 2)) = 0.8
        [NoScaleOffset][Normal] _OwnBump ("Model's Own Normal (UV)", 2D) = "bump" {}
        _OwnScale ("Model's Own Normal Strength", Range(0, 2)) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Facets ("Flat Faces", Range(0, 1)) = 0
        _Moss ("Moss", Range(0, 1.5)) = 1
        _Snow ("Snow", Range(0, 1.5)) = 1
        [Toggle] _Local ("Texture Follows The Object", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "NordicStone.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _StoneMap_ST;
            half4 _Tint;
            float _StoneTile;
            float _CragTile;
            half _BumpScale;
            half _CragScale;
            half _OwnScale;
            half _Facets;
            half _Moss;
            half _Snow;
            half _Local;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"

            TEXTURE2D(_StoneMap); SAMPLER(sampler_StoneMap);
            TEXTURE2D(_StoneBump); SAMPLER(sampler_StoneBump);
            TEXTURE2D(_StoneRelief);
            TEXTURE2D(_OwnBump);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float3 at : TEXCOORD3;          // where the texture is read
                float3 uvFog : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
                output.at = _Local > 0.5 ? input.positionOS.xyz : output.positionWS;
                output.uvFog = float3(input.uv, ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half3 Lean(float3 p, half3 w, half scale)
            {
                half2 x = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneBump, sampler_StoneBump, p.zy), scale).xy;
                half2 y = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneBump, sampler_StoneBump, p.xz), scale).xy;
                half2 z = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneBump, sampler_StoneBump, p.xy), scale).xy;
                return half3(0, x.y, x.x) * w.x + half3(y.x, 0, y.y) * w.y + half3(z.x, z.y, 0) * w.z;
            }

            half3 Tri(TEXTURE2D_PARAM(map, samp), float3 p, half3 w)
            {
                return SAMPLE_TEXTURE2D(map, samp, p.zy).rgb * w.x + SAMPLE_TEXTURE2D(map, samp, p.xz).rgb * w.y + SAMPLE_TEXTURE2D(map, samp, p.xy).rgb * w.z;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.positionCS);
                #endif
                float3 p = input.positionWS, at = input.at;
                half3 n = normalize(input.normalWS);
                half3 side = normalize(input.tangentWS.xyz + half3(1e-4, 0, 0));
                half3 own = UnpackNormalScale(SAMPLE_TEXTURE2D(_OwnBump, sampler_StoneBump, input.uvFog.xy), _OwnScale);
                half3 shape = _OwnScale > 0.0 ? normalize(own.x * side + own.y * input.tangentWS.w * cross(n, side) + own.z * n) : n;
                half3 flatN = normalize(cross(ddy(p), ddx(p)));
                flatN *= dot(flatN, n) < 0.0 ? -1.0 : 1.0;
                shape = normalize(lerp(shape, flatN, _Facets));

                half3 w = pow(abs(_Local > 0.5 ? TransformWorldToObjectNormal(n) : n), 5.0);
                w /= w.x + w.y + w.z;
                half3 relief = Tri(TEXTURE2D_ARGS(_StoneRelief, sampler_StoneMap), at / _StoneTile, w);
                half3 stone = Tri(TEXTURE2D_ARGS(_StoneMap, sampler_StoneMap), at / _StoneTile, w);
                half crag = Tri(TEXTURE2D_ARGS(_StoneRelief, sampler_StoneMap), at / _CragTile, w).b;
                half3 normalWS = normalize(shape + Lean(at / _StoneTile, w, _BumpScale) + Lean(at / _CragTile, w, _CragScale));

                half height = relief.b * 0.6 + crag * 0.4;
                half3 albedo = stone * StoneTint(p, shape) * _Tint.rgb * (0.70 + 0.80 * height);
                half moss = saturate(StoneMoss(p, normalWS, height) * _Moss), snow = saturate(StoneSnow(p, normalWS, height) * _Snow);
                albedo = lerp(albedo, MOSS_LOOK * (0.6 + 0.9 * relief.b), moss * 0.85);
                albedo = lerp(albedo, SNOW_LOOK, snow);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = lerp(0.16, 0.24, snow);
                surface.occlusion = lerp(0.45 + 0.55 * relief.r, 1.0, snow * 0.7);
                surface.normalTS = half3(0, 0, 1);
                surface.alpha = 1.0;

                InputData inputData = (InputData)0;
                inputData.positionWS = p;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalize(lerp(normalWS, normalize(shape + (normalWS - shape) * 0.35), snow));
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(p);
                inputData.shadowCoord = TransformWorldToShadowCoord(p);
                inputData.fogCoord = input.uvFog.z;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                return half4(MixFog(color.rgb, input.uvFog.z), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition - positionWS);
                #else
                float3 direction = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, direction)));
            }

            half4 Frag() : SV_Target { return 0; }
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
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes input) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(input); return TransformObjectToHClip(input.positionOS.xyz); }
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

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
