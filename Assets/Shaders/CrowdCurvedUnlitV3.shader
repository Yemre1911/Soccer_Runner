Shader "SoccerRunner/CrowdCurvedUnlitV3"
{
    Properties
    {
        [MainTexture] _BaseMap("Crowd Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)

        [Header(Transparency)]
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.10

        [Header(Crowd Movement)]
        _BobAmount("Bob Amount", Range(0,0.5)) = 0.04
        _BobSpeedMin("Bob Speed Min", Range(0,10)) = 1.4
        _BobSpeedMax("Bob Speed Max", Range(0,10)) = 2.4

        [Header(Billboard)]
        _BillboardStrength("Face Camera", Range(0,1)) = 1

        [Header(Curved World)]
        _CurveStrength("Curve Strength", Range(0,1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Crowd"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM

            #pragma target 2.0

            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile_instancing

            // FOG
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;

                float2 uv : TEXCOORD0;

                // Unity Mesh.uv2
                // spectator center X / Y
                float2 crowdCenterXY : TEXCOORD1;

                // Unity Mesh.uv3
                // x = spectator center Z
                // y = random seed
                float2 crowdCenterZSeed : TEXCOORD2;

                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;

                // FOG
                half fogFactor : TEXCOORD1;

                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)

                float4 _BaseMap_ST;
                half4 _BaseColor;

                float _Cutoff;

                float _BobAmount;
                float _BobSpeedMin;
                float _BobSpeedMax;

                float _BillboardStrength;
                float _CurveStrength;

            CBUFFER_END

            float _SideWayStrenght;
            float _BackWardsStrenght;

            float Hash01(float n)
            {
                return frac(
                    sin(n * 91.3458 + 17.123)
                    * 47453.5453
                );
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                // ---------------------------------------------------------
                // SPECTATOR CENTER
                // ---------------------------------------------------------

                float3 centerOS = float3(
                    input.crowdCenterXY.x,
                    input.crowdCenterXY.y,
                    input.crowdCenterZSeed.x
                );

                float seed =
                    input.crowdCenterZSeed.y;

                float3 vertexWS =
                    TransformObjectToWorld(
                        input.positionOS.xyz
                    );

                float3 centerWS =
                    TransformObjectToWorld(
                        centerOS
                    );

                float3 offsetWS =
                    vertexWS - centerWS;

                // ---------------------------------------------------------
                // CURVED WORLD
                // ---------------------------------------------------------

                float distanceFromCamera =
                    centerWS.z -
                    _WorldSpaceCameraPos.z;

                float curveAmount =
                    distanceFromCamera *
                    distanceFromCamera;

                float3 curvedCenterWS =
                    centerWS;

                curvedCenterWS.x +=
                    curveAmount *
                    _SideWayStrenght *
                    _CurveStrength;

                curvedCenterWS.y +=
                    curveAmount *
                    _BackWardsStrenght *
                    _CurveStrength;

                // ---------------------------------------------------------
                // RANDOM BOB
                // ---------------------------------------------------------

                float speedRandom =
                    Hash01(seed + 0.371);

                float speed =
                    lerp(
                        _BobSpeedMin,
                        _BobSpeedMax,
                        speedRandom
                    );

                float phase =
                    seed *
                    6.28318530718;

                curvedCenterWS.y +=
                    sin(
                        _Time.y *
                        speed +
                        phase
                    )
                    *
                    _BobAmount;

                // ---------------------------------------------------------
                // BILLBOARD
                // ---------------------------------------------------------

                float3 finalOffsetWS =
                    offsetWS;

                if (_BillboardStrength > 0.0001)
                {
                    float3 worldUp =
                        float3(0,1,0);

                    float3 currentNormal =
                        TransformObjectToWorldNormal(
                            input.normalOS
                        );

                    currentNormal.y = 0;

                    float3 desiredNormal =
                        _WorldSpaceCameraPos.xyz -
                        curvedCenterWS;

                    desiredNormal.y = 0;

                    float currentLenSq =
                        dot(
                            currentNormal,
                            currentNormal
                        );

                    float desiredLenSq =
                        dot(
                            desiredNormal,
                            desiredNormal
                        );

                    if (
                        currentLenSq > 0.000001 &&
                        desiredLenSq > 0.000001
                    )
                    {
                        currentNormal *=
                            rsqrt(currentLenSq);

                        desiredNormal *=
                            rsqrt(desiredLenSq);

                        float cosA =
                            clamp(
                                dot(
                                    currentNormal,
                                    desiredNormal
                                ),
                                -1.0,
                                1.0
                            );

                        float sinA =
                            dot(
                                worldUp,
                                cross(
                                    currentNormal,
                                    desiredNormal
                                )
                            );

                        float3 rotatedOffset =
                            offsetWS * cosA
                            +
                            cross(
                                worldUp,
                                offsetWS
                            ) * sinA
                            +
                            worldUp *
                            dot(
                                worldUp,
                                offsetWS
                            ) *
                            (1.0 - cosA);

                        finalOffsetWS =
                            lerp(
                                offsetWS,
                                rotatedOffset,
                                saturate(
                                    _BillboardStrength
                                )
                            );
                    }
                }

                // ---------------------------------------------------------
                // FINAL POSITION
                // ---------------------------------------------------------

                float3 finalWS =
                    curvedCenterWS +
                    finalOffsetWS;

                output.positionCS =
                    TransformWorldToHClip(
                        finalWS
                    );

                output.uv =
                    TRANSFORM_TEX(
                        input.uv,
                        _BaseMap
                    );

                // ---------------------------------------------------------
                // FOG
                //
                // ÖNEMLİ:
                // Curve uygulanmış FINAL pozisyon üzerinden hesaplıyoruz.
                // ---------------------------------------------------------

                output.fogFactor =
                    ComputeFogFactor(
                        output.positionCS.z
                    );

                return output;
            }

            half4 Frag(
                Varyings input
            ) : SV_Target
            {
                half4 tex =
                    SAMPLE_TEXTURE2D(
                        _BaseMap,
                        sampler_BaseMap,
                        input.uv
                    );

                half4 result =
                    tex *
                    _BaseColor;

                clip(
                    result.a -
                    _Cutoff
                );

                // FOG
                result.rgb =
                    MixFog(
                        result.rgb,
                        input.fogFactor
                    );

                return half4(
                    result.rgb,
                    1.0h
                );
            }

            ENDHLSL
        }
    }

    FallBack Off
}