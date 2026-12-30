Shader "SansadSurfers/SkyGradient"
{
    Properties
    {
        _SkyPanorama ("Sky Panorama (Equirectangular)", 2D) = "white" {}
        _PanoramaBlend ("Panorama Blend", Range(0.0, 1.0)) = 0.72
        _PanoramaExposure ("Panorama Exposure", Range(0.2, 2.5)) = 1.08
        _ZenithColor ("Zenith Color", Color) = (0.31, 0.54, 0.82, 1)
        _MidColor ("Mid Sky Color", Color) = (0.56, 0.72, 0.90, 1)
        _HorizonColor ("Horizon Color", Color) = (0.96, 0.85, 0.68, 1)
        _GroundColor ("Ground Color", Color) = (0.48, 0.40, 0.35, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.88, 0.70, 1)
        _SunDirection ("Sun Direction", Vector) = (0.35, 0.48, 0.80, 0)
        _SunSize ("Sun Disc Size", Range(0.01, 0.25)) = 0.065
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

            TEXTURE2D(_SkyPanorama);
            SAMPLER(sampler_SkyPanorama);

            CBUFFER_START(UnityPerMaterial)
                float4 _SkyPanorama_ST;
                float _PanoramaBlend;
                float _PanoramaExposure;
                float4 _ZenithColor;
                float4 _MidColor;
                float4 _HorizonColor;
                float4 _GroundColor;
                float4 _SunColor;
                float4 _SunDirection;
                float _SunSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS      : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dirOS);
                float y = d.y;

                // Procedural golden-hour atmospheric gradient
                half3 grad = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.28, y));
                grad = lerp(grad, _ZenithColor.rgb, smoothstep(0.22, 0.82, y));
                grad = lerp(_GroundColor.rgb, grad, smoothstep(-0.08, 0.03, y));

                // Equirectangular sky panorama lookup
                float u = atan2(d.x, d.z) * 0.15915494 + 0.5;
                float v = asin(clamp(y, -1.0, 1.0)) * 0.31830989 + 0.5;
                half3 pano = SAMPLE_TEXTURE2D(_SkyPanorama, sampler_SkyPanorama, float2(u, v)).rgb * (half)_PanoramaExposure;

                // Blend panorama smoothly in sky dome while fading cleanly to warm horizon haze near y=0
                float skyMask = smoothstep(-0.03, 0.22, y);
                half3 sky = lerp(grad, pano * 0.72h + grad * 0.35h, (half)(_PanoramaBlend * skyMask));

                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(d, sunDir));
                float sunHalo = pow(sunDot, 16.0) * 0.42;
                float sunDisc = smoothstep(1.0 - _SunSize * 0.07, 1.0 - _SunSize * 0.02, sunDot);
                sky += _SunColor.rgb * (sunHalo + sunDisc * 1.1);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
