Shader "SoccerRunner/EnergyShield"
{
    Properties
    {
        [HDR] _ShieldColor ("Shield Color", Color) = (0.05, 0.35, 1.5, 1)
        [HDR] _RimColor ("Rim Color", Color) = (0.1, 1.0, 3.0, 1)
        [HDR] _WaveColor ("Wave Color", Color) = (0.1, 0.7, 2.5, 1)

        _BaseAlpha ("Base Alpha", Range(0, 1)) = 0.06
        _RimAlpha ("Rim Alpha", Range(0, 1)) = 0.6
        _WaveAlpha ("Wave Alpha", Range(0, 1)) = 0.35

        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.5
        _FresnelIntensity ("Fresnel Intensity", Range(0, 5)) = 1.5

        _WaveDensity ("Wave Density", Range(1, 40)) = 12
        _WaveSpeed ("Wave Speed", Range(-10, 10)) = 2
        _WaveThickness ("Wave Thickness", Range(0.01, 1)) = 0.15
        _WaveIntensity ("Wave Intensity", Range(0, 3)) = 1

        _SecondWaveDensity ("Second Wave Density", Range(1, 40)) = 8
        _SecondWaveSpeed ("Second Wave Speed", Range(-10, 10)) = -1.3
        _SecondWaveIntensity ("Second Wave Intensity", Range(0, 3)) = 0.6

        _DistortionSpeed ("Distortion Speed", Range(0, 10)) = 1.2
        _DistortionStrength ("Distortion Strength", Range(0, 2)) = 0.2

        _PulseSpeed ("Pulse Speed", Range(0, 10)) = 2
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.08

        _EmissionStrength ("Emission Strength", Range(0, 10)) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "EnergyShield"

            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;

                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;

                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)

            float4 _ShieldColor;
            float4 _RimColor;
            float4 _WaveColor;

            float _BaseAlpha;
            float _RimAlpha;
            float _WaveAlpha;

            float _FresnelPower;
            float _FresnelIntensity;

            float _WaveDensity;
            float _WaveSpeed;
            float _WaveThickness;
            float _WaveIntensity;

            float _SecondWaveDensity;
            float _SecondWaveSpeed;
            float _SecondWaveIntensity;

            float _DistortionSpeed;
            float _DistortionStrength;

            float _PulseSpeed;
            float _PulseAmount;

            float _EmissionStrength;

            CBUFFER_END


            Varyings Vert(Attributes input)
            {
                Varyings output;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);

                output.positionWS = worldPos;
                output.positionOS = input.positionOS.xyz;

                output.normalWS =
                    TransformObjectToWorldNormal(input.normalOS);

                output.positionCS =
                    TransformWorldToHClip(worldPos);

                return output;
            }


            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y;

                // =====================================================
                // NORMAL + VIEW
                // =====================================================

                float3 normalWS =
                    normalize(input.normalWS);

                float3 viewDirWS =
                    normalize(
                        _WorldSpaceCameraPos.xyz -
                        input.positionWS
                    );


                // =====================================================
                // FRESNEL
                //
                // Kürenin kenarlarını parlatır.
                // =====================================================

                float NdotV =
                    saturate(
                        abs(
                            dot(normalWS, viewDirWS)
                        )
                    );

                float fresnel =
                    pow(
                        1.0 - NdotV,
                        _FresnelPower
                    );

                fresnel *=
                    _FresnelIntensity;


                // =====================================================
                // PROCEDURAL DISTORTION
                // =====================================================

                float distortion1 =
                    sin(
                        input.positionOS.x * 7.0 +
                        input.positionOS.z * 5.0 +
                        time * _DistortionSpeed
                    );

                float distortion2 =
                    cos(
                        input.positionOS.y * 9.0 -
                        input.positionOS.x * 4.0 -
                        time * (_DistortionSpeed * 0.73)
                    );

                float distortion =
                    (distortion1 + distortion2) *
                    0.5 *
                    _DistortionStrength;


                // =====================================================
                // ANA ENERJİ DALGASI
                // =====================================================

                float waveCoord =
                    input.positionOS.y *
                    _WaveDensity;

                waveCoord +=
                    time *
                    _WaveSpeed;

                waveCoord +=
                    distortion;


                float waveSin =
                    sin(waveCoord);


                float wave =
                    1.0 -
                    smoothstep(
                        0.0,
                        _WaveThickness,
                        abs(waveSin)
                    );

                wave *=
                    _WaveIntensity;


                // =====================================================
                // İKİNCİ DALGA
                //
                // Çapraz şekilde yüzeyde hareket eder.
                // =====================================================

                float secondCoord =
                    (
                        input.positionOS.x +
                        input.positionOS.z
                    ) *
                    _SecondWaveDensity;

                secondCoord +=
                    time *
                    _SecondWaveSpeed;

                secondCoord -=
                    distortion * 1.5;


                float secondSin =
                    sin(secondCoord);


                float secondWave =
                    1.0 -
                    smoothstep(
                        0.0,
                        _WaveThickness * 1.5,
                        abs(secondSin)
                    );

                secondWave *=
                    _SecondWaveIntensity;


                // =====================================================
                // DALGALARI BİRLEŞTİR
                // =====================================================

                float energyWave =
                    saturate(
                        wave +
                        secondWave
                    );


                // =====================================================
                // HAFİF PULSE
                // =====================================================

                float pulse =
                    1.0 +
                    sin(
                        time *
                        _PulseSpeed
                    ) *
                    _PulseAmount;


                // =====================================================
                // COLOR
                // =====================================================

                float3 baseColor =
                    _ShieldColor.rgb *
                    _BaseAlpha;


                float3 rimColor =
                    _RimColor.rgb *
                    fresnel *
                    _RimAlpha;


                float3 waveColor =
                    _WaveColor.rgb *
                    energyWave *
                    _WaveAlpha;


                float3 finalColor =
                    baseColor +
                    rimColor +
                    waveColor;


                finalColor *=
                    pulse;


                // HDR / BLOOM için
                finalColor *=
                    _EmissionStrength;


                // =====================================================
                // ALPHA
                // =====================================================

                float alpha =
                    _BaseAlpha;


                alpha +=
                    fresnel *
                    _RimAlpha;


                alpha +=
                    energyWave *
                    _WaveAlpha;


                alpha *=
                    pulse;


                alpha =
                    saturate(alpha);


                return half4(
                    finalColor,
                    alpha
                );
            }

            ENDHLSL
        }
    }

    FallBack Off
}