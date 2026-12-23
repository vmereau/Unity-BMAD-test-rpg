// The wolf den's earth, from the open air to the back of the chamber in one skin: daylight (sky light, tint and haze) fades with
// the depth, so the mouth has no edge between a lit wall and a dark one. Lamps and the player's torch light it as usual.
// Mesh contract: uv.x runs into the ground from the skin's outer edge, one unit = _Metres (build_wolf_meadow.py, skin()).
Shader "Game/DenEarth"
{
    Properties
    {
        _BaseMap ("Base Color", 2D) = "white" {}
        _MouthColor ("Tint In The Open", Color) = (0.62, 0.58, 0.52, 1)
        _BaseColor ("Tint Underground", Color) = (1, 0.93, 0.85, 1)
        [NoScaleOffset][Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1.2
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        _Metres ("Metres Per Uv Unit", Float) = 1.6
        _FadeStart ("Daylight Starts To Fade (m)", Float) = 0.4
        _FadeEnd ("No Daylight Left (m)", Float) = 3
        _Remains ("Sky Light Left Underground", Range(0, 1)) = 0.1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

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

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _MouthColor;
                half4 _BaseColor;
                float _BumpScale;
                float _Smoothness;
                float _Metres;
                float _FadeStart;
                float _FadeEnd;
                float _Remains;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float3 uvDepth : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                VertexNormalInputs frame = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.normalWS = frame.normalWS;
                output.tangentWS = float4(frame.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uvDepth = float3(TRANSFORM_TEX(input.uv, _BaseMap), input.uv.x * _Metres);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half dark = smoothstep(_FadeStart, _FadeEnd, input.uvDepth.z);
                half3 tint = lerp(_MouthColor.rgb, _BaseColor.rgb, dark);
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uvDepth.xy), _BumpScale);
                float3 bitangent = cross(input.normalWS, input.tangentWS.xyz) * input.tangentWS.w;
                float3 normalWS = normalize(TransformTangentToWorld(normalTS, half3x3(input.tangentWS.xyz, bitangent, input.normalWS)));

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uvDepth.xy).rgb * tint;
                surface.smoothness = _Smoothness;
                surface.occlusion = lerp(1.0, _Remains, dark);
                surface.normalTS = normalTS;
                surface.alpha = 1.0;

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
                // The air's haze stays outside: it would make the depths paler than the mouth.
                return half4(lerp(MixFog(color.rgb, input.fogFactor), color.rgb, dark), 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack Off
}
