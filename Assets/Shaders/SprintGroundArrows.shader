
Shader "SoccerRunner/SprintGroundArrows"
{
    Properties
    {
        [Header(Arrow Appearance)]
        [HDR] _ArrowColor("Arrow Color", Color) = (1,1,1,1)

        [Range(0,1)]
        _Opacity("Overall Opacity", Float) = 0.55

        [Range(1,12)]
        _ArrowCount("Arrow Count", Float) = 4

        [Range(0.02,0.35)]
        _ArrowThickness("Arrow Thickness", Float) = 0.12

        [Range(0.1,0.65)]
        _ArrowSlope("Arrow V Shape Depth", Float) = 0.38

        [Range(0.001,0.1)]
        _EdgeSoftness("Edge Softness", Float) = 0.025

        [Header(Arrow Animation)]
        _ScrollSpeed("Forward Flow Speed", Range(0,8)) = 2

        [Header(Moving Glow)]
        [Range(0,3)]
        _GlowStrength("Glow Strength", Float) = 1.2

        [Range(0.02,0.5)]
        _GlowWidth("Glow Sweep Width", Float) = 0.2

        _GlowSpeed("Glow Sweep Speed", Range(0,8)) = 1.5

        [Range(1,8)]
        _GlowRepeat("Glow Sweep Repeat", Float) = 2

        [Header(Distance Fade)]
        [Range(0,0.5)]
        _StartFade("Near Fade", Float) = 0.1

        [Range(0,0.8)]
        _EndFade("Far Fade", Float) = 0.45

        [Header(Rendering)]
        [Toggle]
        _UseFog("Use Scene Fog", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "SprintGroundArrows"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;

                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;

                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)

                half4 _ArrowColor;
                half _Opacity;

                half _ArrowCount;
                half _ArrowThickness;
                half _ArrowSlope;
                half _EdgeSoftness;

                half _ScrollSpeed;

                half _GlowStrength;
                half _GlowWidth;
                half _GlowSpeed;
                half _GlowRepeat;

                half _StartFade;
                half _EndFade;

                half _UseFog;

            CBUFFER_END

            // ===================================================
            // GLOBAL CURVED WORLD
            //
            // Exact same global names and calculation as
            // SoccerRunner/CurvedUnlitFX
            // ===================================================

            float _SideWayStrenght;
            float _BackWardsStrenght;

            // ===================================================
            // VERTEX
            // ===================================================

            Varyings Vert(Attributes input)
            {
                Varyings output;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS =
                    TransformObjectToWorld(input.positionOS.xyz);

                // ORIGINAL CURVED WORLD CALCULATION

                float distanceFromCamera =
                    positionWS.z - _WorldSpaceCameraPos.z;

                float curveAmount =
                    distanceFromCamera * distanceFromCamera;

                positionWS.x +=
                    curveAmount * _SideWayStrenght;

                positionWS.y +=
                    curveAmount * _BackWardsStrenght;

                output.positionCS =
                    TransformWorldToHClip(positionWS);

                output.uv = input.uv;

                output.fogFactor =
                    ComputeFogFactor(output.positionCS.z);

                return output;
            }

            // ===================================================
            // FRAGMENT
            // ===================================================

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;

                float time = _Time.y;

                // -----------------------------------------------
                // 1. ANIMATED ARROW PHASE
                // -----------------------------------------------

                // Negative time offset causes the arrow patterns
                // to travel toward positive UV.y.

                float patternPosition =
                    uv.y * _ArrowCount -
                    time * _ScrollSpeed;

                float phase = frac(patternPosition);

                // -----------------------------------------------
                // 2. PROCEDURAL CHEVRON SHAPE
                // -----------------------------------------------

                // Horizontal distance from the center.
                // 0 at center, 1 at both sides.

                float horizontalDistance =
                    abs(uv.x * 2.0 - 1.0);

                // Center of the V is farther forward.
                // Both ends are positioned behind it.

                float arrowCenter =
                    0.25 +
                    _ArrowSlope * (1.0 - horizontalDistance);

                // Shortest phase distance to the arrow center.
                // Wraps cleanly when the arrow moves across
                // the repeating pattern boundary.

                float phaseDistance =
                    abs(phase - arrowCenter);

                phaseDistance =
                    min(phaseDistance, 1.0 - phaseDistance);

                // Soft-edged arrow band.

                float halfThickness =
                    _ArrowThickness * 0.5;

                float arrowMask =
                    1.0 -
                    smoothstep(
                        halfThickness,
                        halfThickness + _EdgeSoftness,
                        phaseDistance
                    );

                // -----------------------------------------------
                // 3. GLOW SWEEP
                // -----------------------------------------------

                // A separate light sweep travels from
                // near to far across the entire plane.

                float glowPhase =
                    frac(
                        uv.y * _GlowRepeat -
                        time * _GlowSpeed
                    );

                float glowDistance =
                    abs(glowPhase - 0.5);

                float glowMask =
                    1.0 -
                    smoothstep(
                        0.0,
                        max(_GlowWidth, 0.001),
                        glowDistance
                    );

                // Brighter arrow segments when the sweep passes.

                float glowIntensity =
                    glowMask * _GlowStrength;

                // -----------------------------------------------
                // 4. DISTANCE FADE
                // -----------------------------------------------

                // Near edge fades in.

                float nearFade =
                    smoothstep(
                        0.0,
                        max(_StartFade, 0.001),
                        uv.y
                    );

                // Far edge fades out.

                float farFade =
                    1.0 -
                    smoothstep(
                        1.0 - _EndFade,
                        1.0,
                        uv.y
                    );

                float distanceFade =
                    nearFade * farFade;

                // -----------------------------------------------
                // 5. FINAL ALPHA
                // -----------------------------------------------

                float finalAlpha =
                    arrowMask *
                    distanceFade *
                    _Opacity *
                    _ArrowColor.a;

                // The glow also makes illuminated parts
                // slightly more opaque.

                finalAlpha *=
                    1.0 + glowIntensity * 0.5;

                finalAlpha = saturate(finalAlpha);

                // -----------------------------------------------
                // 6. FINAL COLOR
                // -----------------------------------------------

                half3 finalColor =
                    _ArrowColor.rgb *
                    (1.0 + glowIntensity);

                // Optional Unity scene fog.

                if (_UseFog > 0.5)
                {
                    finalColor =
                        MixFog(finalColor, input.fogFactor);
                }

                return half4(finalColor, finalAlpha);
            }

            ENDHLSL
        }
    }

    FallBack Off
}
