Shader "SansadSurfers/PBRCurved"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo (RGB) Alpha (A)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint Color", Color) = (1, 1, 1, 1)
        _BumpMap ("Normal Map (OpenGL)", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0.0, 2.0)) = 1.0
        _ORMMap ("ORM Mask (R=AO, G=Rough, B=Metal)", 2D) = "white" {}
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.0
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.55
        _OcclusionStrength ("Occlusion Strength", Range(0.0, 1.0)) = 0.85
        [Toggle] _UseNormalMap ("Use Normal Map", Float) = 1.0
        [Toggle] _UseORM ("Use ORM Map", Float) = 1.0
        _EmissionMap ("Emission Map", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _RimColor ("Rim Color", Color) = (1.0, 0.90, 0.72, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 4.0
        _RimStrength ("Rim Strength", Range(0.0, 1.0)) = 0.14
        [Toggle] _UseBoxProjection ("World Box UV Projection", Float) = 0.0
        _TriplanarScale ("Box Projection UV Scale", Float) = 0.35
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clipping", Float) = 0.0
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2.0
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
            float _BumpScale;
            float _Metallic;
            float _Smoothness;
            float _OcclusionStrength;
            float _UseNormalMap;
            float _UseORM;
            float4 _EmissionColor;
            float4 _RimColor;
            float _RimPower;
            float _RimStrength;
            float _UseBoxProjection;
            float _TriplanarScale;
            float _Cutoff;
            float _Cull;
        CBUFFER_END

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

        float2 ComputeSurfaceUV(float2 meshUV, float3 posWSPreCurve, float3 normalWS)
        {
            if (_UseBoxProjection < 0.5)
                return TRANSFORM_TEX(meshUV, _BaseMap);

            float3 an = abs(normalWS);
            float2 boxUV;
            if (an.y >= an.x && an.y >= an.z)
                boxUV = posWSPreCurve.xz;
            else if (an.x >= an.z)
                boxUV = posWSPreCurve.zy;
            else
                boxUV = posWSPreCurve.xy;
            return boxUV * _TriplanarScale * _BaseMap_ST.xy + _BaseMap_ST.zw;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ SANSAD_LOW_QUALITY
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_ORMMap);
            SAMPLER(sampler_ORMMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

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
                float4 positionCS     : SV_POSITION;
                float2 uv             : TEXCOORD0;
                float3 normalWS       : TEXCOORD1;
                float4 tangentWS      : TEXCOORD2;
                float3 positionWS     : TEXCOORD3;
                float3 posWSPreCurve  : TEXCOORD4;
                float  fogFactor      : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                float3 posPre = posInputs.positionWS;
                float3 posWS = ApplyWorldCurve(posPre);

                OUT.posWSPreCurve = posPre;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.tangentWS = float4(normInputs.tangentWS, IN.tangentOS.w * GetOddNegativeScale());
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 geomNormalWS = normalize(IN.normalWS) * (facing < 0.0h ? -1.0h : 1.0h);
                float2 surfUV = ComputeSurfaceUV(IN.uv, IN.posWSPreCurve, geomNormalWS);

                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, surfUV);
                half alpha = baseTex.a * (half)_BaseColor.a;
                #if defined(_ALPHATEST_ON)
                    clip(alpha - (half)_Cutoff);
                #endif

                half3 albedo = baseTex.rgb * (half3)_BaseColor.rgb;

                half3 normalWS = geomNormalWS;
                #if !defined(SANSAD_LOW_QUALITY)
                    if (_UseNormalMap > 0.5)
                    {
                        half4 packedNorm = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, surfUV);
                        half3 normalTS = UnpackNormalScale(packedNorm, (half)_BumpScale);
                        float3 bitangentWS = cross(geomNormalWS, IN.tangentWS.xyz) * IN.tangentWS.w;
                        normalWS = normalize(TransformTangentToWorld(normalTS, half3x3(IN.tangentWS.xyz, bitangentWS, geomNormalWS)));
                    }
                #endif

                half occlusion = 1.0h;
                half smoothness = (half)_Smoothness;
                half metallic = (half)_Metallic;

                if (_UseORM > 0.5)
                {
                    half3 orm = SAMPLE_TEXTURE2D(_ORMMap, sampler_ORMMap, surfUV).rgb;
                    occlusion = lerp(1.0h, orm.r, (half)_OcclusionStrength);
                    half roughness = orm.g;
                    smoothness = saturate((1.0h - roughness) * ((half)_Smoothness * 1.45h));
                    metallic = saturate(max((half)_Metallic, orm.b));
                }

                half3 viewDirWS = SafeNormalize(GetCameraPositionWS() - IN.positionWS);
                half4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                BRDFData brdfData;
                half tmpAlpha = 1.0h;
                InitializeBRDFData(albedo, metallic, half3(0, 0, 0), smoothness, tmpAlpha, brdfData);

                half3 direct = LightingPhysicallyBased(brdfData, mainLight, normalWS, viewDirWS, false);
                half3 giDiffuse = SampleSH(normalWS) * brdfData.diffuse * occlusion;

                half3 giSpec = half3(0, 0, 0);
                #if !defined(SANSAD_LOW_QUALITY)
                    half3 reflDir = reflect(-viewDirWS, normalWS);
                    half3 envCol = GlossyEnvironmentReflection(reflDir, brdfData.perceptualRoughness, occlusion);
                    float fresnel = Pow4(1.0 - saturate(dot(normalWS, viewDirWS)));
                    giSpec = envCol * lerp(brdfData.specular, (half3)brdfData.grazingTerm, (half)fresnel) * occlusion;
                #endif

                half rim = pow(1.0h - saturate(dot(normalWS, viewDirWS)), (half)_RimPower);
                half3 rimGlow = (half3)_RimColor.rgb * (rim * (half)_RimStrength * occlusion);

                half3 emission = (half3)_EmissionColor.rgb * SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, surfUV).rgb;
                // Preserve crisp flat emission when _EmissionMap is default black (fallback adds solid glow cleanly)
                emission = max(emission, (half3)_EmissionColor.rgb * 0.65h);

                half3 color = direct + giDiffuse + giSpec + rimGlow + emission;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowPassVert
            #pragma fragment ShadowPassFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS    : SV_POSITION;
                float2 uv            : TEXCOORD0;
                float3 posWSPreCurve : TEXCOORD1;
                float3 normalWS      : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posPre = TransformObjectToWorld(IN.positionOS.xyz);
                float3 posWS = ApplyWorldCurve(posPre);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);

                posWS = ApplyShadowBias(posWS, normWS, _LightDirection);
                float4 positionCS = TransformWorldToHClip(posWS);
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.positionCS = positionCS;
                OUT.uv = IN.uv;
                OUT.posWSPreCurve = posPre;
                OUT.normalWS = normWS;
                return OUT;
            }

            half4 ShadowPassFrag(Varyings IN) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    float2 uv = ComputeSurfaceUV(IN.uv, IN.posWSPreCurve, normalize(IN.normalWS));
                    half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * (half)_BaseColor.a;
                    clip(a - (half)_Cutoff);
                #endif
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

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
                float4 positionCS    : SV_POSITION;
                float2 uv            : TEXCOORD0;
                float3 posWSPreCurve : TEXCOORD1;
                float3 normalWS      : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 posPre = TransformObjectToWorld(IN.positionOS.xyz);
                float3 posWS = ApplyWorldCurve(posPre);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.posWSPreCurve = posPre;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    float2 uv = ComputeSurfaceUV(IN.uv, IN.posWSPreCurve, normalize(IN.normalWS));
                    half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * (half)_BaseColor.a;
                    clip(a - (half)_Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
