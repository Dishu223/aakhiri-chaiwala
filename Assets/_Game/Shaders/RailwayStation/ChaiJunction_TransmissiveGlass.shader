Shader "ChaiJunction/TransmissiveGlass"
{
    Properties
    {
        _BaseColor ("Tint Color", Color) = (0.72, 0.84, 0.90, 0.34)
        _IORRefraction ("Refraction Strength", Range(0.0, 0.08)) = 0.024
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 3.8
        _FresnelColor ("Grazing Reflection Color", Color) = (1.0, 0.78, 0.54, 1.0)
        _ReflectionIntensity ("Reflection Intensity", Range(0.0, 2.5)) = 1.25
        _DustRoughness ("Dust / Rain Streak Intensity", Range(0.0, 1.0)) = 0.28
        _DustScale ("Dust Streak Scale", Vector) = (6.0, 18.0, 0.0, 0.0)
        [HDR] _InteriorGlowColor ("Interior Warm Glow (HDR)", Color) = (1.0, 0.62, 0.24, 1.0)
        _InteriorGlowIntensity ("Interior Glow Intensity", Range(0.0, 3.5)) = 1.05
        _InteriorParallaxDepth ("Interior Parallax Depth", Range(0.0, 0.35)) = 0.16
        _Smoothness ("Specular Smoothness", Range(0.1, 1.0)) = 0.92
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "TransmissiveGlassForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _IORRefraction;
                half _FresnelPower;
                half4 _FresnelColor;
                half _ReflectionIntensity;
                half _DustRoughness;
                float4 _DustScale;
                half4 _InteriorGlowColor;
                half _InteriorGlowIntensity;
                half _InteriorParallaxDepth;
                half _Smoothness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 tangentWS   : TEXCOORD2;
                float3 bitangentWS : TEXCOORD3;
                float2 uv          : TEXCOORD4;
                float4 screenPos   : TEXCOORD5;
                half   fogFactor   : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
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
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                o.positionCS  = posInputs.positionCS;
                o.positionWS  = posInputs.positionWS;
                o.normalWS    = normInputs.normalWS;
                o.tangentWS   = normInputs.tangentWS;
                o.bitangentWS = normInputs.bitangentWS;
                o.uv          = input.uv;
                o.screenPos   = ComputeScreenPos(o.positionCS);
                o.fogFactor   = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 1e-5);

                // Subtle dust / vertical rain-streak roughness variation
                float streak   = ValueNoise(i.uv * _DustScale.xy);
                float fineDust = ValueNoise(i.uv * (_DustScale.xy * 2.7));
                float grime    = saturate(lerp(fineDust, streak, 0.65) * _DustRoughness);

                // Screen-space refraction offset driven by view-space normal & grime
                float3 normalVS  = TransformWorldToViewDir(N, true);
                float2 refrOffset = normalVS.xy * (_IORRefraction * (1.0 - grime * 0.45));
                float2 sampleUV   = clamp(screenUV + refrOffset, 0.001, 0.999);
                half3 refractedScene = SampleSceneColor(sampleUV);

                // Interior warm parallax depth glow (replaces flat orange window quads)
                float3 T = normalize(i.tangentWS);
                float3 B = normalize(i.bitangentWS);
                float3x3 tbn = float3x3(T, B, N);
                float3 viewTS = mul(tbn, V);
                float2 parallaxUV = i.uv - (viewTS.xy / max(abs(viewTS.z), 0.25)) * _InteriorParallaxDepth;

                float interiorGrad = smoothstep(0.05, 0.95, 1.0 - frac(parallaxUV.y));
                float interiorBand = smoothstep(0.18, 0.58, ValueNoise(parallaxUV * float2(3.5, 1.8)));
                // Subtle horizontal window-bar silhouette inside coach glass
                float barMask = 1.0 - 0.35 * smoothstep(0.08, 0.0, abs(frac(i.uv.y * 3.0) - 0.5));
                half3 interiorGlow = _InteriorGlowColor.rgb * _InteriorGlowIntensity
                                   * lerp(0.38, 1.0, interiorGrad) * lerp(0.68, 1.0, interiorBand) * barMask;

                // Grazing Fresnel + specular sun highlight
                float ndotv   = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, _FresnelPower);

                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + V);
                float specPow = exp2(10.0 * (_Smoothness * (1.0 - grime * 0.45)) + 1.0);
                float spec = pow(saturate(dot(N, H)), specPow);
                half3 specular = mainLight.color * spec * (1.0 - grime * 0.35);

                half3 glassTint  = refractedScene * lerp(half3(1.0, 1.0, 1.0), _BaseColor.rgb, _BaseColor.a + 0.28);
                half3 finalColor = glassTint + interiorGlow + (_FresnelColor.rgb * fresnel * _ReflectionIntensity) + specular;
                finalColor = lerp(finalColor, _BaseColor.rgb * 0.85 + interiorGlow * 0.35, grime * 0.22);

                half finalAlpha = saturate(_BaseColor.a + fresnel * 0.56 + grime * 0.20 + (_InteriorGlowIntensity * 0.24));
                finalColor = MixFog(finalColor, i.fogFactor);
                return half4(finalColor, finalAlpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
