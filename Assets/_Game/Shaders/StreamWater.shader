// Running water of a stream ribbon (StreamWaterMesh). A variant of Game/Water: same depth tint, contact foam, refraction
// and reflection, but the ripples live in the ribbon's own space, so they run downstream round every bend.
// Mesh contract: uv.x = metres across the stream, uv.y = metres along the flow (growing downstream), tangent = the flow's
// direction, vertex colour r = white water (0 calm .. 1 cascade), a = opacity (the ribbon's faded ends).
// Needs the URP depth and opaque textures (both enabled on PC_RPAsset). Only the top face is drawn.
Shader "Game/StreamWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.24, 0.30, 0.26, 1)
        _DeepColor ("Deep Color", Color) = (0.06, 0.11, 0.10, 1)
        _DepthRange ("Depth Range (m)", Float) = 0.9
        _Clarity ("Clarity (m)", Float) = 1.5
        _MinTint ("Tint Of The Thinnest Water", Range(0, 1)) = 0.2
        _MaxTint ("Tint Of The Deepest Water", Range(0, 1)) = 1
        _FoamColor ("Foam Color", Color) = (0.78, 0.78, 0.72, 1)
        _FoamWidth ("Contact Foam Width (m)", Float) = 0.035
        _RippleScale ("Ripple Scale", Float) = 2.2
        _RippleStretch ("Ripple Stretch Along Flow", Float) = 2.5
        _RippleStrength ("Ripple Strength", Range(0, 1)) = 0.09
        _FlowSpeed ("Flow Speed (m/s)", Float) = 0.9
        _WhiteSpeed ("White Water Speed (m/s)", Float) = 2.6
        _WhiteStrength ("White Water Strength", Range(0, 1)) = 0.85
        _Refraction ("Refraction", Range(0, 0.1)) = 0.015
        _SpecularPower ("Specular Power", Float) = 140
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "StreamSurface"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthRange;
                float _Clarity;
                float _MinTint;
                float _MaxTint;
                half4 _FoamColor;
                float _FoamWidth;
                float _RippleScale;
                float _RippleStretch;
                float _RippleStrength;
                float _FlowSpeed;
                float _WhiteSpeed;
                float _WhiteStrength;
                float _Refraction;
                float _SpecularPower;
                float _ReflectionStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float3 flowWS : TEXCOORD4;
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
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.uv = input.uv;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.flowWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.color = input.color;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), u.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), u.x), u.y);
            }

            // p: metres across and along the flow. Two layers, both carried downstream, the fine one faster and a little
            // sideways, so the surface never reads as one sliding sheet.
            float RippleHeight(float2 p)
            {
                float t = _Time.y * _FlowSpeed;
                float2 q = float2(p.x, p.y / max(_RippleStretch, 0.01)) * _RippleScale;
                float along = t * _RippleScale / max(_RippleStretch, 0.01);
                return ValueNoise(q - float2(0.0, along)) * 0.6
                     + ValueNoise(q * 2.7 - float2(along * 0.4, along * 1.7)) * 0.4;
            }

            float DepthBehind(float2 uv, float surfaceEyeDepth)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - surfaceEyeDepth;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float white = saturate(input.color.r);

                // Ripple normal in the ribbon's frame (across, up, along), then into the world.
                const float eps = 0.05;
                float h = RippleHeight(input.uv);
                float dAcross = (RippleHeight(input.uv + float2(eps, 0)) - h) / eps;
                float dAlong = (RippleHeight(input.uv + float2(0, eps)) - h) / eps;
                float3 up = normalize(input.normalWS);
                float3 flow = normalize(input.flowWS - up * dot(input.flowWS, up));
                float3 across = cross(up, flow);
                float strength = _RippleStrength * (1.0 + white * 2.0);
                float3 normalWS = normalize(up - (across * dAcross + flow * dAlong) * strength);

                float3 viewDirWS = normalize(GetCameraPositionWS() - input.positionWS);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float surfaceEyeDepth = LinearEyeDepth(input.positionWS, GetWorldToViewMatrix());

                // Refracted lookup. An object in front of the water must not bleed in: fall back to the straight UV.
                float2 sceneUV = screenUV + normalWS.xz * _Refraction;
                float depth = DepthBehind(sceneUV, surfaceEyeDepth);
                if (depth < 0.0)
                {
                    sceneUV = screenUV;
                    depth = DepthBehind(screenUV, surfaceEyeDepth);
                }
                depth = max(depth, 0.0);

                half3 scene = SampleSceneColor(sceneUV);
                Light mainLight = GetMainLight();
                half3 lighting = mainLight.color * saturate(dot(normalWS, mainLight.direction)) * 0.6 + SampleSH(normalWS);

                half3 waterColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(depth / max(_DepthRange, 0.001))) * lighting;
                // Even a film of water takes a little of the water's colour, or the shallows read as wet ground.
                // ... and a pool seen at a low angle never closes over its bed: the stones still show through.
                half3 color = lerp(scene, waterColor, min(_MaxTint, saturate(max(_MinTint, depth / max(_Clarity, 0.001)))));

                float3 fresnelNormal = normalize(lerp(up, normalWS, 0.3));
                float fresnel = pow(1.0 - saturate(dot(fresnelNormal, viewDirWS)), 5.0);
                half3 reflection = GlossyEnvironmentReflection(reflect(-viewDirWS, normalWS), input.positionWS, 0.05, 1.0, screenUV);
                color = lerp(color, reflection, saturate(fresnel * _ReflectionStrength + 0.02));

                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                color += mainLight.color * pow(saturate(dot(normalWS, halfDir)), _SpecularPower) * 0.5;

                // Contact foam: a thin broken line where the water meets a stone or the bank, drifting downstream.
                float drift = _Time.y * _FlowSpeed;
                float contactBreak = ValueNoise(float2(input.uv.x * 5.0, (input.uv.y - drift * 0.5) * 3.0));
                // Only a narrow band of depth counts (a film of water over a gravel bar is not foam), and never at full white.
                float contact = saturate(1.0 - depth / max(_FoamWidth, 0.001)) * saturate(depth / 0.012);
                float foam = contact * smoothstep(0.5, 0.7, contactBreak) * 0.55;

                // White water: streaks stretched along the flow and carried fast, where the mesh says the bed is steep.
                float rush = _Time.y * _WhiteSpeed;
                float streaks = ValueNoise(float2(input.uv.x * 6.0, (input.uv.y - rush) * 1.1)) * 0.65
                              + ValueNoise(float2(input.uv.x * 14.0, (input.uv.y - rush * 1.4) * 2.4)) * 0.35;
                float whiteFoam = smoothstep(1.0 - white * 0.9, 1.05 - white * 0.45, streaks) * _WhiteStrength * step(0.001, white);
                foam = saturate(max(foam, whiteFoam));
                // White water stays white under an overcast sky: its light never falls under a floor.
                color = lerp(color, _FoamColor.rgb * max(lighting, lerp(0.0, 0.85, white)), foam);

                color = MixFog(color, input.fogFactor);

                // Fade out on contact so the mesh edge never shows a hard line against the bank, and at the ribbon's ends.
                float alpha = saturate(depth / 0.04) * saturate(input.color.a);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
