Shader "ChaiDusk/Toon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.91, 0.84, 0.72, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _ShadowTint ("Shadow Tint", Color) = (0.24, 0.26, 0.40, 1)
        _RimColor ("Rim Color", Color) = (1.0, 0.82, 0.48, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.5
        _RimStrength ("Rim Strength", Range(0.0, 1.0)) = 0.25
        _BandMid ("Shadow Band Threshold", Range(0.0, 1.0)) = 0.35
        _BandHigh ("Highlight Band Threshold", Range(0.0, 1.0)) = 0.78
        _BandSmooth ("Band Smoothness", Range(0.005, 0.12)) = 0.035
        _SpecStrength ("Specular Pop", Range(0.0, 1.0)) = 0.12
        _SpecSize ("Specular Size", Range(0.85, 0.999)) = 0.96
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _OutlineColor ("Outline Color", Color) = (0.16, 0.15, 0.21, 1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.025)) = 0.004
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _ShadowTint;
                float4 _RimColor;
                float4 _EmissionColor;
                float4 _OutlineColor;
                float _RimPower;
                float _RimStrength;
                float _BandMid;
                float _BandHigh;
                float _BandSmooth;
                float _SpecStrength;
                float _SpecSize;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texSample.rgb * _BaseColor.rgb;

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                float ndotl = dot(normalWS, mainLight.direction) * 0.5 + 0.5;
                float atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                float litInput = ndotl * lerp(0.35, 1.0, atten);

                float band1 = smoothstep(_BandMid - _BandSmooth, _BandMid + _BandSmooth, litInput);
                float band2 = smoothstep(_BandHigh - _BandSmooth, _BandHigh + _BandSmooth, litInput);

                half3 shadowColor = albedo * lerp(_ShadowTint.rgb, half3(1, 1, 1), 0.18);
                half3 midColor = albedo * mainLight.color * 0.88;
                half3 brightColor = albedo * mainLight.color * 1.12;

                half3 color = lerp(shadowColor, midColor, band1);
                color = lerp(color, brightColor, band2 * 0.65);

                // Additional point lights (stall bulbs, Diwali jhalar, streetlights!)
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                half3 addColor = half3(0, 0, 0);
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light light = GetAdditionalLight(i, input.positionWS);
                    float addNdotL = saturate(dot(normalWS, light.direction));
                    float addBand = smoothstep(0.12, 0.25, addNdotL);
                    addColor += albedo * light.color * (light.distanceAttenuation * light.shadowAttenuation * addBand * 0.9);
                }
                color += addColor;
                #endif

                // Subtle toon rim light
                float rim = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                float rimBand = smoothstep(0.42, 0.52, rim);
                color += _RimColor.rgb * (rimBand * _RimStrength * lerp(0.35, 1.0, band1));

                // Specular pop for brass, steel, glass, ceramic
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                float spec = smoothstep(_SpecSize, _SpecSize + 0.015, dot(normalWS, halfVec)) * atten;
                color += mainLight.color * (spec * _SpecStrength);

                // Ambient harmonic bounce tinted warmly
                half3 ambient = SampleSH(normalWS) * albedo * 0.42;
                color += ambient;

                // Emission (lights, flames, glowing buttons)
                color += _EmissionColor.rgb;

                color = MixFog(color, input.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _ShadowTint;
                float4 _RimColor;
                float4 _EmissionColor;
                float4 _OutlineColor;
                float _RimPower;
                float _RimStrength;
                float _BandMid;
                float _BandHigh;
                float _BandSmooth;
                float _SpecStrength;
                float _SpecSize;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogCoord : TEXCOORD0;
            };

            Varyings vertOutline(Attributes input)
            {
                Varyings output;
                float3 expandedOS = input.positionOS.xyz + normalize(input.normalOS) * _OutlineWidth;
                VertexPositionInputs posInputs = GetVertexPositionInputs(expandedOS);
                output.positionCS = posInputs.positionCS;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                if (_OutlineWidth <= 0.0001) discard;
                half3 col = MixFog(_OutlineColor.rgb, input.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
    FallBack Off
}
