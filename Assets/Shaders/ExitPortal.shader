Shader "BatEcho/ExitPortal"
{
    Properties
    {
        _ColorCore ("Core Color", Color) = (0.35, 0.96, 1.0, 1.0)
        _ColorEdge ("Edge Color", Color) = (0.12, 0.78, 0.68, 1.0)
        _Intensity ("Intensity", Range(0, 2)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+2"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ExitPortalPass"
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
                half4 _ColorCore;
                half4 _ColorEdge;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Center UV around (0, 0), slightly stretched as a tall doorway oval
                float2 p = (input.uv - 0.5) * 2.0;
                float r = length(float2(p.x * 1.05, p.y * 0.98));

                // Soft elliptical mask so edges vanish cleanly into darkness
                float mask = smoothstep(1.0, 0.42, r);
                if (mask <= 0.001) return half4(0, 0, 0, 0);

                float t = _Time.y;
                float angle = atan2(p.y, p.x);

                // Layered swirling bands + gentle vertical rising curtain waves
                float swirl = sin(angle * 3.0 - r * 7.5 + t * 2.2) * 0.5 + 0.5;
                float curtain = sin(p.y * 9.0 - t * 3.1 + sin(p.x * 4.5 + t * 1.4) * 0.9) * 0.5 + 0.5;
                float rim = smoothstep(0.50, 0.82, r) * smoothstep(1.0, 0.78, r);
                float core = smoothstep(0.62, 0.0, r);

                float energy = mask * (0.20 + 0.24 * swirl + 0.18 * curtain) + rim * 0.65 + core * 0.28;
                float alpha = saturate(energy * _Intensity);

                half3 col = lerp(_ColorEdge.rgb, _ColorCore.rgb, saturate(core * 0.85 + rim * 0.55 + swirl * 0.25));
                return half4(col * (0.85 + 0.35 * rim + 0.25 * core), alpha * 0.72);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
