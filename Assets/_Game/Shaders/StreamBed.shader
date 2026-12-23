// The pebble bed of a stream: a strip draped a few centimetres over the terrain (StreamBedMesh), drawn right after it
// and before every other opaque, like the camp's ground marks (Game/GroundMark). Lit, tiled in world metres.
// Mesh contract: uv = world metres (x, z), vertex colour a = cover (1 in the bed, 0 at the strip's edge),
// r = wet (1 at and under the waterline, 0 on dry ground). The edge breaks up along the texture's height: the
// largest pebbles are the last to go under the earth.
// No depth, depth-normals or shadow pass: the terrain under it writes those. Needs depth priming off (PC_Renderer).
Shader "Game/StreamBed"
{
    Properties
    {
        _BaseMap ("Base Color", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset][Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1
        [NoScaleOffset] _MaskMap ("Mask (R occlusion, G roughness, B height)", 2D) = "white" {}
        _Tile ("Metres Per Tile", Float) = 2.2
        _WetDarken ("Wet Darkening", Range(0, 1)) = 0.45
        _WetSmoothness ("Wet Smoothness", Range(0, 1)) = 0.55
        _DrySmoothness ("Dry Smoothness Scale", Range(0, 1)) = 0.5
        _EdgeSharpness ("Edge Sharpness", Float) = 3
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Geometry-52" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _BumpScale;
                float _Tile;
                float _WetDarken;
                float _WetSmoothness;
                float _DrySmoothness;
                float _EdgeSharpness;
            CBUFFER_END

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
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv / max(_Tile, 0.01);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, input.uv).rgb;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);

                // The uv runs along world x and z, so the tangent frame is the world's, tilted onto the ground's normal.
                float3 n = normalize(input.normalWS);
                float3 t = normalize(float3(1, 0, 0) - n * n.x);
                float3 b = cross(n, t) * -1.0;
                float3 normalWS = normalize(t * normalTS.x + b * normalTS.y + n * normalTS.z);

                half wet = saturate(input.color.r);
                // Cover: the vertex value pushed through the pebbles' height, so the edge is a scatter of stones, not a fade.
                half cover = saturate((input.color.a * 2.0 - 1.0 + mask.b) * _EdgeSharpness - (_EdgeSharpness - 1.0) * 0.5);
                cover *= saturate(input.color.a * 8.0);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo.rgb * lerp(1.0, 1.0 - _WetDarken, wet);
                surface.metallic = 0.0;
                surface.specular = 0.0;
                surface.smoothness = lerp((1.0 - mask.g) * _DrySmoothness, max((1.0 - mask.g), _WetSmoothness), wet);
                surface.occlusion = mask.r;
                surface.normalTS = normalTS;
                surface.alpha = cover;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return half4(color.rgb, cover);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
