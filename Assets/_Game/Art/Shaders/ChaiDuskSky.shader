Shader "ChaiDusk/SkyGradient"
{
    Properties
    {
        _TopColor ("Top Sky Color", Color) = (0.20, 0.36, 0.62, 1)
        _HorizonColor ("Horizon Color", Color) = (0.98, 0.72, 0.44, 1)
        _BottomColor ("Ground Bounce", Color) = (0.26, 0.24, 0.33, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.88, 0.60, 1)
        _SunDir ("Sun Direction", Vector) = (0.4, 0.35, 0.85, 0)
        _SunSize ("Sun Size", Range(0.01, 0.2)) = 0.055
        _Exponent ("Horizon Exponent", Range(0.2, 4.0)) = 0.9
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
                float3 d = normalize(i.dir);
                float h = d.y;
                half3 sky = h >= 0.0
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(h), _Exponent))
                    : lerp(_HorizonColor.rgb, _BottomColor.rgb, pow(saturate(-h), 0.7));

                float3 sunDir = normalize(_SunDir.xyz);
                float sunDot = dot(d, sunDir);
                float sunHalo = pow(saturate(sunDot), 10.0) * 0.35;
                float sunDisc = smoothstep(1.0 - _SunSize * 0.05, 1.0 - _SunSize * 0.01, sunDot);
                sky += _SunColor.rgb * (sunHalo + sunDisc * 1.15);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
