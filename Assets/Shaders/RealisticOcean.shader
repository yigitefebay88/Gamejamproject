Shader "Yanki/RealisticOcean"
{
    Properties
    {
        _DeepColor ("Deep Water Color", Color) = (0.015, 0.065, 0.135, 1)
        _ShallowColor ("Crest / Subsurface Color", Color) = (0.055, 0.255, 0.340, 1)
        _FoamColor ("Sea Foam Color", Color) = (0.76, 0.88, 0.96, 1)
        _SunDir ("Moon Light Direction", Vector) = (0.42, 0.62, 0.66, 0)
        _WaveScale ("Wave Height Scale", Float) = 0.52
        _WaveSpeed ("Wave Speed", Float) = 1.15
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos   : TEXCOORD0;
                float3 worldNorm  : TEXCOORD1;
                float  waveCrest  : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor;
                float4 _ShallowColor;
                float4 _FoamColor;
                float4 _SunDir;
                float _WaveScale;
                float _WaveSpeed;
            CBUFFER_END

            // Sum of 4 directional Gerstner-style rolling waves
            float EvaluateWaveHeight(float2 xz, float t, out float2 grad)
            {
                grad = float2(0, 0);
                float h = 0;

                // Wave 1: Primary ocean swell
                float2 d1 = normalize(float2(0.82, 0.57));
                float p1 = dot(xz, d1) * 0.22 + t * 1.15;
                h += sin(p1) * 0.48;
                grad += d1 * (cos(p1) * 0.22 * 0.48);

                // Wave 2: Cross swell
                float2 d2 = normalize(float2(-0.48, 0.88));
                float p2 = dot(xz, d2) * 0.34 + t * 1.48;
                h += sin(p2) * 0.28;
                grad += d2 * (cos(p2) * 0.34 * 0.28);

                // Wave 3: Mid chop
                float2 d3 = normalize(float2(0.35, -0.94));
                float p3 = dot(xz, d3) * 0.68 + t * 2.05;
                h += sin(p3) * 0.14;
                grad += d3 * (cos(p3) * 0.68 * 0.14);

                // Wave 4: Fine wind ripple
                float2 d4 = normalize(float2(-0.91, -0.41));
                float p4 = dot(xz, d4) * 1.25 + t * 2.85;
                h += sin(p4) * 0.06;
                grad += d4 * (cos(p4) * 1.25 * 0.06);

                grad *= _WaveScale;
                return h * _WaveScale;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 wp = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;

                float2 grad;
                float h = EvaluateWaveHeight(wp.xz, t, grad);
                wp.y += h;

                OUT.worldPos = wp;
                OUT.worldNorm = normalize(float3(-grad.x, 1.0, -grad.y));
                OUT.waveCrest = saturate((h / max(0.01, _WaveScale)) * 0.65 + 0.42);
                OUT.positionCS = TransformWorldToHClip(wp);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;

                // Fine high-frequency normal perturbation for realistic water shimmer
                float2 uv1 = IN.worldPos.xz * 0.45 + float2(t * 0.35, t * 0.21);
                float2 uv2 = IN.worldPos.xz * 0.92 - float2(t * 0.28, -t * 0.39);
                float r1 = sin(uv1.x * 3.1 + cos(uv1.y * 2.7)) * 0.08;
                float r2 = cos(uv2.y * 4.3 + sin(uv2.x * 3.7)) * 0.06;

                float3 N = normalize(IN.worldNorm + float3(r1, 0.0, r2));
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                float3 L = normalize(_SunDir.xyz);

                // Fresnel sky/moon reflection
                float fresnel = pow(1.0 - saturate(dot(N, V)), 4.2);

                // Base deep-to-crest subsurface scattering
                float3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, IN.waveCrest * 0.85);

                // Cool moonlight diffuse & horizon reflection
                float ndotl = saturate(dot(N, L)) * 0.55 + 0.45;
                float3 skyReflect = float3(0.14, 0.24, 0.38);
                waterCol = lerp(waterCol * ndotl, skyReflect, fresnel * 0.72);

                // Crisp moonlight specular highlights on rolling ripples
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), 140.0) * 1.45;
                float broadSpec = pow(saturate(dot(N, H)), 22.0) * 0.14;
                waterCol += float3(0.75, 0.88, 1.0) * (spec + broadSpec);

                // Procedural sea foam on highest wave crests
                float foamNoise = sin(IN.worldPos.x * 1.7 + t) * cos(IN.worldPos.z * 1.9 - t * 0.8) * 0.5 + 0.5;
                float foamMask = smoothstep(0.68, 0.95, IN.waveCrest + foamNoise * 0.18);
                waterCol = lerp(waterCol, _FoamColor.rgb, foamMask * 0.42);

                waterCol = MixFog(waterCol, IN.fogFactor);
                return half4(waterCol, 1.0);
            }
            ENDHLSL
        }
    }
}
