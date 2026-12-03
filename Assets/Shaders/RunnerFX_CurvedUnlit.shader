Shader "SoccerRunner/CurvedUnlitFX"
{
    Properties
    {
        _GlowDepthPush("Glow Depth Push", Float) = 0
        // ================================================================
        // BASE
        // ================================================================

        [MainTexture]
        _BaseMap("Texture", 2D) = "white" {}

        [MainColor]
        _BaseColor("Color", Color) = (1,1,1,1)


        // ================================================================
        // OPTIONAL MATERIAL LIGHTING
        //
        // OFF = Shader eski Unlit haliyle çalışır.
        // ON  = Metallic / Roughness / Specular vb. aktif olur.
        // ================================================================

        [Toggle]
        _UseLighting("Use Material Lighting", Float) = 0

        [Range(0,1)]
        _Metallic("Metallic", Float) = 0

        [Range(0,1)]
        _Roughness("Roughness", Float) = 0.5

        [Range(0,2)]
        _SpecularStrength("Specular Strength", Float) = 1

        [Range(0,2)]
        _LightingStrength("Lighting Strength", Float) = 1

        [Range(0,2)]
        _AmbientStrength("Ambient Strength", Float) = 1


        // ================================================================
        // EMISSION
        // ================================================================

        [HDR]
        _EmissionColor("Emission Color", Color) = (0,0,0,0)

        [Range(0,10)]
        _EmissionStrength("Emission Strength", Float) = 0


        // ================================================================
        // TRANSPARENCY / RENDERING
        // ================================================================

        [Enum(UnityEngine.Rendering.BlendMode)]
        _SrcBlend("Source Blend", Float) = 5

        [Enum(UnityEngine.Rendering.BlendMode)]
        _DstBlend("Destination Blend", Float) = 10

        [Toggle]
        _ZWrite("Z Write", Float) = 0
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
            Name "RunnerFX"

            Tags
            {
                "LightMode" = "UniversalForward"
            }


            Blend [_SrcBlend] [_DstBlend]

            ZWrite [_ZWrite]

            ZTest LEqual

            Cull Off


            HLSLPROGRAM


            // ============================================================
            // SHADER SETTINGS
            // ============================================================

            #pragma target 2.0

            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile_instancing

            // Unity / URP Fog
            #pragma multi_compile_fog


            // ============================================================
            // URP INCLUDES
            // ============================================================

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"


            // ============================================================
            // INPUT
            // ============================================================

            struct Attributes
            {
                float4 positionOS : POSITION;

                float3 normalOS : NORMAL;

                float2 uv : TEXCOORD0;

                half4 color : COLOR;

                UNITY_VERTEX_INPUT_INSTANCE_ID
            };


            // ============================================================
            // VERTEX -> FRAGMENT
            // ============================================================

            struct Varyings
            {
                float4 positionCS : SV_POSITION;

                float2 uv : TEXCOORD0;

                half4 color : COLOR;

                half fogFactor : TEXCOORD1;

                float3 positionWS : TEXCOORD2;

                half3 normalWS : TEXCOORD3;

                UNITY_VERTEX_OUTPUT_STEREO
            };


            // ============================================================
            // TEXTURES
            // ============================================================

            TEXTURE2D(_BaseMap);

            SAMPLER(sampler_BaseMap);


            // ============================================================
            // MATERIAL PROPERTIES
            // ============================================================

            CBUFFER_START(UnityPerMaterial)
                
                float _GlowDepthPush;
                
                float4 _BaseMap_ST;

                half4 _BaseColor;


                // --------------------------------------------------------
                // MATERIAL LIGHTING
                // --------------------------------------------------------

                half _UseLighting;

                half _Metallic;

                half _Roughness;

                half _SpecularStrength;

                half _LightingStrength;

                half _AmbientStrength;


                // --------------------------------------------------------
                // EMISSION
                // --------------------------------------------------------

                half4 _EmissionColor;

                half _EmissionStrength;

            CBUFFER_END


            // ============================================================
            // GLOBAL CURVED WORLD VALUES
            //
            // Bunlar material property DEĞİL.
            // Mevcut sistemde olduğu gibi global olarak geliyorlar.
            // ============================================================

            float _SideWayStrenght;

            float _BackWardsStrenght;


            // ============================================================
            // VERTEX SHADER
            // ============================================================

            Varyings Vert(Attributes input)
            {
                Varyings output;


                UNITY_SETUP_INSTANCE_ID(input);

                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);


                // --------------------------------------------------------
                // OBJECT -> WORLD
                // --------------------------------------------------------

                float3 positionWS =
                    TransformObjectToWorld(
                        input.positionOS.xyz
                    );


                // --------------------------------------------------------
                // CURVED WORLD
                //
                // SENİN ORİJİNAL HESABIN.
                // DEĞİŞTİRİLMEDİ.
                // --------------------------------------------------------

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


                // --------------------------------------------------------
                // FINAL WORLD POSITION
                // --------------------------------------------------------

                output.positionWS =
                    positionWS;


                // --------------------------------------------------------
                // FINAL CLIP POSITION
                // --------------------------------------------------------

                output.positionCS =
                    TransformWorldToHClip(
                        positionWS
                    );


                // --------------------------------------------------------
                // NORMAL
                //
                // Sadece Material Lighting açık olduğunda kullanılıyor.
                // --------------------------------------------------------

                output.normalWS =
                    TransformObjectToWorldNormal(
                        input.normalOS
                    );


                // --------------------------------------------------------
                // UV
                // --------------------------------------------------------

                output.uv =
                    TRANSFORM_TEX(
                        input.uv,
                        _BaseMap
                    );


                // --------------------------------------------------------
                // VERTEX COLOR
                // --------------------------------------------------------

                output.color =
                    input.color *
                    _BaseColor;


                // --------------------------------------------------------
                // FOG
                //
                // Curve uygulanmış son pozisyondan hesaplanıyor.
                // ORİJİNAL DAVRANIŞ KORUNDU.
                // --------------------------------------------------------

                output.fogFactor =
                    ComputeFogFactor(
                        output.positionCS.z
                    );

                
                if (_GlowDepthPush > 0.0)
                {
                    float3 depthPositionVS = TransformWorldToView(positionWS);
                    depthPositionVS.z -= _GlowDepthPush;

                    float4 depthPositionCS = mul(UNITY_MATRIX_P, float4(depthPositionVS, 1.0));
                    output.positionCS.z = depthPositionCS.z * (output.positionCS.w / depthPositionCS.w);
                }
                return output;
            }


            // ============================================================
            // FRAGMENT SHADER
            // ============================================================

            half4 Frag(
                Varyings input
            ) : SV_Target
            {

                // --------------------------------------------------------
                // BASE TEXTURE
                // --------------------------------------------------------

                half4 tex =
                    SAMPLE_TEXTURE2D(
                        _BaseMap,
                        sampler_BaseMap,
                        input.uv
                    );


                // --------------------------------------------------------
                // BASE COLOR
                // --------------------------------------------------------

                half4 result =
                    tex *
                    input.color;


                // --------------------------------------------------------
                // ALPHA CLIP
                //
                // SENİN ORİJİNAL DEĞERİN.
                // --------------------------------------------------------

                clip(
                    result.a -
                    0.002h
                );


                // ========================================================
                // OPTIONAL MATERIAL LIGHTING
                // ========================================================

                if (_UseLighting > 0.5h)
                {
                    // ----------------------------------------------------
                    // NORMAL
                    // ----------------------------------------------------

                    half3 normalWS =
                        normalize(
                            input.normalWS
                        );


                    // ----------------------------------------------------
                    // VIEW DIRECTION
                    // ----------------------------------------------------

                    half3 viewDirectionWS =
                        normalize(
                            _WorldSpaceCameraPos.xyz -
                            input.positionWS
                        );


                    // ----------------------------------------------------
                    // MAIN URP LIGHT
                    // ----------------------------------------------------

                    Light mainLight =
                        GetMainLight();


                    half3 lightDirectionWS =
                        normalize(
                            mainLight.direction
                        );


                    // ----------------------------------------------------
                    // N DOT L
                    // ----------------------------------------------------

                    half NdotL =
                        saturate(
                            dot(
                                normalWS,
                                lightDirectionWS
                            )
                        );


                    // ----------------------------------------------------
                    // LIGHT COLOR
                    // ----------------------------------------------------

                    half3 directLightColor =
                        mainLight.color *
                        mainLight.distanceAttenuation *
                        mainLight.shadowAttenuation;


                    // ----------------------------------------------------
                    // MATERIAL VALUES
                    // ----------------------------------------------------

                    half metallic =
                        saturate(
                            _Metallic
                        );


                    half roughness =
                        saturate(
                            _Roughness
                        );


                    half smoothness =
                        1.0h -
                        roughness;


                    // ----------------------------------------------------
                    // BASE SURFACE COLOR
                    // ----------------------------------------------------

                    half3 baseColor =
                        result.rgb;


                    // ====================================================
                    // DIFFUSE
                    // ====================================================

                    // Metal yüzeylerde diffuse ışık azalır.
                    half3 diffuseColor =
                        baseColor *
                        (
                            1.0h -
                            metallic
                        );


                    // ----------------------------------------------------
                    // AMBIENT / ENVIRONMENT LIGHT
                    // ----------------------------------------------------

                    half3 ambientLight =
                        SampleSH(
                            normalWS
                        );


                    ambientLight *=
                        _AmbientStrength;


                    // ----------------------------------------------------
                    // DIRECT DIFFUSE
                    // ----------------------------------------------------

                    half3 directDiffuse =
                        diffuseColor *
                        directLightColor *
                        NdotL;


                    // ----------------------------------------------------
                    // AMBIENT DIFFUSE
                    // ----------------------------------------------------

                    half3 ambientDiffuse =
                        diffuseColor *
                        ambientLight;


                    // ====================================================
                    // SPECULAR
                    // ====================================================

                    half3 halfDirectionWS =
                        normalize(
                            lightDirectionWS +
                            viewDirectionWS
                        );


                    half NdotH =
                        saturate(
                            dot(
                                normalWS,
                                halfDirectionWS
                            )
                        );


                    // Roughness yükseldikçe highlight yayılır.
                    // Roughness azaldıkça highlight keskinleşir.
                    half specularPower =
                        lerp(
                            256.0h,
                            4.0h,
                            roughness
                        );


                    half specularTerm =
                        pow(
                            NdotH,
                            specularPower
                        );


                    specularTerm *=
                        NdotL;


                    specularTerm *=
                        _SpecularStrength;


                    // ----------------------------------------------------
                    // METALLIC SPECULAR COLOR
                    //
                    // Dielectric için yaklaşık %4 reflection.
                    // Metal için kendi rengini kullanır.
                    // ----------------------------------------------------

                    half3 dielectricSpecular =
                        half3(
                            0.04h,
                            0.04h,
                            0.04h
                        );


                    half3 specularColor =
                        lerp(
                            dielectricSpecular,
                            baseColor,
                            metallic
                        );


                    half3 specularLighting =
                        specularColor *
                        directLightColor *
                        specularTerm;


                    // ====================================================
                    // FINAL LIT COLOR
                    // ====================================================

                    half3 litColor =
                        ambientDiffuse +
                        directDiffuse +
                        specularLighting;


                    // ----------------------------------------------------
                    // LIGHTING STRENGTH
                    //
                    // 0 = eski Unlit görünüm
                    // 1 = tamamen Lit görünüm
                    // >1 = biraz daha güçlü lighting
                    // ----------------------------------------------------

                    if (_LightingStrength <= 1.0h)
                    {
                        result.rgb =
                            lerp(
                                baseColor,
                                litColor,
                                saturate(
                                    _LightingStrength
                                )
                            );
                    }
                    else
                    {
                        result.rgb =
                            litColor *
                            _LightingStrength;
                    }
                }


                // ========================================================
                // EMISSION
                //
                // Lighting açık veya kapalı fark etmez.
                // Strength = 0 ise hiçbir şeyi değiştirmez.
                // ========================================================

                result.rgb +=
                    _EmissionColor.rgb *
                    _EmissionStrength;


                // ========================================================
                // UNITY FOG
                //
                // ORİJİNAL DAVRANIŞ.
                // ========================================================

                result.rgb =
                    MixFog(
                        result.rgb,
                        input.fogFactor
                    );


                // --------------------------------------------------------
                // Alpha değiştirilmez.
                // --------------------------------------------------------

                return result;
            }


            ENDHLSL
        }
    }


    FallBack Off
}