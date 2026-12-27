Shader "ChaiJunction/InstancedFoliage"
{
    Properties
    {
        _BaseColor ("Leaf Base Color", Color) = (0.16, 0.38, 0.17, 1.0)
        _TipColor ("Sunlit Leaf Tip Color", Color) = (0.34, 0.56, 0.22, 1.0)
        _SubsurfaceColor ("Dusk Backlight Tint", Color) = (0.92, 0.62, 0.26, 1.0)
        _WindSpeed ("Wind Speed", Range(0.0, 5.0)) = 1.45
        _WindStrength ("Wind Sway Strength", Range(0.0, 0.35)) = 0.09
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "InstancedFoliageForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half4 _SubsurfaceColor;
                half _WindSpeed;
                half _WindStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                half   hueVar     : TEXCOORD3;
                half   fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);

                // Deterministic per-instance phase & wind sway weighted by canopy height (uv.y)
                float phase = posWS.x * 0.37 + posWS.z * 0.53;
                float swayX = sin(_Time.y * _WindSpeed + phase) * _WindStrength * input.uv.y;
                float swayZ = cos(_Time.y * _WindSpeed * 0.78 + phase * 1.3) * _WindStrength * 0.7 * input.uv.y;
                posWS.x += swayX;
                posWS.z += swayZ;

                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                o.uv         = input.uv;
                o.hueVar     = frac(sin(dot(floor(posWS.xz * 0.25), float2(12.9898, 78.233))) * 43758.5453);
                o.fogFactor  = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half3 albedo = lerp(_BaseColor.rgb, _TipColor.rgb, saturate(i.uv.y * 0.8 + i.hueVar * 0.35));

                // Soft wrapped diffuse + warm sunset subsurface translucency
                float ndotl = saturate((dot(N, mainLight.direction) + 0.35) / 1.35);
                float backLight = pow(saturate(dot(V, -mainLight.direction)), 3.0) * 0.42;

                half3 ambient = SampleSH(N) * albedo;
                half3 direct  = mainLight.color * mainLight.shadowAttenuation * (albedo * ndotl + _SubsurfaceColor.rgb * backLight);
                half3 col = MixFog(ambient + direct, i.fogFactor);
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
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, float3(0, 1, 0)));
                return o;
            }

            half4 ShadowFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
