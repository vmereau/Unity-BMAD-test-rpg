// The sky over Area 1's mountains: broken grey clouds drifting over a pale cold blue, bright round the sun, with faint shafts under them.
// The horizon takes the fog's colour, so mountains fade into it. _Exposure is driven by DayNightController (1.3 by day, 0.1 at night).
Shader "Game/NordicSky"
{
    Properties
    {
        _Exposure ("Exposure", Range(0, 8)) = 1.3
        _Zenith ("Sky Overhead", Color) = (0.20, 0.30, 0.43, 1)
        _Low ("Sky Over The Horizon", Color) = (0.50, 0.58, 0.66, 1)
        _CloudLight ("Cloud, Lit", Color) = (0.74, 0.76, 0.79, 1)
        _CloudDark ("Cloud, Underside", Color) = (0.27, 0.30, 0.35, 1)
        _Cover ("Cloud Cover", Range(0, 1)) = 0.62
        _CloudSize ("Cloud Size", Float) = 1.15
        _Drift ("Drift, Per Second", Vector) = (0.0035, 0.0012, 0, 0)
        _SunGlow ("Glow Round The Sun", Range(0, 3)) = 1
        _Shafts ("Light Shafts", Range(0, 2)) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Low, _CloudLight, _CloudDark;
                float4 _Drift;
                float _CloudSize;
                half _Exposure, _Cover, _SunGlow, _Shafts;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 view : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.view = positionOS.xyz;
                return output;
            }

            float Hash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }

            float Fbm(float2 p, int octaves)
            {
                float sum = 0.0, share = 0.5;
                for (int i = 0; i < octaves; i++)
                {
                    sum += share * Noise(p);
                    p = mul(float2x2(1.62, 1.18, -1.18, 1.62), p) + 17.3;
                    share *= 0.5;
                }
                return sum;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.view);
                half3 fog = unity_FogColor.rgb;
                float3 sun = _MainLightPosition.xyz;
                half3 sunColor = _MainLightColor.rgb;
                half toSun = saturate(dot(d, sun));
                half bright = _Exposure / 1.3h;

                half3 sky = lerp(_Low.rgb, _Zenith.rgb, saturate(1.0 - exp(-3.2 * max(d.y, 0.0))));
                float up = max(d.y, 0.0);
                float2 at = d.xz / (up + 0.16) * _CloudSize + _Time.y * _Drift.xy;
                float bend = Fbm(at * 0.55 + 4.0, 3);
                float body = Fbm(at + bend * 0.9, 5);
                half cover = smoothstep(1.0 - _Cover - 0.12, 1.0 - _Cover + 0.20, body);
                // Lit from the sun's side: thinner toward it reads brighter.
                float toward = Fbm(at + bend * 0.9 + normalize(sun.xz + 1e-3) * 0.16, 3);
                half lit = saturate(0.45 + (body - toward) * 2.6);
                half thick = smoothstep(0.42, 0.78, body);
                half3 cloud = lerp(_CloudLight.rgb, _CloudDark.rgb, saturate(thick * 0.95 - lit * 0.35 + 0.08));
                half silver = pow(toSun, 9.0) * (1.0 - thick * 0.85);
                half3 color = lerp(sky, cloud, cover * 0.96) * bright;
                half glow = pow(toSun, 5.0) * 0.16 + pow(toSun, 60.0) * 0.45 + silver * 0.55 * cover;
                color += sunColor * glow * _SunGlow * lerp(1.0, 0.45, cover * thick);
                color += sunColor * smoothstep(0.99955, 0.9998, dot(d, sun)) * 6.0 * (1.0 - cover);

                // Shafts fan out from the sun under the clouds.
                float3 side = normalize(cross(sun, float3(0.0, 1.0, 0.01))), over = cross(side, sun);
                float around = atan2(dot(d, side), dot(d, over));
                half ray = Noise(float2(around * 9.0, _Time.y * 0.02)) * 0.6 + Noise(float2(around * 23.0 + 5.0, _Time.y * 0.03)) * 0.4;
                color += sunColor * smoothstep(0.45, 0.8, ray) * pow(toSun, 3.0) * (1.0 - pow(toSun, 80.0)) * smoothstep(0.55, 0.05, d.y) * 0.10 * _Shafts;

                // Haze at the horizon and below it.
                half haze = saturate(exp(-9.0 * up)) * 0.92;
                half3 air = fog * (1.0 + 0.55 * pow(toSun, 6.0) * saturate(Luminance(sunColor)));
                return half4(lerp(color, air, d.y < 0.0 ? 1.0 : haze), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
