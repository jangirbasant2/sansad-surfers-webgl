Shader "SansadSurfers/ToonCurved"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _ShadowTint ("Shadow Tint", Color) = (0.42, 0.45, 0.62, 1)
        _OutlineColor ("Outline Color", Color) = (0.176, 0.192, 0.329, 1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.05)) = 0.014
        _RimColor ("Rim Color", Color) = (1.0, 0.94, 0.80, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.5
        _RimStrength ("Rim Strength", Range(0.0, 1.0)) = 0.25
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _ToonThreshold ("Toon Threshold", Range(-0.5, 0.5)) = 0.06
        _ToonSmooth ("Toon Smoothness", Range(0.005, 0.2)) = 0.035
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _BaseMap_ST;
            float4 _ShadowTint;
            float4 _OutlineColor;
            float _OutlineWidth;
            float4 _RimColor;
            float _RimPower;
            float _RimStrength;
            float4 _EmissionColor;
            float _ToonThreshold;
            float _ToonSmooth;
        CBUFFER_END

        // Global curved-world uniforms updated by CurvedWorldController
        float _CurvatureX;
        float _CurvatureY;
        float _CurveOriginZ;

        float3 ApplyWorldCurve(float3 positionWS)
        {
            float dz = max(0.0, positionWS.z - _CurveOriginZ);
            float dz2 = dz * dz;
            positionWS.x += _CurvatureX * dz2;
            positionWS.y += _CurvatureY * dz2;
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 positionWS  : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                posWS = ApplyWorldCurve(posWS);

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                float3 normalWS = normalize(IN.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                float ndl = dot(normalWS, mainLight.direction) * mainLight.shadowAttenuation;
                float band = smoothstep(_ToonThreshold - _ToonSmooth, _ToonThreshold + _ToonSmooth, ndl);

                half3 shadowCol = albedo * _ShadowTint.rgb;
                half3 litCol = albedo * mainLight.color;
                half3 diffuse = lerp(shadowCol, litCol, band);

                half3 ambient = SampleSH(normalWS) * albedo * 0.42;

                float3 viewDir = normalize(GetCameraPositionWS() - IN.positionWS);
                float rim = pow(1.0 - saturate(dot(normalWS, viewDir)), _RimPower);
                half3 rimGlow = _RimColor.rgb * (rim * _RimStrength * (0.35 + 0.65 * band));

                half3 color = diffuse + ambient + rimGlow + _EmissionColor.rgb;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  fogFactor  : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 worldCenter = TransformObjectToWorld(float3(0, 0, 0));
                float camDist = distance(GetCameraPositionWS(), worldCenter);
                float outlineScale = _OutlineWidth * clamp(camDist * 0.12, 0.5, 1.35);
                float3 posOS = IN.positionOS.xyz + normalize(IN.normalOS) * outlineScale;
                float3 posWS = TransformObjectToWorld(posOS);
                posWS = ApplyWorldCurve(posWS);

                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 col = MixFog(_OutlineColor.rgb, IN.fogFactor);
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
            #pragma vertex ShadowPassVert
            #pragma fragment ShadowPassFrag
            #pragma multi_compile_instancing

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                posWS = ApplyWorldCurve(posWS);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);

                posWS = posWS + _LightDirection * 0.015 + normWS * 0.015;
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 ShadowPassFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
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
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 posWS = ApplyWorldCurve(TransformObjectToWorld(IN.positionOS.xyz));
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
