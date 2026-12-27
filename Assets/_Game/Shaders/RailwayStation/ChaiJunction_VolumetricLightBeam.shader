Shader "ChaiJunction/VolumetricLightBeam"
{
    Properties
    {
        [HDR] _BeamColor ("Beam Color (HDR)", Color) = (1.0, 0.78, 0.44, 0.28)
        _FresnelPower ("Edge Softness (Fresnel)", Range(0.5, 6.0)) = 2.2
        _SoftDepthFade ("Depth Intersection Fade (m)", Range(0.1, 8.0)) = 2.4
        _NearFade ("Near Emitter Fade", Range(0.01, 0.5)) = 0.08
        _FarFadePower ("Length Falloff Power", Range(0.5, 4.0)) = 1.65
        _NoiseScale ("Dust Wisp Noise Scale", Float) = 1.4
        _NoiseStrength ("Dust Wisp Strength", Range(0.0, 1.0)) = 0.38
        _ScrollSpeed ("Dust Scroll Speed", Vector) = (0.04, -0.18, 0.03, 0.0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "VolumetricBeamForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BeamColor;
                half _FresnelPower;
                half _SoftDepthFade;
                half _NearFade;
                half _FarFadePower;
                half _NoiseScale;
                half _NoiseStrength;
                float4 _ScrollSpeed;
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
                float4 screenPos  : TEXCOORD3;
                float  viewDepth  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash31(i + float3(0,0,0));
                float n100 = Hash31(i + float3(1,0,0));
                float n010 = Hash31(i + float3(0,1,0));
                float n110 = Hash31(i + float3(1,1,0));
                float n001 = Hash31(i + float3(0,0,1));
                float n101 = Hash31(i + float3(1,0,1));
                float n011 = Hash31(i + float3(0,1,1));
                float n111 = Hash31(i + float3(1,1,1));
                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);
                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                o.uv         = input.uv;
                o.screenPos  = ComputeScreenPos(o.positionCS);
                o.viewDepth  = -posInputs.positionVS.z;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));

                // Smooth Fresnel edge falloff so beam cones never look like hard geometry
                float edgeSoft = pow(saturate(abs(dot(N, V))), _FresnelPower);

                // Length attenuation along cone UV.y (0 = emitter, 1 = far end)
                float nearFade = smoothstep(0.0, _NearFade, i.uv.y);
                float farFade  = pow(saturate(1.0 - i.uv.y), _FarFadePower);

                // Soft scene depth intersection fade (no hard clipping against platforms/trains)
                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 1e-5);
                float rawDepth  = SampleSceneDepth(screenUV);
                float sceneEyeZ = LinearEyeDepth(rawDepth, _ZBufferParams);
                float depthDiff = max(0.0, sceneEyeZ - i.viewDepth);
                float depthFade = saturate(depthDiff / max(_SoftDepthFade, 0.05));

                // Animated 3D dust wisps drifting through the beam
                float3 sampleP = i.positionWS * _NoiseScale + _ScrollSpeed.xyz * _Time.y;
                float n1 = Noise3D(sampleP);
                float n2 = Noise3D(sampleP * 2.1 + float3(4.3, 1.7, 9.1));
                float dustWisp = lerp(1.0, 0.45 + 0.85 * (n1 * 0.65 + n2 * 0.35), _NoiseStrength);

                // Camera near-plane fade so flying through a beam stays smooth
                float camFade = smoothstep(0.6, 2.5, i.viewDepth);

                half alpha = _BeamColor.a * edgeSoft * nearFade * farFade * depthFade * dustWisp * camFade;
                return half4(_BeamColor.rgb, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
