Shader "MetroS25/VolumetricLightCone"
{
    Properties
    {
        _ConeColor ("Cone Color", Color) = (1.0, 0.90, 0.72, 0.22)
        _DustNoiseTex ("Dust Noise (R)", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 4)) = 1.15
        _DepthFadeDistance ("Soft Depth Fade Distance", Range(0.1, 4.0)) = 1.25
        _EdgeSoftness ("Fresnel Edge Softness", Range(0.5, 5.0)) = 2.4
        _DistanceFade ("Axial Fade Power", Range(0.5, 4.0)) = 1.8
        _NoiseSpeed ("Dust Drift Speed", Vector) = (0.04, -0.07, 0.0, 0.0)
        _NoiseStrength ("Dust Noise Strength", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "VolumetricCone"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half3 normalOS : NORMAL;
                half2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half3 viewDirWS : TEXCOORD1;
                half2 uv : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
            };

            TEXTURE2D(_DustNoiseTex);
            SAMPLER(sampler_DustNoiseTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _ConeColor;
                half _Intensity;
                half _DepthFadeDistance;
                half _EdgeSoftness;
                half _DistanceFade;
                half4 _NoiseSpeed;
                half _NoiseStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(posWS);
                output.uv = input.uv;
                output.screenPos = ComputeScreenPos(output.positionCS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 N = normalize(input.normalWS);
                half3 V = normalize(input.viewDirWS);
                half fresnel = pow(saturate(abs(dot(N, V))), _EdgeSoftness);

                // Axial fade from bulb tip (uv.y = 1) to far end (uv.y = 0)
                half axial = pow(saturate(input.uv.y), _DistanceFade);

                // Soft intersection fade using URP Depth Texture
                float2 screenUV = input.screenPos.xy / max(input.screenPos.w, 0.0001);
                float rawSceneDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawSceneDepth, _ZBufferParams);
                float fragEyeDepth = input.screenPos.w;
                half depthFade = saturate((half)((sceneEyeDepth - fragEyeDepth) / max(0.05, _DepthFadeDistance)));

                // Dual-scrolling FP16 dust motes noise
                half2 uvA = input.uv * half2(2.2h, 1.8h) + _NoiseSpeed.xy * (half)_Time.y;
                half2 uvB = input.uv * half2(3.4h, 2.7h) - _NoiseSpeed.xy * (half)_Time.y * 0.65h;
                half noiseA = SAMPLE_TEXTURE2D(_DustNoiseTex, sampler_DustNoiseTex, uvA).r;
                half noiseB = SAMPLE_TEXTURE2D(_DustNoiseTex, sampler_DustNoiseTex, uvB).r;
                half dust = lerp(1.0h, (noiseA + noiseB) * 0.5h, _NoiseStrength);

                half alpha = _ConeColor.a * fresnel * axial * depthFade * dust * _Intensity;
                return half4(_ConeColor.rgb * _Intensity, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
