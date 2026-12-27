Shader "ChaiThela/URP/ChaiLiquidSurface"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.62, 0.38, 0.22, 0.96)
        _EdgeColor ("Meniscus Edge Color", Color) = (0.85, 0.65, 0.42, 0.98)
        _FoamColor ("Foam / Malai Color", Color) = (0.98, 0.94, 0.86, 1.0)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        _FresnelPower ("Fresnel Power", Range(0.5, 6.0)) = 2.8
        _FresnelStrength ("Fresnel Sheen", Range(0, 1)) = 0.55
        _FoamAmount ("Foam / Simmer Froth", Range(0, 1)) = 0.0
        _SimmerIntensity ("Simmer Intensity", Range(0, 1)) = 0.0
        _RippleStrength ("Ripple Strength", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EdgeColor;
                half4 _FoamColor;
                half _Smoothness;
                half _FresnelPower;
                half _FresnelStrength;
                half _FoamAmount;
                half _SimmerIntensity;
                half _RippleStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 localXZ : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            // Lightweight procedural hash & value noise (zero textures required)
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                // Keep geometry perfectly flat & circular (zero weird wobble/warping!)
                // All boiling ripples & shimmer happen crisply in the fragment shader + real 3D bubbles.
                float3 posOS = input.positionOS.xyz;

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.localXZ = input.positionOS.xz;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float timeVal = _Time.y;
                float speed = lerp(0.75, 2.8, _SimmerIntensity);

                // Normalize local disc radius (Unity Cylinder radius is 0.5)
                float radial01 = saturate(length(input.localXZ) * 2.0);
                float meniscus = smoothstep(0.68, 0.99, radial01);

                // Procedural flowing ripple normal perturbation
                float2 p = input.localXZ * lerp(9.0, 15.0, _SimmerIntensity);
                float n1 = Noise2D(p + float2(timeVal * speed * 0.45, -timeVal * speed * 0.32));
                float n2 = Noise2D(p * 1.7 + float2(-timeVal * speed * 0.38, timeVal * speed * 0.50));
                float nx = (n1 - 0.5) * 2.0;
                float nz = (n2 - 0.5) * 2.0;

                // No expanding concentric white circle — natural organic noise shimmer + real 3D boiling bubbles!
                float3 nWS = normalize(input.normalWS + float3(nx * 0.18, 0.0, nz * 0.18) * max(0.20, _RippleStrength));
                float3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Organic patchy malai/froth pockets ONLY — ZERO circular rim tube/donut!
                float foamNoise = Noise2D(input.localXZ * 10.5 + float2(timeVal * 0.22, -timeVal * 0.19)) * 0.65
                                + Noise2D(input.localXZ * 21.0 + float2(-timeVal * 0.34, timeVal * 0.29)) * 0.35;
                float foamMask = saturate(smoothstep(0.60, 0.93, foamNoise) * 0.52 * _FoamAmount);

                // Rich warm depth gradient with no bright circular tube edge
                half3 albedo = lerp(_BaseColor.rgb * 0.95h, _EdgeColor.rgb, meniscus * 0.18h);
                albedo = lerp(albedo, _FoamColor.rgb, foamMask);

                // Main directional light + warm golden bounce ambient (prevents muddy grey chai!)
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half atten = lerp(0.55h, 1.0h, mainLight.shadowAttenuation);
                half ndotl = saturate(dot(nWS, mainLight.direction));
                half3 diffuse = albedo * (mainLight.color * atten * (0.50h + 0.50h * ndotl) + half3(0.28h, 0.22h, 0.16h));

                half3 hVec = normalize(mainLight.direction + vWS);
                half specExp = lerp(18.0h, 96.0h, _Smoothness * (1.0h - foamMask * 0.65h));
                half specPow = pow(max(1e-4h, saturate(dot(nWS, hVec))), specExp);
                half3 specular = mainLight.color * mainLight.shadowAttenuation * specPow * lerp(0.85h, 0.20h, foamMask);

                half fresnel = pow(max(1e-4h, 1.0h - saturate(dot(nWS, vWS))), _FresnelPower);
                half3 duskSkyTint = half3(1.0h, 0.84h, 0.64h);
                half3 sheen = duskSkyTint * fresnel * _FresnelStrength * (1.0h - foamMask * 0.55h);

                half3 finalRgb = diffuse + specular + sheen;
                finalRgb = MixFog(finalRgb, input.fogCoord);

                half alpha = saturate(lerp(_BaseColor.a, max(_BaseColor.a, 0.98h), foamMask + fresnel * 0.25h));
                return half4(finalRgb, alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
