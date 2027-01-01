Shader "MetroS25/GasMaskGlass"
{
    Properties
    {
        _CondensationTex ("Condensation Droplets (RG Normal / B Mask)", 2D) = "gray" {}
        _CrackTex ("Crack Mask (R Mask / G Highlight)", 2D) = "black" {}
        _TintColor ("Glass Edge Tint", Color) = (0.06, 0.09, 0.08, 0.55)
        _MaskOpacity ("Mask Opacity", Range(0, 1)) = 1.0
        _Condensation ("Condensation Level", Range(0, 1)) = 0.25
        _CrackLevel ("Crack Level", Range(0, 1)) = 0.0
        _WipeProgress ("Wipe Sweep Progress", Range(0, 1)) = 0.0
        _BreathFog ("Breath Fog", Range(0, 1)) = 0.12
        _ChromaticAmount ("Edge Chromatic Aberration", Range(0, 0.02)) = 0.006
        _VignetteStrength ("Mask Rim Vignette", Range(0, 1)) = 0.85
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+50"
            "RenderType" = "Transparent"
        }

        Pass
        {
            Name "GasMaskOverlay"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 uv : TEXCOORD0;
            };

            TEXTURE2D(_CondensationTex);
            SAMPLER(sampler_CondensationTex);
            TEXTURE2D(_CrackTex);
            SAMPLER(sampler_CrackTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                half _MaskOpacity;
                half _Condensation;
                half _CrackLevel;
                half _WipeProgress;
                half _BreathFog;
                half _ChromaticAmount;
                half _VignetteStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half2 uv = input.uv;
                half2 centered = uv - half2(0.5h, 0.5h);
                half radius = length(centered * half2(1.15h, 1.0h));

                // Wipe mask clears condensation along a diagonal hand sweep
                half sweepCoord = uv.x * 0.85h + uv.y * 0.15h;
                half wipeBand = smoothstep(_WipeProgress - 0.18h, _WipeProgress + 0.04h, sweepCoord);
                half wipeClear = (_WipeProgress > 0.001h) ? wipeBand : 1.0h;

                // Subtle chromatic offset sampling near lens edges
                half2 chromaOffset = centered * (_ChromaticAmount * radius * 2.0h);
                half condR = SAMPLE_TEXTURE2D(_CondensationTex, sampler_CondensationTex, uv + chromaOffset).b;
                half condG = SAMPLE_TEXTURE2D(_CondensationTex, sampler_CondensationTex, uv).b;
                half condB = SAMPLE_TEXTURE2D(_CondensationTex, sampler_CondensationTex, uv - chromaOffset).b;
                half3 droplets = half3(condR, condG, condB) * _Condensation * wipeClear;

                // Breath fog around lower center of glass
                half breathArea = smoothstep(0.62h, 0.12h, length(centered - half2(0.0h, -0.22h)));
                half fog = breathArea * _BreathFog * wipeClear;

                // Crack overlay scaled by damage level
                half2 crackSample = SAMPLE_TEXTURE2D(_CrackTex, sampler_CrackTex, uv).rg;
                half crackAlpha = saturate(crackSample.r * _CrackLevel * 1.45h);
                half3 crackColor = lerp(half3(0.75h, 0.84h, 0.82h), half3(1.0h, 1.0h, 1.0h), crackSample.g);

                // Heavy rubber mask rim vignette
                half rim = smoothstep(0.42h, 0.68h, radius) * _VignetteStrength;

                half3 color = _TintColor.rgb * rim;
                color += droplets * half3(0.55h, 0.62h, 0.58h) * 0.5h;
                color += fog * half3(0.42h, 0.48h, 0.46h) * 0.45h;
                color = lerp(color, crackColor, crackAlpha * 0.72h);

                half alpha = saturate(rim * 0.92h + dot(droplets, half3(0.33h, 0.33h, 0.33h)) * 0.52h + fog * 0.42h + crackAlpha * 0.85h);
                alpha *= _MaskOpacity;

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
