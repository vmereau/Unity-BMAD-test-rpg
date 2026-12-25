// The ground men and rain have worked on: the banks under the camp's palisades and the spoil at the logs' feet
// (Editor/World/PalisadeFootBuilder). Every map is projected from the world's three axes, so a 7 m bank shows no stretched
// texel, and the earth on flat ground lies exactly as the terrain layer of the same texture does (same tile, same origin).
// Mesh contract, vertex colour: r = rock (1) or earth (0), g = the ground map laid on top (turf on a lip, pebbly earth on
// spoil), b = wet, a = open to the sky (1) or shut in (0). uv.x = dressed: how far men have cut the face (0: not at all; a
// mesh without uv is not). _PlainRock is for models that hold neither: rock hacked open all over.
Shader "Game/FootEarth"
{
    Properties
    {
        _EarthMap ("Earth", 2D) = "white" {}
        [NoScaleOffset][Normal] _EarthBump ("Earth Normal", 2D) = "bump" {}
        _EarthColor ("Earth Tint", Color) = (0.68, 0.6, 0.52, 1)
        _EarthTile ("Earth Metres Per Tile", Float) = 2.5
        _RockMap ("Rock", 2D) = "white" {}
        [NoScaleOffset][Normal] _RockBump ("Rock Normal", 2D) = "bump" {}
        _RockColor ("Rock Tint", Color) = (1, 1, 1, 1)
        _RockTile ("Rock Metres Per Tile", Float) = 4
        _RockGrey ("Rock Greyness", Range(0, 1)) = 0
        _TopMap ("Ground On Top", 2D) = "white" {}
        _TopColor ("Ground On Top Tint", Color) = (1, 1, 1, 1)
        _TopTile ("Ground On Top Metres Per Tile", Float) = 5
        _BumpScale ("Normal Strength", Float) = 1
        _Smoothness ("Dry Smoothness", Range(0, 1)) = 0.08
        _WetSmoothness ("Wet Smoothness", Range(0, 1)) = 0.5
        _WetDarken ("Wet Darkening", Range(0, 1)) = 0.45
        _Facets ("Rock Facets", Range(0, 1)) = 0.6
        _Sharpness ("Rock Edge Sharpness", Range(1, 12)) = 5
        _PickDepth ("Pick Mark Depth", Range(0, 2)) = 0.42
        [Toggle] _PlainRock ("No Vertex Data: Hacked Rock", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _EarthMap_ST;
            float4 _RockMap_ST;
            float4 _TopMap_ST;
            half4 _EarthColor;
            half4 _RockColor;
            half4 _TopColor;
            float _EarthTile;
            float _RockTile;
            float _TopTile;
            half _RockGrey;
            half _BumpScale;
            half _Smoothness;
            half _WetSmoothness;
            half _WetDarken;
            half _Sharpness;
            half _Facets;
            half _PickDepth;
            half _PlainRock;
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
            #pragma multi_compile_fog

            TEXTURE2D(_EarthMap); SAMPLER(sampler_EarthMap);
            TEXTURE2D(_EarthBump); SAMPLER(sampler_EarthBump);
            TEXTURE2D(_RockMap);
            TEXTURE2D(_RockBump);
            TEXTURE2D(_TopMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                half dressed : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = lerp(input.color, half4(1, 0, 0, 1), _PlainRock);
                output.dressed = lerp(saturate(input.uv.x), 0.7, _PlainRock);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half3 Tri(TEXTURE2D_PARAM(map, samp), float3 p, half3 w)
            {
                return SAMPLE_TEXTURE2D(map, samp, p.zy).rgb * w.x + SAMPLE_TEXTURE2D(map, samp, p.xz).rgb * w.y
                    + SAMPLE_TEXTURE2D(map, samp, p.xy).rgb * w.z;
            }

            // Each plane's detail is added to the surface's own normal in that plane.
            half3 TriNormal(TEXTURE2D_PARAM(map, samp), float3 p, half3 w, half3 n, half scale)
            {
                half2 x = UnpackNormalScale(SAMPLE_TEXTURE2D(map, samp, p.zy), scale).xy;
                half2 y = UnpackNormalScale(SAMPLE_TEXTURE2D(map, samp, p.xz), scale).xy;
                half2 z = UnpackNormalScale(SAMPLE_TEXTURE2D(map, samp, p.xy), scale).xy;
                return normalize(n + half3(0, x.y, x.x) * w.x + half3(y.x, 0, y.y) * w.y + half3(z.x, z.y, 0) * w.z);
            }

            float Hash(float2 c)
            {
                return frac(sin(dot(c, float2(127.1, 311.7))) * 43758.5453);
            }

            // What a pick leaves on a face: rows of short grooves struck slantwise, each row on its own slant and in its own place.
            // xy: the lean of the surface across a groove (along the face, up); z: 1 at the bottom of a groove.
            half3 Picks(float2 p)
            {
                const float ROW = 0.37, PITCH = 0.075;
                float row = floor(p.y / ROW + 0.35 * sin(p.x * 1.7));
                float slant = 0.45 + 0.5 * Hash(float2(row, 3.0));
                float2 across = normalize(float2(1.0, slant * (frac(row * 0.5) < 0.25 ? 1.0 : 0.8)));
                float t = dot(p, across) / PITCH + Hash(float2(row, 9.0)) * 7.0 + 0.8 * sin(p.x * 2.3 + row) + 0.3 * sin(p.y * 7.0 + p.x * 3.1);
                float stroke = floor(t), x = frac(t) * 2.0 - 1.0;
                float struck = step(0.45, Hash(float2(stroke, row)));              // some strokes missed, or have weathered off
                struck *= smoothstep(-0.25, 0.5, sin(p.x * 1.13 + 2.0 * sin(p.y * 0.9)) + 0.6 * sin(p.y * 2.3 + p.x * 0.7));   // and whole patches have
                float seen = saturate(1.3 - fwidth(t) * 2.2);                      // gone before they are finer than a pixel
                float deep = 1.0 - abs(x);
                return half3(across * (sign(x) * smoothstep(0.0, 0.35, abs(x)) * (1.0 - smoothstep(0.75, 1.0, abs(x)))), deep * deep) * (struck * seen);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half3 w = pow(abs(n), 4.0);
                w /= w.x + w.y + w.z;
                float3 p = input.positionWS;

                half3 earth = Tri(TEXTURE2D_ARGS(_EarthMap, sampler_EarthMap), p / _EarthTile, w) * _EarthColor.rgb;
                half3 rock = Tri(TEXTURE2D_ARGS(_RockMap, sampler_EarthMap), p / _RockTile, w);
                rock = lerp(rock, dot(rock, half3(0.3, 0.59, 0.11)).xxx, _RockGrey) * _RockColor.rgb;
                half3 top = Tri(TEXTURE2D_ARGS(_TopMap, sampler_EarthMap), p / _TopTile, w) * _TopColor.rgb;

                // The darker (deeper) grains of the rock fill with earth first, so the two meet along the rock's own cracks.
                half height = dot(rock, half3(0.6, 0.6, 0.6));
                half share = saturate((input.color.r - 0.5) * _Sharpness + (height - 0.35) * 2.0 + 0.5);
                share = input.color.r <= 0.02 ? 0.0 : (input.color.r >= 0.98 ? 1.0 : share);
                half cover = saturate(input.color.g * 1.6 - 0.3 + (dot(top, half3(1, 1, 1)) - 0.5) * 0.5);

                // Rock breaks along flat faces: its shading leans on the triangle's own plane, earth stays round.
                half3 flatN = normalize(cross(ddy(p), ddx(p)));
                flatN *= dot(flatN, n) < 0.0 ? -1.0 : 1.0;
                half3 rockN = normalize(lerp(n, flatN, _Facets));

                // Upright faces only: picks bite the front of a block, feet and rain wear its top.
                half dressed = input.dressed * share * saturate(1.4 - abs(n.y) * 1.6);
                if (dressed > 0.01)
                {
                    half sideX = w.x / max(w.x + w.z, 0.001);
                    half3 px = Picks(p.zy), pz = Picks(p.xy + 5.0);
                    rockN = normalize(rockN + _PickDepth * dressed * (half3(0, px.y, px.x) * sideX + half3(pz.x, pz.y, 0) * (1.0 - sideX)));
                    rock *= 1.0 + dressed * (0.08 - 0.28 * lerp(pz.z, px.z, sideX));   // bruised stone is paler, its grooves hold dirt
                }

                half3 albedo = lerp(earth, rock, share);
                half3 normalWS = normalize(lerp(
                    TriNormal(TEXTURE2D_ARGS(_EarthBump, sampler_EarthBump), p / _EarthTile, w, n, _BumpScale),
                    TriNormal(TEXTURE2D_ARGS(_RockBump, sampler_EarthBump), p / _RockTile, w, rockN, _BumpScale), share));
                albedo = lerp(albedo, top, cover);
                half wet = input.color.b;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo * (1.0 - _WetDarken * wet) * lerp(0.2, 1.0, input.color.a);
                surface.smoothness = lerp(_Smoothness, _WetSmoothness, wet);
                surface.occlusion = input.color.a;
                surface.normalTS = half3(0, 0, 1);
                surface.alpha = 1.0;

                InputData inputData = (InputData)0;
                inputData.positionWS = p;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(p);
                inputData.shadowCoord = TransformWorldToShadowCoord(p);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                return half4(MixFog(color.rgb, input.fogFactor), 1.0);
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

            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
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
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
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
