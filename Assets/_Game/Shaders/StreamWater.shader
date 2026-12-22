// Running water of a stream ribbon (StreamWaterMesh). A variant of Game/Water: same depth tint, contact foam, refraction
// and reflection, but the ripples live in the ribbon's own space, so they run downstream round every bend.
// Mesh contract: uv.x = metres across the stream, uv.y = metres along the flow (growing downstream), tangent = the flow's
// direction, vertex colour r = white water (0 calm .. 1 cascade), g = froth (foam a cascade sends down the water below
// it, 1 at its foot .. 0), b = room for the ledges to lift the surface (0 at the ribbon's edges), a = opacity (the ribbon's faded ends).
// The cascade is an even ramp in the mesh; its ledges, curtains and dark gaps are made here (LedgeAt, Cascade). All foam takes
// the scene's light and shadow: nothing in the stream shines by itself.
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
        _FoamColor ("Foam Color (thick)", Color) = (0.70, 0.73, 0.71, 1)
        _FoamThinColor ("Foam Color (thin)", Color) = (0.36, 0.42, 0.41, 1)
        _FoamWidth ("Contact Foam Width (m)", Float) = 0.035
        _RippleScale ("Ripple Scale", Float) = 2.2
        _RippleStretch ("Ripple Stretch Along Flow", Float) = 2.5
        _RippleStrength ("Ripple Strength", Range(0, 1)) = 0.09
        _FlowSpeed ("Flow Speed (m/s)", Float) = 0.9
        _WhiteSpeed ("White Water Speed (m/s)", Float) = 2.6
        _WhiteStrength ("White Water Strength", Range(0, 1)) = 0.85
        _WhiteCover ("White Water Cover", Range(0, 1)) = 0.5
        _LedgeLength ("Cascade Ledge Length (m)", Float) = 2.6
        _LedgeRelief ("Cascade Ledge Relief", Range(0, 1)) = 0.45
        _LedgeLift ("Cascade Ledge Lift (m)", Range(0, 0.4)) = 0.3
        _FrothStrength ("Froth Below The Cascade", Range(0, 1)) = 0.7
        _Refraction ("Refraction", Range(0, 0.1)) = 0.015
        _SpecularPower ("Specular Power", Float) = 140
        _GlintStrength ("Sun Glint Strength", Range(0, 1)) = 0.15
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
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
                half4 _FoamThinColor;
                float _FoamWidth;
                float _RippleScale;
                float _RippleStretch;
                float _RippleStrength;
                float _FlowSpeed;
                float _WhiteSpeed;
                float _WhiteStrength;
                float _WhiteCover;
                float _LedgeLength;
                float _LedgeRelief;
                float _LedgeLift;
                float _FrothStrength;
                float _Refraction;
                float _SpecularPower;
                float _GlintStrength;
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

            // p: a whole cell. The pattern repeats every 256 cells, so the numbers stay small however long the game has run
            // (the flow's offsets grow with time, and a hash of a large number loses its digits).
            float Hash(float2 p)
            {
                p -= floor(p / 256.0) * 256.0;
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

            // Which ledge of a cascade a point is on (whole part, growing downstream) and where on it (fraction: 0 the lip,
            // then the fall, its foot, and the slower water up to the next lip). Each lip wanders up and down the slope,
            // so none is a straight line from bank to bank. Shared by the vertex lift and the foam: they must agree.
            float LedgeAt(float2 p)
            {
                float wander = (ValueNoise(float2(p.x * 0.55, p.y * 0.22)) - 0.5) * 2.4;
                return (p.y + wander) / max(_LedgeLength, 0.1);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                // The water stands up toward each lip and drops over it: only ever up, never into the bed.
                float onLedge = frac(LedgeAt(input.uv));
                float lift = onLedge < 0.5 ? 1.0 - smoothstep(0.0, 0.5, onLedge) : smoothstep(0.5, 1.0, onLedge);
                output.positionWS.y += lift * _LedgeLift * input.color.b;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.uv = input.uv;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.flowWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.color = input.color;
                return output;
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

            // Noise whose cells are smaller than a pixel turns to its mean, or the far cascade would flicker.
            // size: metres of water one pixel covers, across and along the flow.
            float SoftNoise(float2 p, float2 frequency, float2 offset, float2 size)
            {
                offset = frac(offset / 256.0) * 256.0;   // the noise repeats every 256 cells: see Hash
                float2 cells = size * frequency;
                return lerp(ValueNoise(p * frequency - offset), 0.5, smoothstep(0.5, 1.2, max(cells.x, cells.y)));
            }

            // White water on a slope, as ledges the water drops over: x = foam (0 dark wet gap .. 1 thick),
            // y = the ledge's face (1 where the water falls, 0 on the slower water above the next lip).
            float2 Cascade(float2 p, float2 size)
            {
                float rush = _Time.y * _WhiteSpeed;
                // The lip's small teeth are too fine for the mesh: they move the foam only.
                float ledge = LedgeAt(p) + (ValueNoise(float2(p.x * 1.9 + 31.0, p.y * 0.5)) - 0.5) * 0.25;
                float step01 = frac(ledge);
                float id = floor(ledge);

                // Where the fall ends differs from thread to thread, and moves: a foot of broken water, not a hem.
                float foot = (ValueNoise(float2(p.x * 3.1 + id * 9.7, p.y * 0.8 - rush * 0.9)) - 0.5) * 0.30;
                float face = smoothstep(0.0, 0.12, step01) * (1.0 - smoothstep(0.40 + foot, 0.64 + foot, step01));
                float boil = smoothstep(0.36, 0.56, step01) * (1.0 - smoothstep(0.62 + foot, 0.92 + foot * 0.25, step01));

                // Curtains: a lip pours in some places and leaves wet rock bare in others, differently on every ledge.
                float curtain = ValueNoise(float2(p.x * 0.95 + id * 17.3, id * 5.1));
                curtain = smoothstep(0.15, 0.55, curtain);

                // Falling water: long threads, bent a little sideways.
                float bend = (ValueNoise(float2(p.x * 1.3, (p.y - rush * 0.5) * 0.8)) - 0.5) * 0.35;
                float2 q = float2(p.x + bend, p.y);
                size.x *= 1.5;   // the bend squeezes the pattern: fade it a little earlier
                float threads = SoftNoise(q, float2(5.0, 0.8), float2(0.0, rush * 0.8), size) * 0.38
                              + SoftNoise(q, float2(12.0, 1.7), float2(0.0, rush * 1.3 * 1.7), size) * 0.34
                              + SoftNoise(q, float2(27.0, 3.6), float2(0.0, rush * 1.5 * 3.6), size) * 0.28;
                // Broken water at a ledge's foot: round clumps, slower than the fall.
                float clumps = SoftNoise(q, float2(3.4, 2.6), float2(0.0, rush * 0.45 * 2.6), size) * 0.5
                             + SoftNoise(q, float2(8.5, 6.5), float2(0.0, rush * 0.55 * 6.5), size) * 0.3
                             + SoftNoise(q, float2(21.0, 17.0), float2(0.0, rush * 0.6 * 17.0), size) * 0.2;

                float amount = saturate(0.24 + face * lerp(0.22, 0.76, curtain) + boil * lerp(0.40, 0.76, curtain));
                float grain = lerp(threads, clumps, saturate(boil * 1.2 - face * 0.5));
                float edge = lerp(0.80, 0.34, amount) - (_WhiteCover - 0.5) * 0.4;
                return float2(smoothstep(edge - 0.16, edge + 0.24, grain), face);
            }

            // Foam a cascade leaves on the water below it: clumps that thin out into a loose web as the froth fades.
            float Froth(float2 p, float froth, float2 size)
            {
                float drift = _Time.y * _FlowSpeed;
                float2 q = p + float2(ValueNoise(float2(p.x * 1.1, (p.y - drift) * 0.9)),
                                      ValueNoise(float2(p.x * 0.9 + 7.0, (p.y - drift) * 1.1))) * 0.9;
                size *= 2.0;   // the warp squeezes the pattern: fade it earlier
                float web = 1.0 - abs(SoftNoise(q, float2(2.1, 1.5), float2(0.0, drift * 1.5), size) * 2.0 - 1.0);
                float fine = SoftNoise(q, float2(9.0, 7.0), float2(0.0, drift * 7.0), size);
                float edge = 1.05 - froth * 0.55;
                float bubbles = SoftNoise(q, float2(24.0, 19.0), float2(0.0, drift * 19.0), size);
                return smoothstep(edge - 0.08, edge + 0.20, web * 0.60 + fine * 0.26 + bubbles * 0.14) * saturate(froth * 3.0);
            }

            float DepthBehind(float2 uv, float surfaceEyeDepth)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - surfaceEyeDepth;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float white = saturate(input.color.r);
                float froth = saturate(input.color.g);
                float2 size = max(fwidth(input.uv), 1e-4);

                // Under this much white a run only glints on its steps; over it the water breaks up into ledges.
                float cascade = smoothstep(0.25, 0.7, white);
                // (Branches, not ?: which runs both sides: calm water must not pay for the foam.)
                float2 fall = 0.0;
                UNITY_BRANCH if (cascade > 0.0) fall = Cascade(input.uv, size);

                // Ripple normal in the ribbon's frame (across, up, along), then into the world.
                const float eps = 0.05;
                float h = RippleHeight(input.uv);
                float dAcross = (RippleHeight(input.uv + float2(eps, 0)) - h) / eps;
                float dAlong = (RippleHeight(input.uv + float2(0, eps)) - h) / eps;
                float3 up = normalize(input.normalWS);
                float3 flow = normalize(input.flowWS - up * dot(input.flowWS, up));
                float3 across = cross(up, flow);
                float strength = _RippleStrength * (1.0 + white * 0.5);
                // A ledge's face leans down the flow and the water above the next lip lies flatter, over the mesh's even slope.
                float lean = (fall.y - 0.45) * _LedgeRelief * cascade;
                float3 body = normalize(up + flow * lean);
                float3 normalWS = normalize(body - (across * dAcross + flow * dAlong) * strength);

                float3 viewDirWS = normalize(GetCameraPositionWS() - input.positionWS);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float surfaceEyeDepth = LinearEyeDepth(input.positionWS, GetWorldToViewMatrix());

                // Refracted lookup. An object in front of the water must not bleed in: fall back to the straight UV.
                // (Only the ripples bend it: the slope's own tilt would shift the whole bed sideways.)
                float2 sceneUV = screenUV + (normalWS.xz - body.xz) * _Refraction * (1.0 - cascade * 0.75);
                float depth = DepthBehind(sceneUV, surfaceEyeDepth);
                if (depth < 0.0)
                {
                    sceneUV = screenUV;
                    depth = DepthBehind(screenUV, surfaceEyeDepth);
                }
                depth = max(depth, 0.0);

                half3 scene = SampleSceneColor(sceneUV);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1, 1, 1, 1));   // fades out at the shadow distance
                half3 sun = mainLight.color * mainLight.shadowAttenuation;
                half3 ambient = SampleSH(normalWS);
                half3 lighting = sun * saturate(dot(normalWS, mainLight.direction)) * 0.6 + ambient;

                half3 waterColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(depth / max(_DepthRange, 0.001))) * lighting;
                // Even a film of water takes a little of the water's colour, or the shallows read as wet ground.
                // ... and a pool seen at a low angle never closes over its bed: the stones still show through.
                half3 color = lerp(scene, waterColor, min(_MaxTint, saturate(max(_MinTint, depth / max(_Clarity, 0.001)))));

                // The rock between the threads is wet: darker than the bed in calm water.
                color *= lerp(1.0, 0.62, cascade);

                float3 fresnelNormal = normalize(lerp(up, normalWS, 0.3));
                float fresnel = pow(1.0 - saturate(dot(fresnelNormal, viewDirWS)), 5.0);
                half3 reflection = GlossyEnvironmentReflection(reflect(-viewDirWS, normalWS), input.positionWS, 0.05, 1.0, screenUV);
                color = lerp(color, reflection, saturate(fresnel * _ReflectionStrength + 0.02));

                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                color += sun * pow(saturate(dot(normalWS, halfDir)), _SpecularPower) * _GlintStrength * (1.0 - cascade * 0.85);   // broken water has no broad shine

                // Contact foam: a thin broken line where the water meets a stone or the bank, drifting downstream.
                float drift = _Time.y * _FlowSpeed;
                float contactBreak = ValueNoise(float2(input.uv.x * 5.0, (input.uv.y - drift * 0.5) * 3.0));
                // Only a narrow band of depth counts (a film of water over a gravel bar is not foam), and never at full white.
                float contact = saturate(1.0 - depth / max(_FoamWidth, 0.001)) * saturate(depth / 0.012);
                float foam = contact * smoothstep(0.5, 0.7, contactBreak) * 0.55;

                // A run's glints: short streaks on the steps of a slope too gentle to break up.
                float rush = _Time.y * _WhiteSpeed;
                float streaks = SoftNoise(input.uv, float2(6.0, 1.1), float2(0.0, rush * 1.1), size) * 0.65
                              + SoftNoise(input.uv, float2(14.0, 2.4), float2(0.0, rush * 1.4 * 2.4), size) * 0.35;
                float glint = smoothstep(1.0 - white * 0.9, 1.05 - white * 0.45, streaks) * step(0.001, white) * (1.0 - cascade);

                // White water thins out over the last centimetres of depth, so a bank's edge is broken water, not a cut line.
                float shore = smoothstep(0.02, 0.16, depth + (streaks - 0.5) * 0.10);
                float broken = max(glint, fall.x * cascade * shore) * _WhiteStrength;
                float below = 0.0;
                UNITY_BRANCH if (froth > 0.0) below = Froth(input.uv, froth, size) * _FrothStrength * (1.0 - cascade) * shore;
                foam = saturate(max(foam, max(broken, below)));

                UNITY_BRANCH if (foam > 0.0)
                {
                    // Foam is lit by the scene like any matt surface, wrapped a little because light scatters inside it.
                    half3 foamLight = sun * saturate(dot(normalWS, mainLight.direction) * 0.7 + 0.3) * 0.6 + ambient;
                    // Its thickness varies thread by thread even where it covers all, so no patch is one flat tone.
                    // (The two patterns are blended, never their frequencies: a frequency that varies across the surface aliases.)
                    float falling = SoftNoise(input.uv, float2(19.0, 2.2), float2(0.0, rush * 1.2 * 2.2), size) * 0.6
                                  + SoftNoise(input.uv, float2(43.0, 5.1), float2(0.0, rush * 1.35 * 5.1), size) * 0.4;
                    float churned = SoftNoise(input.uv, float2(11.0, 9.0), float2(0.0, rush * 0.55 * 9.0), size) * 0.6
                                  + SoftNoise(input.uv, float2(25.0, 21.0), float2(0.0, rush * 0.6 * 21.0), size) * 0.4;
                    float thick = lerp(churned, falling, fall.y);
                    half3 foamColor = lerp(_FoamThinColor.rgb, _FoamColor.rgb, saturate(smoothstep(0.2, 1.0, foam) * smoothstep(0.12, 0.68, thick)));
                    color = lerp(color, foamColor * foamLight, foam);
                }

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
