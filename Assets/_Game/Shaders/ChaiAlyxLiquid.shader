Shader "ChaiThela/URP/ChaiAlyxLiquid"
{
    Properties
    {
        _BaseColor ("Liquid Body Color", Color) = (0.70, 0.35, 0.12, 0.96)
        _TopColor ("Top Surface Color", Color) = (0.76, 0.42, 0.17, 0.98)
        _FoamColor ("Organic Foam / Malai", Color) = (0.98, 0.94, 0.85, 1.0)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.94
        _FresnelPower ("Fresnel Power", Range(0.5, 6.0)) = 2.6
        _FresnelStrength ("Fresnel Sheen", Range(0, 1)) = 0.60
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.08
        _Inertia ("Inertia Ripple", Range(0, 2)) = 0.0
        _PlanePos ("Liquid Plane World Pos", Vector) = (0, 0, 0, 1)
        _PlaneNormal ("Liquid Plane World Normal", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        // Pass 1: Side / bottom front faces sliced by the world-space slosh plane (Half-Life: Alyx style)
        Pass
        {
            Name "LiquidSides"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            Stencil
            {
                Ref 7
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TopColor;
                half4 _FoamColor;
                half _Smoothness;
                half _FresnelPower;
                half _FresnelStrength;
                half _FoamAmount;
                half _Inertia;
                float4 _PlanePos;
                float4 _PlaneNormal;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float pLen = length(_PlaneNormal.xyz);
                float3 pNorm = pLen > 1e-4 ? (_PlaneNormal.xyz / pLen) : float3(0.0, 1.0, 0.0);
                float signedDist = dot(input.positionWS - _PlanePos.xyz, pNorm);
                // Clip anything above the sloshing liquid plane
                clip(-signedDist);

                float3 nWS = normalize(input.normalWS);
                float3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                Light mainLight = GetMainLight();
                half ndotl = saturate(dot(nWS, mainLight.direction));
                half3 ambientWarm = half3(0.28h, 0.22h, 0.16h);
                half3 diffuse = _BaseColor.rgb * (mainLight.color * (0.50h + 0.50h * ndotl) + ambientWarm);

                float3 hRaw = mainLight.direction + vWS;
                half3 hVec = dot(hRaw, hRaw) > 1e-5 ? (half3)normalize(hRaw) : (half3)nWS;
                half specExp = lerp(24.0h, 110.0h, _Smoothness);
                half specPow = pow(max(1e-4h, saturate(dot(nWS, hVec))), specExp);
                half3 spec = mainLight.color * specPow * 0.72h;

                half fresnel = pow(max(1e-4h, 1.0h - saturate(dot(nWS, vWS))), _FresnelPower);
                half3 rim = half3(1.0h, 0.84h, 0.62h) * fresnel * _FresnelStrength;

                half3 col = MixFog(diffuse + spec + rim, input.fogCoord);
                return half4(col, _BaseColor.a);
            }
            ENDHLSL
        }

        // Pass 2: Back-face solid top cap using the slosh plane normal + inertia ripple (closes the slice cleanly!)
        Pass
        {
            Name "LiquidTopCap"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            Stencil
            {
                Ref 7
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TopColor;
                half4 _FoamColor;
                half _Smoothness;
                half _FresnelPower;
                half _FresnelStrength;
                half _FoamAmount;
                half _Inertia;
                float4 _PlanePos;
                float4 _PlaneNormal;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogCoord : TEXCOORD1;
            };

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
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float pLen = length(_PlaneNormal.xyz);
                float3 pNorm = pLen > 1e-4 ? (_PlaneNormal.xyz / pLen) : float3(0.0, 1.0, 0.0);
                float signedDist = dot(input.positionWS - _PlanePos.xyz, pNorm);
                clip(-signedDist);

                // World-space UV ripple scaled by real vessel inertia (TNTC Half-Life: Alyx method!)
                float2 worldUV = input.positionWS.xz * 18.0;
                float speed = 0.8 + _Inertia * 2.2;
                float r1 = Noise2D(worldUV + float2(_Time.y * speed * 0.4, -_Time.y * speed * 0.3));
                float r2 = Noise2D(worldUV * 1.8 + float2(-_Time.y * speed * 0.35, _Time.y * speed * 0.45));
                float rippleAmp = 0.04 + saturate(_Inertia) * 0.16;
                float3 nWS = normalize(pNorm + float3((r1 - 0.5) * rippleAmp, 0.0, (r2 - 0.5) * rippleAmp));
                float3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Organic patchy foam only (zero circular ring/donut!)
                float foamNoise = Noise2D(worldUV * 0.65 + float2(_Time.y * 0.18, -_Time.y * 0.14));
                half foamMask = saturate(smoothstep(0.62, 0.94, foamNoise) * 0.50 * _FoamAmount);
                half3 albedo = lerp(_TopColor.rgb, _FoamColor.rgb, foamMask);

                Light mainLight = GetMainLight();
                half ndotl = saturate(dot(nWS, mainLight.direction));
                half3 diffuse = albedo * (mainLight.color * (0.55h + 0.45h * ndotl) + half3(0.28h, 0.22h, 0.16h));

                float3 hRaw = mainLight.direction + vWS;
                half3 hVec = dot(hRaw, hRaw) > 1e-5 ? (half3)normalize(hRaw) : (half3)nWS;
                half specExp = lerp(20.0h, 118.0h, _Smoothness * (1.0h - foamMask * 0.6h));
                half specPow = pow(max(1e-4h, saturate(dot(nWS, hVec))), specExp);
                half3 spec = mainLight.color * specPow * lerp(0.85h, 0.22h, foamMask);

                half fresnel = pow(max(1e-4h, 1.0h - saturate(dot(nWS, vWS))), _FresnelPower);
                half3 sheen = half3(1.0h, 0.85h, 0.64h) * fresnel * _FresnelStrength;

                half3 col = MixFog(diffuse + spec + sheen, input.fogCoord);
                return half4(col, saturate(max(_TopColor.a, foamMask + 0.92h)));
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
