Shader "SoccerRunner/LED_CurvedAnimatedV2"
{
     
    Properties
    {
        [Header(Content)]
        [MainTexture]
        [NoScaleOffset]
        _BaseMap("LED Frame", 2D) = "white" {}

        [MainColor]
        _Tint("Tint", Color) = (1,1,1,1)

        _BackgroundColor("Background Color", Color) = (0,0,0,1)


        [Header(LED Look)]
        _Brightness("Brightness", Range(0,2)) = 1
        _EmissionStrength("Emission / Bloom Strength", Range(0,2)) = 0.35
        _ScanlineStrength("Scanline Strength", Range(0,0.25)) = 0.03
        _ScanlineDensity("Scanline Density", Range(10,600)) = 180
    }


    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }


        Pass
        {
            Name "LED"

            Tags
            {
                "LightMode" = "UniversalForward"
            }

            ZWrite On
            ZTest LEqual
            Cull Off


            HLSLPROGRAM

            #pragma target 2.0

            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile_instancing
            #pragma multi_compile_fog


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


            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);


            CBUFFER_START(UnityPerMaterial)

                half4 _Tint;
                half4 _BackgroundColor;

                float _Brightness;
                float _EmissionStrength;

                float _ScanlineStrength;
                float _ScanlineDensity;

            CBUFFER_END


            // Soccer Runner'ın mevcut world curve sistemi.
            // İsimleri değiştirme.
            float _SideWayStrenght;
            float _BackWardsStrenght;


            // =========================================================
            // VERTEX
            // =========================================================

            Varyings Vert(Attributes input)
            {
                Varyings output;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);


                float3 positionWS =
                    TransformObjectToWorld(
                        input.positionOS.xyz
                    );


                // -----------------------------------------------------
                // WORLD CURVE
                // -----------------------------------------------------

                float distanceFromCamera =
                    positionWS.z -
                    _WorldSpaceCameraPos.z;


                float curveAmount =
                    distanceFromCamera *
                    distanceFromCamera;


                positionWS.x +=
                    curveAmount *
                    _SideWayStrenght;


                positionWS.y +=
                    curveAmount *
                    _BackWardsStrenght;


                output.positionCS =
                    TransformWorldToHClip(
                        positionWS
                    );


                // Texture'ın TAMAMI kullanılır.
                // Sprite sheet / frame kesme yok.
                output.uv =
                    input.uv;


                output.fogFactor =
                    ComputeFogFactor(
                        output.positionCS.z
                    );


                return output;
            }


            // =========================================================
            // FRAGMENT
            // =========================================================

            half4 Frag(Varyings input) : SV_Target
            {
                // -----------------------------------------------------
                // TEXTURE
                // -----------------------------------------------------

                half4 tex =
                    SAMPLE_TEXTURE2D(
                        _BaseMap,
                        sampler_BaseMap,
                        input.uv
                    );


                // -----------------------------------------------------
                // ALPHA / BACKGROUND
                // -----------------------------------------------------

                half3 content =
                    lerp(
                        _BackgroundColor.rgb,
                        tex.rgb,
                        tex.a
                    );


                // -----------------------------------------------------
                // TINT
                // -----------------------------------------------------

                content *=
                    _Tint.rgb;


                // -----------------------------------------------------
                // SAFE BRIGHTNESS
                // -----------------------------------------------------

                float safeBrightness =
                    clamp(
                        _Brightness,
                        0.0,
                        2.0
                    );


                content *=
                    safeBrightness;


                // -----------------------------------------------------
                // SCANLINES
                // -----------------------------------------------------

                float scanWave =
                    sin(
                        input.uv.y *
                        _ScanlineDensity *
                        6.2831853
                    );


                float safeScanline =
                    clamp(
                        _ScanlineStrength,
                        0.0,
                        0.25
                    );


                float scan =
                    1.0 -
                    (
                        (
                            scanWave *
                            0.5 +
                            0.5
                        )
                        *
                        safeScanline
                    );


                content *=
                    scan;


                // -----------------------------------------------------
                // CONTROLLED EMISSION
                //
                // Eski shader:
                //
                // content * emission
                //
                // yaparak görüntüyü aşırı patlatabiliyordu.
                //
                // Burada maximum HDR artışı kontrollü.
                // -----------------------------------------------------

                float safeEmission =
                    clamp(
                        _EmissionStrength,
                        0.0,
                        2.0
                    );


                half3 finalColor =
                    content +
                    (
                        content *
                        safeEmission *
                        0.35
                    );


                // -----------------------------------------------------
                // FOG
                // -----------------------------------------------------

                finalColor =
                    MixFog(
                        finalColor,
                        input.fogFactor
                    );


                return half4(
                    finalColor,
                    1.0h
                );
            }

            ENDHLSL
        }
    }


    FallBack Off
}