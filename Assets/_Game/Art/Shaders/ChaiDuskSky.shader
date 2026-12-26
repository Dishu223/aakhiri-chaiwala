Shader "ChaiDusk/SkyGradient"
{
    Properties
    {
        _TopColor ("Top Sky Color", Color) = (0.20, 0.36, 0.62, 1)
        _HorizonColor ("Horizon Color", Color) = (0.94, 0.68, 0.42, 1)
        _BottomColor ("Ground Bounce", Color) = (0.20, 0.19, 0.28, 1)
        _SunColor ("Sun Color", Color) = (0.98, 0.84, 0.56, 1)
        _MoonColor ("Moon Color", Color) = (0.86, 0.90, 0.98, 1)
        _SunDir ("Sun Direction", Vector) = (0.4, 0.35, 0.85, 0)
        _MoonDir ("Moon Direction", Vector) = (-0.4, -0.35, -0.85, 0)
        _SunSize ("Sun Size", Range(0.01, 0.2)) = 0.048
        _Exponent ("Horizon Exponent", Range(0.2, 4.0)) = 0.95
        _NightFactor ("Night Factor", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _HorizonColor;
                float4 _BottomColor;
                float4 _SunColor;
                float4 _MoonColor;
                float4 _SunDir;
                float4 _MoonDir;
                float _SunSize;
                float _Exponent;
                float _NightFactor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float len = max(length(i.dir), 0.0001);
                float3 d = i.dir / len;
                float h = clamp(d.y, -1.0, 1.0);

                half3 sky;
                if (h >= 0.0)
                    sky = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(max(h, 0.0001), max(_Exponent, 0.2)));
                else
                    sky = lerp(_HorizonColor.rgb, _BottomColor.rgb, pow(max(-h, 0.0001), 0.7));

                // Sun rises East (+X), arcs UP overhead (+Y), sets West (-X)
                float3 sunDir = _SunDir.xyz / max(length(_SunDir.xyz), 0.0001);
                if (sunDir.y > -0.12)
                {
                    float sunDot = clamp(dot(d, sunDir), 0.0, 1.0);
                    float sunFade = smoothstep(-0.12, 0.08, sunDir.y);
                    float sunHalo = pow(max(sunDot, 0.0001), 22.0) * 0.24 * sunFade;
                    float sunDisc = smoothstep(1.0 - _SunSize * 0.032, 1.0 - _SunSize * 0.008, sunDot) * 0.72 * sunFade;
                    sky += _SunColor.rgb * (sunHalo + sunDisc);
                }

                // Moon rises from OPPOSITE side!
                float3 moonDir = _MoonDir.xyz / max(length(_MoonDir.xyz), 0.0001);
                if (moonDir.y > -0.08)
                {
                    float moonDot = clamp(dot(d, moonDir), 0.0, 1.0);
                    float moonFade = smoothstep(-0.08, 0.12, moonDir.y);
                    float moonHalo = pow(max(moonDot, 0.0001), 38.0) * 0.20 * moonFade;
                    float moonDisc = smoothstep(0.9980, 0.9990, moonDot) * 0.85 * moonFade;
                    sky += _MoonColor.rgb * (moonHalo + moonDisc);
                }

                // Circular anti-aliased twinkling night stars above horizon
                if (_NightFactor > 0.05 && d.y > 0.05)
                {
                    float2 grid = (d.xz / (d.y + 0.35)) * 110.0;
                    float2 cell = floor(grid);
                    float2 f = frac(grid) - 0.5;
                    float rnd = Hash21(cell);
                    float dist = length(f);
                    float twinkle = 0.70 + 0.30 * sin(_Time.y * (1.8 + rnd * 2.8) + rnd * 42.0);
                    float star = step(0.991, rnd) * smoothstep(0.24, 0.03, dist) * smoothstep(0.05, 0.35, d.y) * twinkle;
                    sky += half3(0.95, 0.96, 1.0) * (star * _NightFactor * 0.90);
                }

                sky = clamp(sky, half3(0.0, 0.0, 0.0), half3(0.95, 0.92, 0.90));
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
