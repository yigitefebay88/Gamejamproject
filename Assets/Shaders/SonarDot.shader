Shader "BatEcho/SonarDot"
{
    Properties
    {
        _GlowSharpness ("Glow Sharpness", Range(1.0, 6.0)) = 2.6
        _CoreBoost ("Core Boost", Range(1.0, 4.0)) = 1.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "SonarDots"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _GlowSharpness;
                half _CoreBoost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 centered = input.uv * 2.0 - 1.0;
                float distSq = dot(centered, centered);
                if (distSq > 1.0)
                    discard;

                float dist = sqrt(distSq);
                // Crisp bright center + soft luminous blue halo
                float halo = pow(saturate(1.0 - dist), _GlowSharpness);
                float core = smoothstep(0.45, 0.0, dist) * _CoreBoost;
                float shape = saturate(halo + core * 0.65);

                float alpha = shape * input.color.a;
                float3 rgb = input.color.rgb * (0.55 + core * 0.35);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
