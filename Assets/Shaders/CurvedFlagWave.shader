Shader "SoccerRunner/CurvedFlagWave"
{
    Properties
    {
        [Header(Base Texture)]
        [MainTexture] _BaseMap("Flag Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        [Toggle] _UseVertexColor("Use Mesh Vertex Colors", Float) = 0

        [Header(Flag Wave)]
        _WaveAmplitude("Main Wave Amplitude", Range(0, 0.5)) = 0.12
        _WaveFrequency("Main Wave Frequency", Range(0, 20)) = 6
        _WaveSpeed("Main Wave Speed", Range(0, 12)) = 2.5
        _SecondaryAmplitude("Secondary Wave Amplitude", Range(0, 0.25)) = 0.03
        _SecondaryFrequency("Secondary Wave Frequency", Range(0, 30)) = 11
        _SecondarySpeed("Secondary Wave Speed", Range(0, 15)) = 3.8
        _VerticalFlutter("Vertical Flutter", Range(0, 0.2)) = 0.015
        _WindBend("Constant Wind Bend", Range(-0.5, 0.5)) = 0.02
        _PhaseOffset("Manual Phase Offset", Range(0, 6.28318)) = 0
        [Toggle] _RandomPhase("Different Phase Per Object", Float) = 1

        [Header(Mesh Setup)]
        _FlagWidth("Local Mesh Width on X", Float) = 1.2
        [Toggle] _ReverseFixedEdge("Reverse Fixed Edge U", Float) = 0
        [Toggle] _FollowWaveNormals("Normals Follow Fabric Waves", Float) = 1
        _FoldShading("Extra Fold Shading", Range(0, 0.5)) = 0.10

        [Header(Optional Material Lighting)]
        [Toggle] _UseLighting("Use Material Lighting", Float) = 1
        _Metallic("Metallic", Range(0, 1)) = 0
        _Roughness("Roughness", Range(0, 1)) = 0.8
        _SpecularStrength("Specular Strength", Range(0, 2)) = 0.25
        _LightingStrength("Lighting Strength", Range(0, 2)) = 0.8
        _AmbientStrength("Ambient Strength", Range(0, 2)) = 1

        [Header(Optional Normal Map)]
        [Toggle(_FLAG_NORMALMAP)] _UseNormalMap("Use Normal Map", Float) = 0
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _NormalStrength("Normal Strength", Range(0, 2)) = 1

        [Header(Emission)]
        [HDR] _EmissionColor("Emission Color", Color) = (0,0,0,0)
        _EmissionStrength("Emission Strength", Range(0, 10)) = 0

        [Header(Cutout Optional)]
        [Toggle] _AlphaClip("Use Alpha Cutout", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5

        [Header(Curved World)]
        [Toggle] _UseCurvedWorld("Use Curved World", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "CurvedFlagForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            ZTest LEqual
            Blend One Zero

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _FLAG_NORMALMAP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            #if defined(_FLAG_NORMALMAP)
                TEXTURE2D(_BumpMap);
                SAMPLER(sampler_BumpMap);
            #endif

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _UseVertexColor;

                float _WaveAmplitude;
                float _WaveFrequency;
                float _WaveSpeed;
                float _SecondaryAmplitude;
                float _SecondaryFrequency;
                float _SecondarySpeed;
                float _VerticalFlutter;
                float _WindBend;
                float _PhaseOffset;
                half _RandomPhase;

                float _FlagWidth;
                half _ReverseFixedEdge;
                half _FollowWaveNormals;
                half _FoldShading;

                half _UseLighting;
                half _Metallic;
                half _Roughness;
                half _SpecularStrength;
                half _LightingStrength;
                half _AmbientStrength;
                half _NormalStrength;

                half4 _EmissionColor;
                half _EmissionStrength;
                half _AlphaClip;
                half _Cutoff;
                half _UseCurvedWorld;
            CBUFFER_END

            // EXACT global names from SoccerRunner/CurvedUnlitFX.
            float _SideWayStrenght;
            float _BackWardsStrenght;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half3 tangentWS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                half foldBrightness : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                // The flag mesh lies in local XY; the fabric moves in local Z.
                // UV U=0 is attached to the pole; U=1 is free.
                float u = saturate(input.uv.x);
                float reverseSign = 1.0;
                if (_ReverseFixedEdge > 0.5h)
                {
                    u = 1.0 - u;
                    reverseSign = -1.0;
                }

                float mask = u * u;
                float3 originWS = TransformObjectToWorld(float3(0,0,0));
                float randomPhase = 0.0;
                if (_RandomPhase > 0.5h)
                {
                    // Stable difference between flags using the same material.
                    randomPhase = frac(dot(originWS.xz, float2(0.1031, 0.11369))) * 6.2831853;
                }

                float time = _Time.y;
                float phase = randomPhase + _PhaseOffset;
                float phase1 = time * _WaveSpeed - u * _WaveFrequency
                             + input.uv.y * 0.35 + phase;
                float phase2 = time * _SecondarySpeed - u * _SecondaryFrequency
                             - input.uv.y * 0.55 + phase * 1.23;

                float s1, c1, s2, c2;
                sincos(phase1, s1, c1);
                sincos(phase2, s2, c2);

                float displacement = _WindBend
                                   + _WaveAmplitude * s1
                                   + _SecondaryAmplitude * s2;

                float3 deformedOS = input.positionOS.xyz;
                deformedOS.z += mask * displacement;
                deformedOS.y += mask * _VerticalFlutter * s2;

                // Analytical slope so lighting can follow the moving cloth.
                // Width is the width of the *original local mesh* on X.
                float dDisplacementDu = -_WaveAmplitude * _WaveFrequency * c1
                                      - _SecondaryAmplitude * _SecondaryFrequency * c2;
                float dZdU = 2.0 * u * displacement + mask * dDisplacementDu;
                float slopeZ = reverseSign * dZdU / max(abs(_FlagWidth), 0.001);

                half3 normalWS;
                if (_FollowWaveNormals > 0.5h)
                {
                    float meshNormalSign = (input.normalOS.z < 0.0) ? -1.0 : 1.0;
                    float3 deformedNormalOS = normalize(float3(-slopeZ, 0.0, 1.0)) * meshNormalSign;
                    normalWS = TransformObjectToWorldNormal(deformedNormalOS);
                }
                else
                {
                    normalWS = TransformObjectToWorldNormal(input.normalOS);
                }

                // Approximate tangent of the deformed surface (for normal map).
                output.tangentWS = normalize(TransformObjectToWorldDir(float3(1.0, 0.0, slopeZ)));
                output.normalWS = normalize(normalWS);

                float3 positionWS = TransformObjectToWorld(deformedOS);

                // =======================================================
                // ORIGINAL CURVED WORLD FORMULA: UNCHANGED
                // From SoccerRunner/CurvedUnlitFX.
                // =======================================================
                if (_UseCurvedWorld > 0.5h)
                {
                    float distanceFromCamera = positionWS.z - _WorldSpaceCameraPos.z;
                    float curveAmount = distanceFromCamera * distanceFromCamera;
                    positionWS.x += curveAmount * _SideWayStrenght;
                    positionWS.y += curveAmount * _BackWardsStrenght;
                }

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = _BaseColor;
                if (_UseVertexColor > 0.5h)
                    output.color *= input.color;

                output.foldBrightness = 1.0h + _FoldShading * mask * (0.7 * s1 + 0.3 * s2);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 result = tex * input.color;

                if (_AlphaClip > 0.5h)
                    clip(result.a - _Cutoff);

                result.rgb *= input.foldBrightness;

                if (_UseLighting > 0.5h)
                {
                    // Cull Off: light front and back of the flag correctly.
                    half faceSign = IS_FRONT_VFACE(face, 1.0h, -1.0h);
                    half3 normalWS = normalize(input.normalWS) * faceSign;

                    #if defined(_FLAG_NORMALMAP)
                        half4 packedNormal = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv);
                        half3 normalTS = UnpackNormalScale(packedNormal, _NormalStrength);
                        half3 tangentWS = normalize(input.tangentWS);
                        half3 bitangentWS = normalize(cross(normalWS, tangentWS));
                        normalWS = normalize(
                            tangentWS * normalTS.x +
                            bitangentWS * normalTS.y +
                            normalWS * normalTS.z);
                    #endif

                    half3 viewDirectionWS = normalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                    Light mainLight = GetMainLight();
                    half3 lightDirectionWS = normalize(mainLight.direction);

                    half NdotL = saturate(dot(normalWS, lightDirectionWS));
                    half3 directLightColor = mainLight.color *
                        mainLight.distanceAttenuation * mainLight.shadowAttenuation;

                    half metallic = saturate(_Metallic);
                    half roughness = saturate(_Roughness);
                    half3 baseColor = result.rgb;
                    half3 diffuseColor = baseColor * (1.0h - metallic);
                    half3 ambientLight = SampleSH(normalWS) * _AmbientStrength;
                    half3 directDiffuse = diffuseColor * directLightColor * NdotL;
                    half3 ambientDiffuse = diffuseColor * ambientLight;

                    half3 halfDirectionWS = normalize(lightDirectionWS + viewDirectionWS);
                    half NdotH = saturate(dot(normalWS, halfDirectionWS));
                    half specularPower = lerp(256.0h, 4.0h, roughness);
                    half specularTerm = pow(NdotH, specularPower) * NdotL * _SpecularStrength;
                    half3 specularColor = lerp(half3(0.04h, 0.04h, 0.04h), baseColor, metallic);
                    half3 specularLighting = specularColor * directLightColor * specularTerm;
                    half3 litColor = ambientDiffuse + directDiffuse + specularLighting;

                    if (_LightingStrength <= 1.0h)
                        result.rgb = lerp(baseColor, litColor, saturate(_LightingStrength));
                    else
                        result.rgb = litColor * _LightingStrength;
                }

                result.rgb += _EmissionColor.rgb * _EmissionStrength;
                result.rgb = MixFog(result.rgb, input.fogFactor);
                result.a = 1.0h; // Opaque/cutout surface, not transparent blending.
                return result;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
