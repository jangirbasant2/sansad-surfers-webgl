Shader "SansadSurfers/SkyGradient"
{
    Properties
    {
        _SkyPanorama ("Sky Panorama (Equirectangular)", 2D) = "white" {}
        _PanoramaBlend ("Panorama Blend", Range(0.0, 1.0)) = 0.42
        _PanoramaExposure ("Panorama Exposure", Range(0.2, 2.5)) = 1.06
        _ZenithColor ("Zenith Color", Color) = (0.17, 0.44, 0.82, 1)
        _MidColor ("Mid Sky Color", Color) = (0.42, 0.66, 0.91, 1)
        _HorizonColor ("Horizon Color", Color) = (0.97, 0.74, 0.42, 1)
        _GroundColor ("Ground Color", Color) = (0.41, 0.31, 0.26, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.84, 0.60, 1)
        _SunDirection ("Sun Direction", Vector) = (0.35, 0.48, 0.80, 0)
        _SunSize ("Sun Disc Size", Range(0.01, 0.25)) = 0.068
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

            float CloudFbm(float2 uv)
            {
                float v = 0.0;
                float a = 0.52;
                for (int i = 0; i < 3; i++)
                {
                    v += a * ValueNoise(uv);
                    uv = uv * 2.07 + float2(17.3, 9.1);
                    a *= 0.48;
                }
                return v;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dirOS);
                float y = d.y;

                // Vibrant late-afternoon Indian golden hour gradient
                half3 grad = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.25, y));
                grad = lerp(grad, _ZenithColor.rgb, smoothstep(0.20, 0.78, y));
                grad = lerp(_GroundColor.rgb, grad, smoothstep(-0.08, 0.03, y));

                // Equirectangular sky panorama tint
                float u = atan2(d.x, d.z) * 0.15915494 + 0.5;
                float v = asin(clamp(y, -1.0, 1.0)) * 0.31830989 + 0.5;
                half3 pano = SAMPLE_TEXTURE2D(_SkyPanorama, sampler_SkyPanorama, float2(u, v)).rgb * (half)_PanoramaExposure;

                float skyMask = smoothstep(-0.02, 0.22, y);
                half3 sky = lerp(grad, pano * 0.52h + grad * 0.56h, (half)(_PanoramaBlend * skyMask));

                // Subtle sunlit wispy golden-hour clouds above horizon
                float cloudMask = smoothstep(0.04, 0.22, y) * (1.0 - smoothstep(0.55, 0.88, y));
                if (cloudMask > 0.001)
                {
                    float2 cloudUV = d.xz / (abs(y) + 0.24) * 1.45;
                    float n = CloudFbm(cloudUV * float2(1.1, 1.9));
                    float wisp = smoothstep(0.54, 0.82, n) * cloudMask * 0.55;
                    half3 cloudTint = lerp(half3(1.0h, 0.90h, 0.76h), half3(1.0h, 0.96h, 0.88h), saturate(y * 2.5));
                    sky = lerp(sky, cloudTint, (half)wisp);
                }

                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(d, sunDir));
                float sunHalo = pow(sunDot, 12.0) * 0.48 + pow(sunDot, 3.0) * 0.12;
                float sunDisc = smoothstep(1.0 - _SunSize * 0.07, 1.0 - _SunSize * 0.02, sunDot);
                sky += _SunColor.rgb * (sunHalo + sunDisc * 1.25);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
