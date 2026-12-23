// Straw grass, leaf litter, moss and ferns of the designed forest (spec-area-1-wolf-meadow): alpha-cut, two-sided,
// drawn as terrain details (GPU instanced) or as plain meshes.
// Terrain details turn at random round the vertical, so a wind that lays every clump the same way has to be applied in
// world space: _Bend metres along _Wind at the top of a clump one metre high, growing with the square of the height.
// _VERTEX_LIGHT (straw, ferns): sun, its shadow and the ambient are worked out per vertex. Blades overlap many times over, and
// full lighting on each layer cost several milliseconds a frame. Flat patches keep pixel lighting, to match the ground round them.
// Mesh contract: uv = the atlas, y = 0 at the clump's foot (_Height: where its top is). No vertex colours are read.
Shader "Game/Undergrowth"
{
    Properties
    {
        _BaseMap ("Base Color (A cut-out)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha Cut", Range(0, 1)) = 0.4
        _Height ("Mesh Height (m)", Float) = 1
        _FootDarken ("Foot Darkening", Range(0, 1)) = 0.35
        _Vary ("Tint Variation", Range(0, 1)) = 0.2
        _UpNormal ("Lit From Above", Range(0, 1)) = 0.8
        _Translucency ("Light Through", Range(0, 1)) = 0.25
        _Smoothness ("Smoothness", Range(0, 1)) = 0.1
        _Wind ("Wind (x, z direction)", Vector) = (0.8, 0, 0.6, 0)
        _Bend ("Bend (m at 1 m)", Float) = 0
        _Sway ("Sway (m at 1 m)", Float) = 0
        _SwaySpeed ("Sway Speed", Float) = 1.2
        [Toggle(_VERTEX_LIGHT)] _VertexLight ("Light Per Vertex", Float) = 0
        _DepthBias ("Depth Bias (flat patches)", Float) = 0
        _FarShade ("Shade Past The Shadow Distance (tree crowns)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "IgnoreProjector" = "True" }
        Cull Off
        Offset [_DepthBias], [_DepthBias]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float4 _Wind;
            float _Cutoff;
            float _FootDarken;
            float _Height;
            float _Vary;
            float _UpNormal;
            float _Translucency;
            float _Smoothness;
            float _Bend;
            float _Sway;
            float _SwaySpeed;
            float _DepthBias;
            float _VertexLight;
            float _FarShade;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            float3 data : TEXCOORD3;   // x height 0..1, y variation 0..1, z fog
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

        Varyings Shape(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 foot = TransformObjectToWorld(float3(0, 0, 0));
            float3 p = TransformObjectToWorld(input.positionOS.xyz);
            float up = max(p.y - foot.y, 0.0);
            float vary = Hash(floor(foot.xz * 7.0));
            float2 wind = normalize(_Wind.xz + 1e-4);
            // Neighbours lie a little differently, in waves a few metres long, so the grass reads as combed, not cut.
            float wave = sin(dot(foot.xz, float2(0.61, 0.37))) * 0.5 + sin(dot(foot.xz, float2(-0.23, 0.71)) + 1.7) * 0.5;
            float lay = _Bend * (0.8 + 0.35 * wave + 0.35 * (vary - 0.5));
            lay += _Sway * sin(_Time.y * _SwaySpeed + dot(foot.xz, wind) * 0.9 + vary * 2.0);
            float push = min(up * up * lay, up * 0.9);
            p.xz += wind * push;
            p.y -= up - sqrt(max(up * up - push * push, 0.0));   // keep the blade's length
            output.positionWS = p;
            output.positionCS = TransformWorldToHClip(p);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.data = float3(saturate(input.positionOS.y / max(_Height, 0.01)), vary, ComputeFogFactor(output.positionCS.z));
            return output;
        }

        half4 Cut(Varyings input)
        {
            half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
            clip(albedo.a - _Cutoff);
            return albedo;
        }

        float3 LitNormal(Varyings input, bool front)
        {
            float3 n = normalize(input.normalWS) * (front ? 1.0 : -1.0);
            return normalize(lerp(n, float3(0, 1, 0), _UpNormal));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _VERTEX_LIGHT
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

        #if defined(_VERTEX_LIGHT)
            struct LitVaryings { Varyings v; half3 light : TEXCOORD4; };

            LitVaryings Vert(Attributes input)
            {
                LitVaryings output = (LitVaryings)0;
                output.v = Shape(input);
                float3 normalWS = output.v.normalWS;
                Light sun = GetMainLight(TransformWorldToShadowCoord(output.v.positionWS));
                // Both sides of a blade are the same vertex: the side turned to the sun is taken, softened toward the sky.
                float facing = saturate(lerp(abs(dot(normalWS, sun.direction)), sun.direction.y, _UpNormal));
                float through = _Translucency * saturate(0.5 - sun.direction.y * _UpNormal) * output.v.data.x;
                output.light = SampleSH(float3(0, 1, 0)) + sun.color * (sun.shadowAttenuation * sun.distanceAttenuation * (facing + through));
                return output;
            }

            half4 Frag(LitVaryings lit) : SV_Target
            {
                Varyings input = lit.v;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 albedo = Cut(input).rgb * lerp(1.0 - _FootDarken, 1.0, saturate(input.data.x * 1.6)) * (1.0 + _Vary * (input.data.y - 0.5) * 2.0);
                half3 light = lit.light;
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;   // the light loop reads it by name
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    light += lamp.color * (lamp.distanceAttenuation * lerp(0.6, saturate(lamp.direction.y), _UpNormal * 0.5));
                LIGHT_LOOP_END
            #endif
                return half4(MixFog(albedo * light, input.data.z), 1.0);
            }
        #else
            Varyings Vert(Attributes input) { return Shape(input); }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 albedo = Cut(input);
                float3 normalWS = LitNormal(input, front);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo.rgb * lerp(1.0 - _FootDarken, 1.0, saturate(input.data.x * 1.6)) * (1.0 + _Vary * (input.data.y - 0.5) * 2.0);
                surface.smoothness = _Smoothness;
                surface.occlusion = 1.0;
                surface.normalTS = half3(0, 0, 1);
                surface.alpha = 1.0;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.data.z;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                Light sun = GetMainLight(inputData.shadowCoord);
                color.rgb += surface.albedo * sun.color * sun.shadowAttenuation * sun.distanceAttenuation * _Translucency * saturate(dot(-normalWS, sun.direction) + 0.5) * input.data.x;
                // A crown is dark because it shades itself. Past the shadow distance nothing does, and a wood of firs turned pale.
                color.rgb *= 1.0 - _FarShade * GetMainLightShadowFade(input.positionWS);
                color.rgb = MixFog(color.rgb, input.data.z);
                return half4(color.rgb, 1.0);
            }
        #endif
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertShadow
            #pragma fragment FragDepth
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            Varyings VertShadow(Attributes input)
            {
                Varyings output = Shape(input);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 toLight = normalize(_LightPosition - output.positionWS);
            #else
                float3 toLight = _LightDirection;
            #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, float3(0, 1, 0), toLight)));
                return output;
            }

            half4 FragDepth(Varyings input) : SV_Target { Cut(input); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Shape
            #pragma fragment FragDepth
            #pragma multi_compile_instancing
            half FragDepth(Varyings input) : SV_Target { Cut(input); return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Shape
            #pragma fragment FragNormals
            #pragma multi_compile_instancing
            half4 FragNormals(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                Cut(input);
                return half4(NormalizeNormalPerPixel(LitNormal(input, front)), 0.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
