Shader "SoccerRunner/MagneticFieldRing"
{
    Properties
    {
        // =====================================================
        // COLORS
        // =====================================================

        [Header(Colors)]
        [HDR] _FieldColor ("Field Color", Color) = (0.05, 0.8, 1.5, 1)
        [HDR] _WaveColor ("Wave Color", Color) = (0.4, 1.2, 2.5, 1)
        [HDR] _ArcColor ("Arc Color", Color) = (0.9, 1.4, 2.8, 1)


        // =====================================================
        // TRANSPARENCY
        // =====================================================

        [Header(Transparency)]
        _BaseAlpha ("Base Alpha", Range(0,1)) = 0.15
        _WaveAlpha ("Wave Alpha", Range(0,1)) = 0.35
        _ArcAlpha ("Arc Alpha", Range(0,1)) = 0.22
        _OuterGlowAlpha ("Outer Glow Alpha", Range(0,1)) = 0.30


        // =====================================================
        // RING MAPPING
        // =====================================================

        [Header(Ring Mapping)]

        [Enum(XZ,0,XY,1,YZ,2)]
        _RingPlane ("Ring Plane", Float) = 0

        [Toggle]
        _UseRingMask ("Use Ring Mask", Float) = 0


        // =====================================================
        // RING SHAPE
        // =====================================================

        [Header(Ring Shape)]
        _InnerRadius ("Inner Radius", Float) = 0.75
        _OuterRadius ("Outer Radius", Float) = 1.00

        _EdgeSoftness ("Edge Softness", Range(0.001,0.2)) = 0.03


        // =====================================================
        // MAIN MAGNETIC WAVES
        // =====================================================

        [Header(Inward Magnetic Waves)]

        _WaveDensity ("Wave Density", Range(1,50)) = 16

        _WaveSpeed ("Wave Speed", Range(-10,10)) = 2.5

        _WaveThickness ("Wave Thickness", Range(0.01,1)) = 0.16

        _WaveIntensity ("Wave Intensity", Range(0,3)) = 1.0


        // =====================================================
        // SECONDARY WAVES
        // =====================================================

        [Header(Secondary Inward Waves)]

        _WaveDensity2 ("Secondary Wave Density", Range(1,50)) = 10

        _WaveSpeed2 ("Secondary Wave Speed", Range(-10,10)) = 1.2

        _WaveThickness2 ("Secondary Wave Thickness", Range(0.01,1)) = 0.22

        _WaveIntensity2 ("Secondary Wave Intensity", Range(0,3)) = 0.55


        // =====================================================
        // MAGNETIC ARCS
        // =====================================================

        [Header(Magnetic Arcs)]

        _ArcDensity ("Arc Density", Range(1,50)) = 8

        _ArcSpeed ("Arc Speed", Range(-10,10)) = 1.8

        _ArcThickness ("Arc Thickness", Range(0.01,1)) = 0.18

        _ArcIntensity ("Arc Intensity", Range(0,3)) = 0.7

        _ArcTwist ("Arc Twist", Range(-10,10)) = 2.0


        // =====================================================
        // DISTORTION
        // =====================================================

        [Header(Distortion)]

        _DistortionSpeed ("Distortion Speed", Range(0,10)) = 1.5

        _DistortionStrength ("Distortion Strength", Range(0,2)) = 0.18


        // =====================================================
        // PULSE
        // =====================================================

        [Header(Pulse)]

        _PulseSpeed ("Pulse Speed", Range(0,10)) = 2.0

        _PulseAmount ("Pulse Amount", Range(0,1)) = 0.07


        // =====================================================
        // OUTER GLOW
        // =====================================================

        [Header(Outer Glow)]

        _OuterGlowPower ("Outer Glow Power", Range(0.1,8)) = 2.0

        _OuterGlowIntensity ("Outer Glow Intensity", Range(0,3)) = 1.0


        // =====================================================
        // EMISSION
        // =====================================================

        [Header(Emission)]

        _EmissionStrength ("Emission Strength", Range(0,10)) = 2.0
    }


    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }


        Pass
        {
            Name "MagneticFieldRing"

            Tags
            {
                "LightMode" = "UniversalForward"
            }


            Blend SrcAlpha OneMinusSrcAlpha

            ZWrite Off
            ZTest LEqual
            Cull Off


            HLSLPROGRAM

            #pragma target 2.0

            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"


            #define TWO_PI 6.2831853


            // =================================================
            // INPUT
            // =================================================

            struct Attributes
            {
                float4 positionOS : POSITION;

                UNITY_VERTEX_INPUT_INSTANCE_ID
            };


            struct Varyings
            {
                float4 positionCS : SV_POSITION;

                float3 positionOS : TEXCOORD0;

                UNITY_VERTEX_OUTPUT_STEREO
            };


            // =================================================
            // MATERIAL PROPERTIES
            // =================================================

            CBUFFER_START(UnityPerMaterial)

                float4 _FieldColor;
                float4 _WaveColor;
                float4 _ArcColor;

                float _BaseAlpha;
                float _WaveAlpha;
                float _ArcAlpha;
                float _OuterGlowAlpha;

                float _RingPlane;
                float _UseRingMask;

                float _InnerRadius;
                float _OuterRadius;
                float _EdgeSoftness;

                float _WaveDensity;
                float _WaveSpeed;
                float _WaveThickness;
                float _WaveIntensity;

                float _WaveDensity2;
                float _WaveSpeed2;
                float _WaveThickness2;
                float _WaveIntensity2;

                float _ArcDensity;
                float _ArcSpeed;
                float _ArcThickness;
                float _ArcIntensity;
                float _ArcTwist;

                float _DistortionSpeed;
                float _DistortionStrength;

                float _PulseSpeed;
                float _PulseAmount;

                float _OuterGlowPower;
                float _OuterGlowIntensity;

                float _EmissionStrength;

            CBUFFER_END


            // =================================================
            // VERTEX
            // =================================================

            Varyings Vert(Attributes input)
            {
                Varyings output;

                UNITY_SETUP_INSTANCE_ID(input);

                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);


                output.positionOS =
                    input.positionOS.xyz;


                float3 positionWS =
                    TransformObjectToWorld(
                        input.positionOS.xyz
                    );


                output.positionCS =
                    TransformWorldToHClip(
                        positionWS
                    );


                return output;
            }


            // =================================================
            // FRAGMENT
            // =================================================

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y;


                // =============================================
                // RING PLANE SELECTION
                //
                // 0 = XZ
                // 1 = XY
                // 2 = YZ
                // =============================================

                float2 ringPos = input.positionOS.xz;

                if (_RingPlane > 0.5 &&
                    _RingPlane < 1.5)
                {
                    ringPos = input.positionOS.xy;
                }
                else if (_RingPlane >= 1.5)
                {
                    ringPos = input.positionOS.yz;
                }


                // =============================================
                // POLAR COORDINATES
                // =============================================

                float radius = length(ringPos);

                float angle =
                    atan2(
                        ringPos.y,
                        ringPos.x
                    );

                float angle01 =
                    angle / TWO_PI + 0.5;


                // =============================================
                // SAFE RADIUS RANGE
                // =============================================

                float innerRadius =
                    min(_InnerRadius, _OuterRadius);

                float outerRadius =
                    max(_InnerRadius, _OuterRadius);

                float ringWidth =
                    max(
                        outerRadius - innerRadius,
                        0.0001
                    );


                float radial01 =
                    saturate(
                        (radius - innerRadius)
                        / ringWidth
                    );


                // =============================================
                // OPTIONAL RING MASK
                //
                // ÖNEMLİ DÜZELTME:
                //
                // Önceki shader her zaman maskeleme yapıyordu.
                // Mesh bu radius aralığında değilse
                // tamamen görünmez oluyordu.
                //
                // Artık varsayılan mask = OFF.
                // =============================================

                float softness =
                    min(
                        max(_EdgeSoftness, 0.0001),
                        ringWidth * 0.45
                    );


                float innerMask =
                    smoothstep(
                        innerRadius,
                        innerRadius + softness,
                        radius
                    );


                float outerMask =
                    1.0 -
                    smoothstep(
                        outerRadius - softness,
                        outerRadius,
                        radius
                    );


                float ringMask =
                    saturate(
                        innerMask * outerMask
                    );


                float maskFactor =
                    lerp(
                        1.0,
                        ringMask,
                        saturate(_UseRingMask)
                    );


                // =============================================
                // PROCEDURAL DISTORTION
                // =============================================

                float distortionA =
                    sin(
                        angle * 3.0 +
                        time * _DistortionSpeed
                    );


                float distortionB =
                    cos(
                        radius * 12.0 -
                        time * _DistortionSpeed * 0.73
                    );


                float distortion =
                    (
                        distortionA +
                        distortionB
                    )
                    * 0.5
                    * _DistortionStrength;


                // =============================================
                // PRIMARY INWARD WAVE
                //
                // Radius üzerinden hesaplıyoruz.
                //
                // Pozitif Wave Speed ile
                // dalga dıştan içe ilerler.
                //
                // Mesh radius aralığı dışında olsa bile
                // hesap devam eder.
                // =============================================

                float radialDistance =
                    radius - innerRadius;


                float wavePhase =
                    (
                        radialDistance * _WaveDensity +
                        time * _WaveSpeed
                    )
                    * TWO_PI;


                wavePhase += distortion;


                float waveRaw =
                    sin(wavePhase);


                float wave =
                    1.0 -
                    smoothstep(
                        0.0,
                        max(_WaveThickness, 0.001),
                        abs(waveRaw)
                    );


                wave *=
                    _WaveIntensity;


                // =============================================
                // SECONDARY INWARD WAVE
                // =============================================

                float wavePhase2 =
                    (
                        radialDistance * _WaveDensity2 +
                        time * _WaveSpeed2
                    )
                    * TWO_PI;


                wavePhase2 -=
                    distortion * 1.35;


                float waveRaw2 =
                    sin(wavePhase2);


                float wave2 =
                    1.0 -
                    smoothstep(
                        0.0,
                        max(_WaveThickness2, 0.001),
                        abs(waveRaw2)
                    );


                wave2 *=
                    _WaveIntensity2;


                // =============================================
                // COMBINE WAVES
                // =============================================

                float inwardWaves =
                    saturate(
                        wave + wave2
                    );


                // =============================================
                // MAGNETIC ARCS
                //
                // Halkanın çevresinde dolaşan
                // ek manyetik interferans çizgileri.
                // =============================================

                float arcPhase =
                    (
                        angle01 * _ArcDensity +
                        time * _ArcSpeed +
                        radialDistance * _ArcTwist
                    )
                    * TWO_PI;


                arcPhase +=
                    distortion * 0.75;


                float arcRaw =
                    sin(arcPhase);


                float arc =
                    1.0 -
                    smoothstep(
                        0.0,
                        max(_ArcThickness, 0.001),
                        abs(arcRaw)
                    );


                arc *=
                    _ArcIntensity;


                // =============================================
                // OUTER GLOW
                // =============================================

                float outerGlow =
                    pow(
                        radial01,
                        _OuterGlowPower
                    );


                outerGlow *=
                    _OuterGlowIntensity;


                // =============================================
                // GLOBAL PULSE
                // =============================================

                float pulse =
                    1.0 +
                    sin(
                        time * _PulseSpeed
                    )
                    * _PulseAmount;


                // =============================================
                // FINAL COLOR
                // =============================================

                float3 baseColor =
                    _FieldColor.rgb * 0.35;


                float3 waveColor =
                    _WaveColor.rgb *
                    inwardWaves *
                    _WaveAlpha;


                float3 arcColor =
                    _ArcColor.rgb *
                    arc *
                    _ArcAlpha;


                float3 glowColor =
                    _WaveColor.rgb *
                    outerGlow *
                    _OuterGlowAlpha;


                float3 finalColor =
                    baseColor +
                    waveColor +
                    arcColor +
                    glowColor;


                finalColor *= pulse;

                finalColor *= _EmissionStrength;


                // =============================================
                // FINAL ALPHA
                // =============================================

                float alpha =
                    _BaseAlpha +
                    inwardWaves * _WaveAlpha +
                    arc * _ArcAlpha +
                    outerGlow * _OuterGlowAlpha;


                alpha *= pulse;

                // Yeni opsiyonel maske.
                alpha *= maskFactor;


                alpha = saturate(alpha);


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