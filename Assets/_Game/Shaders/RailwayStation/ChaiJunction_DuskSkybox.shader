Shader "ChaiJunction/DuskSkybox"
{
    Properties
    {
        _ZenithColor ("Zenith Twilight Indigo", Color) = (0.07, 0.08, 0.18, 1.0)
        _MidSkyColor ("Mid-Sky Dusty Mauve", Color) = (0.28, 0.21, 0.36, 1.0)
        _HorizonColor ("Horizon Warm Amber", Color) = (0.94, 0.50, 0.26, 1.0)
        _GroundColor ("Below-Horizon Ground Haze", Color) = (0.14, 0.12, 0.18, 1.0)
        [HDR] _SunColor ("Sun Disc & Mie Glow", Color) = (2.4, 1.35, 0.65, 1.0)
        _SunSize ("Sun Disc Size", Range(0.005, 0.08)) = 0.024
        _MieStrength ("Horizon Mie Scatter", Range(0.0, 2.0)) = 0.85
        _StarIntensity ("Twilight Star Intensity", Range(0.0, 1.5)) = 0.55
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidSkyColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                half _SunSize;
                half _MieStrength;
                half _StarIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
            };

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dirWS = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.dirWS);
                float h = dir.y;

                // 3-band Indian Golden Dusk -> Twilight gradient
                float tLow  = saturate(pow(max(h, 0.0), 0.42));
                float tHigh = saturate(pow(max(h, 0.0), 1.15));
                half3 sky = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, smoothstep(0.0, 0.36, tLow));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.18, 0.92, tHigh));

                // Below horizon blend
                half groundMask = smoothstep(0.0, -0.14, h);
                sky = lerp(sky, _GroundColor.rgb, groundMask);

                // Sun disc & Mie scattering aligned with main directional light
                Light mainLight = GetMainLight();
                float3 sunDir = normalize(mainLight.direction);
                float sunDot = saturate(dot(dir, sunDir));
                float mieHalo = pow(sunDot, 7.0) * _MieStrength * (1.0 - groundMask * 0.8);
                float sunDisc = smoothstep(1.0 - _SunSize * 0.04, 1.0 - _SunSize * 0.012, sunDot) * (1.0 - groundMask);
                sky += _SunColor.rgb * (mieHalo * 0.48 + sunDisc * 1.35);

                // Subtle high-altitude twilight dusk stars
                float starMask = smoothstep(0.22, 0.65, h);
                float3 starCell = floor(dir * 260.0);
                float rnd = Hash31(starCell);
                float twinkle = 0.72 + 0.28 * sin(_Time.y * (1.5 + rnd * 4.0) + rnd * 30.0);
                float star = step(0.9965, rnd) * starMask * _StarIntensity * twinkle;
                sky += half3(0.92, 0.95, 1.0) * star;

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
