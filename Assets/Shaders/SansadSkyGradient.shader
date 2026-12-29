Shader "SansadSurfers/SkyGradient"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.294, 0.549, 0.910, 1)
        _MidColor ("Mid Sky Color", Color) = (0.620, 0.780, 0.961, 1)
        _HorizonColor ("Horizon Color", Color) = (1.000, 0.890, 0.659, 1)
        _GroundColor ("Ground Color", Color) = (0.878, 0.706, 0.514, 1)
        _SunColor ("Sun Color", Color) = (1.000, 0.941, 0.831, 1)
        _SunDirection ("Sun Direction", Vector) = (0.35, 0.55, 0.75, 0)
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

            CBUFFER_START(UnityPerMaterial)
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

                half3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.28, y));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.22, 0.82, y));
                sky = lerp(_GroundColor.rgb, sky, smoothstep(-0.08, 0.03, y));

                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(d, sunDir));
                float sunHalo = pow(sunDot, 14.0) * 0.45;
                float sunDisc = smoothstep(1.0 - _SunSize * 0.08, 1.0 - _SunSize * 0.02, sunDot);
                sky += _SunColor.rgb * (sunHalo + sunDisc * 1.15);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
