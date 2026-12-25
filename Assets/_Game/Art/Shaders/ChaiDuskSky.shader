Shader "ChaiDusk/SkyGradient"
{
    Properties
    {
        _TopColor ("Top Sky Color", Color) = (0.20, 0.36, 0.62, 1)
        _HorizonColor ("Horizon Color", Color) = (0.94, 0.68, 0.42, 1)
        _BottomColor ("Ground Bounce", Color) = (0.20, 0.19, 0.28, 1)
        _SunColor ("Sun Color", Color) = (0.98, 0.84, 0.56, 1)
        _SunDir ("Sun Direction", Vector) = (0.4, 0.35, 0.85, 0)
        _SunSize ("Sun Size", Range(0.01, 0.2)) = 0.045
        _Exponent ("Horizon Exponent", Range(0.2, 4.0)) = 0.95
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
                float4 _SunDir;
                float _SunSize;
                float _Exponent;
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

                float sLen = max(length(_SunDir.xyz), 0.0001);
                float3 sunDir = _SunDir.xyz / sLen;
                float sunDot = clamp(dot(d, sunDir), 0.0, 1.0);

                // Safe soft sun halo & crisp non-exploding disc (stays below Bloom threshold!)
                float sunHalo = pow(max(sunDot, 0.0001), 24.0) * 0.22;
                float sunDisc = smoothstep(1.0 - _SunSize * 0.035, 1.0 - _SunSize * 0.008, sunDot) * 0.65;
                sky += _SunColor.rgb * (sunHalo + sunDisc);

                // Hard finite clamp prevents HDR/NaN bloom blackouts!
                sky = clamp(sky, half3(0.0, 0.0, 0.0), half3(0.95, 0.92, 0.88));
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
