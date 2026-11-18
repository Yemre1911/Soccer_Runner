
Shader "SoccerRunner/Cartoon FX/Curved Particle Ubershader"
{
    Properties
    {
        // BLENDING

        [Enum(UnityEngine.Rendering.BlendMode)]
        _SrcBlend ("Blend Source", Float) = 5

        [Enum(UnityEngine.Rendering.BlendMode)]
        _DstBlend ("Blend Destination", Float) = 10

        [KeywordEnumNoPrefix(Alpha Blending, _ALPHABLEND_ON, Alpha Blending Premultiplied, _ALPHAPREMULTIPLY_ON, Multiplicative, _ALPHAMODULATE_ON, Additive, _CFXR_ADDITIVE)]
        _BlendingType ("Blending Type", Float) = 0

        [ToggleNoKeyword]
        _ZWrite ("Depth Write", Float) = 0

        [Toggle(_ALPHATEST_ON)]
        _UseAlphaClip ("Alpha Clipping (Cutout)", Float) = 0

        _Cutoff ("Cutoff Threshold", Range(0.001,1)) = 0.1

        // SOFT PARTICLES

        [Toggle(_FADING_ON)]
        _UseSP ("Soft Particles", Float) = 0

        _SoftParticlesFadeDistanceNear ("Near Fade", Float) = 0
        _SoftParticlesFadeDistanceFar ("Far Fade", Float) = 1

        // EDGE FADE

        [Toggle(_CFXR_EDGE_FADING)]
        _UseEF ("Edge Fade", Float) = 0

        _EdgeFadePow ("Edge Fade Power", Float) = 1

        // DISSOLVE

        [Toggle(_CFXR_DISSOLVE)]
        _UseDissolve ("Enable Dissolve", Float) = 0

        _DissolveTex ("Dissolve Texture", 2D) = "gray" {}

        _DissolveSmooth ("Dissolve Smoothing", Range(0.0001,0.5)) = 0.1

        [ToggleNoKeyword]
        _InvertDissolveTex ("Invert Dissolve Texture", Float) = 0

        [ToggleNoKeyword]
        _DoubleDissolve ("Double Dissolve", Float) = 0

        [Toggle]
        _UseDissolveOffsetUV ("Dissolve offset along X", Float) = 0

        _DissolveScroll ("UV Scrolling", Vector) = (0,0,0,0)

        // UV DISTORTION

        [Toggle(_CFXR_UV_DISTORTION)]
        _UseUVDistortion ("Enable UV Distortion", Float) = 0

        [NoScaleOffset]
        _DistortTex ("Distortion Texture", 2D) = "gray" {}

        _DistortScrolling ("Scroll (XY) Tile (ZW)", Vector) = (0,0,1,1)

        [Toggle]
        _UseUV2Distortion ("Use UV2", Float) = 0

        _Distort ("Distortion Strength", Range(0,2.0)) = 0.1

        [ToggleNoKeyword]
        _FadeAlongU ("Fade along Y", Float) = 0

        [Toggle]
        _UVDistortionAdd ("Add to base UV", Float) = 0

        // TEXTURES AND COLORS

        [NoScaleOffset]
        _MainTex ("Texture", 2D) = "white" {}

        [Toggle]
        _SingleChannel ("Single Channel Texture", Float) = 0

        [KeywordEnum(Off,1x,2x)]
        _CFXR_OVERLAYTEX ("Enable Overlay Texture", Float) = 0

        [Enum(RGBA,0,RGB,1,A,2)]
        _CFXR_OVERLAYBLEND ("Overlay Blend Channels", Float) = 0

        [NoScaleOffset]
        _OverlayTex ("Overlay Texture", 2D) = "white" {}

        _OverlayTex_Scroll ("Overlay Scrolling / Scale", Vector) = (0.1,0.1,1,1)

        [Toggle(_FLIPBOOK_BLENDING)]
        _UseFB ("Flipbook Blending", Float) = 0

        [Toggle(_CFXR_SECONDCOLOR_LERP)]
        _UseSecondColor ("Secondary Vertex Color (TEXCOORD2)", Float) = 0

        [NoScaleOffset]
        _SecondColorTex ("Second Color Map", 2D) = "black" {}

        _SecondColorSmooth ("Second Color Smoothing", Range(0.0001,0.5)) = 0.2

        [Toggle(_CFXR_FONT_COLORS)]
        _UseFontColor ("Use Font Colors", Float) = 0

        _HdrMultiply ("HDR Multiplier", Float) = 1

        // LIGHTING

        [KeywordEnumNoPrefix(Off, _, Direct, _CFXR_LIGHTING_DIRECT, Indirect, _CFXR_LIGHTING_INDIRECT, Both, _CFXR_LIGHTING_ALL)]
        _UseLighting ("Mode", Float) = 0

        _DirectLightingRamp ("Direct Lighting Ramp", Range(0,1)) = 1.0

        [Toggle(_NORMALMAP)]
        _UseNormalMap ("Enable Normal Map", Float) = 0

        [NoScaleOffset]
        _BumpMap ("Normal Map", 2D) = "bump" {}

        _BumpScale ("Normal Scale", Range(-1, 1)) = 1.0

        [Toggle(_EMISSION)]
        _UseEmission ("Enable Emission (TEXCOORD2)", Float) = 0

        [Toggle(_CFXR_LIGHTING_WPOS_OFFSET)]
        _UseLightingWorldPosOffset ("Enable World Pos. Offset", Float) = 0

        _LightingWorldPosStrength ("Offset Strength", Range(0,1)) = 0.2

        [Toggle(_CFXR_LIGHTING_BACK)]
        _UseBackLighting ("Enable Backlighting", Float) = 0

        _DirLightScreenAtten ("Dir. Light Screen Attenuation", Range(0,5)) = 1.0

        _BacklightTransmittance ("Backlight Transmittance", Range(0,2)) = 1.0

        _IndirectLightingMix ("Indirect Lighting Mix", Range(0,1)) = 0.5

        _ShadowColor ("Shadow Color", Color) = (0,0,0,1)

        // SHADOWS

        [KeywordEnum(Off,On,CustomTexture)]
        _CFXR_DITHERED_SHADOWS ("Dithered Shadows", Float) = 0

        _ShadowStrength ("Shadows Strength Max", Range(0,1)) = 1.0

        _DitherCustom ("Dithering 3D Texture", 3D) = "black" {}
    }

    Category
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Blend [_SrcBlend] [_DstBlend], One One
        ZWrite [_ZWrite]
        Cull Off

        // ==========================================================
        // URP
        // ==========================================================

        SubShader
        {
            Pass
            {
                Name "BASE_URP"
                Tags { "LightMode" = "UniversalForward" }

                CGPROGRAM

                #pragma vertex vertex_program
                #pragma fragment fragment_program
                #pragma target 2.0
                #pragma multi_compile_fog

                #pragma shader_feature_local _ _CFXR_DISSOLVE
                #pragma shader_feature_local_fragment _ _CFXR_UV_DISTORTION
                #pragma shader_feature_local _ _CFXR_SECONDCOLOR_LERP _CFXR_FONT_COLORS
                #pragma shader_feature_local_fragment _ _CFXR_OVERLAYTEX_1X _CFXR_OVERLAYTEX_2X
                #pragma shader_feature_local _ _CFXR_EDGE_FADING
                #pragma shader_feature_local _ _CFXR_LIGHTING_DIRECT _CFXR_LIGHTING_INDIRECT _CFXR_LIGHTING_ALL
                #pragma shader_feature_local _ _CFXR_LIGHTING_WPOS_OFFSET
                #pragma shader_feature_local _ _CFXR_LIGHTING_BACK
                #pragma shader_feature_local _ _NORMALMAP
                #pragma shader_feature_local _ _EMISSION
                #pragma shader_feature_local_fragment _ _FLIPBOOK_BLENDING
                #pragma shader_feature_local _ _FADING_ON
                #pragma shader_feature_local_fragment _ _ALPHATEST_ON
                #pragma shader_feature_local_fragment _ _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON _ALPHAMODULATE_ON _CFXR_ADDITIVE

                #define CFXR_URP
                #define CFXR_UBERSHADER

                // Keep the original Cartoon FX implementation.

                #define vertex_program CFXR_OriginalVertex
                #include "CFXR_PASSES.cginc"
                #undef vertex_program

                // Global curved world parameters.
                // Names are intentionally identical to CurvedUnlitFX.

                float _SideWayStrenght;
                float _BackWardsStrenght;

                appdata CFXR_ApplyCurvedWorld(appdata v)
                {
                    UNITY_SETUP_INSTANCE_ID(v);

                    float3 positionWS =
                        mul(unity_ObjectToWorld, v.vertex).xyz;

                    float distanceFromCamera =
                        positionWS.z - _WorldSpaceCameraPos.z;

                    float curveAmount =
                        distanceFromCamera * distanceFromCamera;

                    positionWS.x +=
                        curveAmount * _SideWayStrenght;

                    positionWS.y +=
                        curveAmount * _BackWardsStrenght;

                    v.vertex = mul(
                        unity_WorldToObject,
                        float4(positionWS, 1.0)
                    );

                    return v;
                }

                v2f vertex_program(appdata v)
                {
                    return CFXR_OriginalVertex(
                        CFXR_ApplyCurvedWorld(v)
                    );
                }

                ENDCG
            }

            // ======================================================
            // URP 2D
            // ======================================================

            Pass
            {
                Name "BASE_URP"
                Tags { "LightMode" = "Universal2D" }

                CGPROGRAM

                #pragma vertex vertex_program
                #pragma fragment fragment_program
                #pragma target 2.0
                #pragma multi_compile_fog

                #pragma shader_feature_local _ _CFXR_DISSOLVE
                #pragma shader_feature_local_fragment _ _CFXR_UV_DISTORTION
                #pragma shader_feature_local _ _CFXR_SECONDCOLOR_LERP _CFXR_FONT_COLORS
                #pragma shader_feature_local_fragment _ _CFXR_OVERLAYTEX_1X _CFXR_OVERLAYTEX_2X
                #pragma shader_feature_local _ _CFXR_EDGE_FADING
                #pragma shader_feature_local _ _CFXR_LIGHTING_DIRECT _CFXR_LIGHTING_INDIRECT _CFXR_LIGHTING_ALL
                #pragma shader_feature_local _ _CFXR_LIGHTING_WPOS_OFFSET
                #pragma shader_feature_local _ _CFXR_LIGHTING_BACK
                #pragma shader_feature_local _ _NORMALMAP
                #pragma shader_feature_local _ _EMISSION
                #pragma shader_feature_local_fragment _ _FLIPBOOK_BLENDING
                #pragma shader_feature_local _ _ALPHATEST_ON
                #pragma shader_feature_local_fragment _ _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON _ALPHAMODULATE_ON _CFXR_ADDITIVE

                #define CFXR_UPR
                #define DISABLE_SOFT_PARTICLES
                #define CFXR_UBERSHADER

                #define vertex_program CFXR_OriginalVertex
                #include "CFXR_PASSES.cginc"
                #undef vertex_program

                float _SideWayStrenght;
                float _BackWardsStrenght;

                appdata CFXR_ApplyCurvedWorld(appdata v)
                {
                    UNITY_SETUP_INSTANCE_ID(v);

                    float3 positionWS =
                        mul(unity_ObjectToWorld, v.vertex).xyz;

                    float distanceFromCamera =
                        positionWS.z - _WorldSpaceCameraPos.z;

                    float curveAmount =
                        distanceFromCamera * distanceFromCamera;

                    positionWS.x +=
                        curveAmount * _SideWayStrenght;

                    positionWS.y +=
                        curveAmount * _BackWardsStrenght;

                    v.vertex = mul(
                        unity_WorldToObject,
                        float4(positionWS, 1.0)
                    );

                    return v;
                }

                v2f vertex_program(appdata v)
                {
                    return CFXR_OriginalVertex(
                        CFXR_ApplyCurvedWorld(v)
                    );
                }

                ENDCG
            }

            // ======================================================
            // URP SHADOW CASTER
            // ======================================================

            Pass
            {
                Name "ShadowCaster"
                Tags { "LightMode" = "ShadowCaster" }

                BlendOp Add
                Blend One Zero
                ZWrite On
                Cull Off

                CGPROGRAM

                #pragma vertex vertex_program
                #pragma fragment fragment_program

                #pragma shader_feature_local _ _CFXR_DISSOLVE
                #pragma shader_feature_local_fragment _ _CFXR_UV_DISTORTION
                #pragma shader_feature_local_fragment _ _CFXR_OVERLAYTEX_1X _CFXR_OVERLAYTEX_2X
                #pragma shader_feature_local_fragment _ _FLIPBOOK_BLENDING
                #pragma shader_feature_local_fragment _ _ALPHATEST_ON
                #pragma shader_feature_local_fragment _ _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON _ALPHAMODULATE_ON _CFXR_ADDITIVE
                #pragma multi_compile_shadowcaster
                #pragma shader_feature_local _ _CFXR_DITHERED_SHADOWS_ON _CFXR_DITHERED_SHADOWS_CUSTOMTEXTURE

                #if (_CFXR_DITHERED_SHADOWS_ON || _CFXR_DITHERED_SHADOWS_CUSTOMTEXTURE) && !defined(SHADER_API_GLES)
                    #pragma target 3.0
                #endif

                #define CFXR_UPR
                #define PASS_SHADOW_CASTER
                #define CFXR_UBERSHADER

                #define vertex_program CFXR_OriginalVertex
                #include "CFXR_PASSES.cginc"
                #undef vertex_program

                float _SideWayStrenght;
                float _BackWardsStrenght;

                appdata CFXR_ApplyCurvedWorld(appdata v)
                {
                    UNITY_SETUP_INSTANCE_ID(v);

                    float3 positionWS =
                        mul(unity_ObjectToWorld, v.vertex).xyz;

                    float distanceFromCamera =
                        positionWS.z - _WorldSpaceCameraPos.z;

                    float curveAmount =
                        distanceFromCamera * distanceFromCamera;

                    positionWS.x +=
                        curveAmount * _SideWayStrenght;

                    positionWS.y +=
                        curveAmount * _BackWardsStrenght;

                    v.vertex = mul(
                        unity_WorldToObject,
                        float4(positionWS, 1.0)
                    );

                    return v;
                }

                void vertex_program(
                    appdata v,
                    out v2f_shadowCaster o,
                    out float4 opos : SV_POSITION
                )
                {
                    CFXR_OriginalVertex(
                        CFXR_ApplyCurvedWorld(v),
                        o,
                        opos
                    );
                }

                ENDCG
            }
        }

        // ==========================================================
        // BUILT-IN RENDER PIPELINE
        // ==========================================================

        SubShader
        {
            Pass
            {
                Name "BASE"
                Tags { "LightMode" = "ForwardBase" }

                CGPROGRAM

                #pragma vertex vertex_program
                #pragma fragment fragment_program
                #pragma multi_compile_particles
                #pragma multi_compile_fog

                #pragma shader_feature_local _ _CFXR_DISSOLVE
                #pragma shader_feature_local_fragment _ _CFXR_UV_DISTORTION
                #pragma shader_feature_local _ _CFXR_SECONDCOLOR_LERP _CFXR_FONT_COLORS
                #pragma shader_feature_local_fragment _ _CFXR_OVERLAYTEX_1X _CFXR_OVERLAYTEX_2X
                #pragma shader_feature_local _ _CFXR_EDGE_FADING
                #pragma shader_feature_local _ _CFXR_LIGHTING_DIRECT _CFXR_LIGHTING_INDIRECT _CFXR_LIGHTING_ALL
                #pragma shader_feature_local _ _CFXR_LIGHTING_WPOS_OFFSET
                #pragma shader_feature_local _ _CFXR_LIGHTING_BACK
                #pragma shader_feature_local _ _NORMALMAP
                #pragma shader_feature_local _ _EMISSION
                #pragma shader_feature_local_fragment _ _FLIPBOOK_BLENDING
                #pragma shader_feature_local _ _FADING_ON
                #pragma shader_feature_local_fragment _ _ALPHATEST_ON
                #pragma shader_feature_local_fragment _ _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON _ALPHAMODULATE_ON _CFXR_ADDITIVE

                #include "UnityStandardParticleInstancing.cginc"

                #define CFXR_UBERSHADER

                #define vertex_program CFXR_OriginalVertex
                #include "CFXR_PASSES.cginc"
                #undef vertex_program

                float _SideWayStrenght;
                float _BackWardsStrenght;

                appdata CFXR_ApplyCurvedWorld(appdata v)
                {
                    UNITY_SETUP_INSTANCE_ID(v);

                    float3 positionWS =
                        mul(unity_ObjectToWorld, v.vertex).xyz;

                    float distanceFromCamera =
                        positionWS.z - _WorldSpaceCameraPos.z;

                    float curveAmount =
                        distanceFromCamera * distanceFromCamera;

                    positionWS.x +=
                        curveAmount * _SideWayStrenght;

                    positionWS.y +=
                        curveAmount * _BackWardsStrenght;

                    v.vertex = mul(
                        unity_WorldToObject,
                        float4(positionWS, 1.0)
                    );

                    return v;
                }

                v2f vertex_program(appdata v)
                {
                    return CFXR_OriginalVertex(
                        CFXR_ApplyCurvedWorld(v)
                    );
                }

                ENDCG
            }

            // ======================================================
            // BUILT-IN SHADOW CASTER
            // ======================================================

            Pass
            {
                Name "ShadowCaster"
                Tags { "LightMode" = "ShadowCaster" }

                BlendOp Add
                Blend One Zero
                ZWrite On
                Cull Off

                CGPROGRAM

                #pragma vertex vertex_program
                #pragma fragment fragment_program

                #pragma shader_feature_local _ _CFXR_DISSOLVE
                #pragma shader_feature_local_fragment _ _CFXR_UV_DISTORTION
                #pragma shader_feature_local_fragment _ _CFXR_OVERLAYTEX_1X _CFXR_OVERLAYTEX_2X
                #pragma shader_feature_local_fragment _ _FLIPBOOK_BLENDING
                #pragma shader_feature_local_fragment _ _ALPHATEST_ON
                #pragma shader_feature_local_fragment _ _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON _ALPHAMODULATE_ON _CFXR_ADDITIVE
                #pragma multi_compile_shadowcaster
                #pragma shader_feature_local _ _CFXR_DITHERED_SHADOWS_ON _CFXR_DITHERED_SHADOWS_CUSTOMTEXTURE

                #if (_CFXR_DITHERED_SHADOWS_ON || _CFXR_DITHERED_SHADOWS_CUSTOMTEXTURE) && !defined(SHADER_API_GLES)
                    #pragma target 3.0
                #endif

                #include "UnityStandardParticleInstancing.cginc"

                #define PASS_SHADOW_CASTER
                #define CFXR_UBERSHADER

                #define vertex_program CFXR_OriginalVertex
                #include "CFXR_PASSES.cginc"
                #undef vertex_program

                float _SideWayStrenght;
                float _BackWardsStrenght;

                appdata CFXR_ApplyCurvedWorld(appdata v)
                {
                    UNITY_SETUP_INSTANCE_ID(v);

                    float3 positionWS =
                        mul(unity_ObjectToWorld, v.vertex).xyz;

                    float distanceFromCamera =
                        positionWS.z - _WorldSpaceCameraPos.z;

                    float curveAmount =
                        distanceFromCamera * distanceFromCamera;

                    positionWS.x +=
                        curveAmount * _SideWayStrenght;

                    positionWS.y +=
                        curveAmount * _BackWardsStrenght;

                    v.vertex = mul(
                        unity_WorldToObject,
                        float4(positionWS, 1.0)
                    );

                    return v;
                }

                void vertex_program(
                    appdata v,
                    out v2f_shadowCaster o,
                    out float4 opos : SV_POSITION
                )
                {
                    CFXR_OriginalVertex(
                        CFXR_ApplyCurvedWorld(v),
                        o,
                        opos
                    );
                }

                ENDCG
            }
        }
    }

    CustomEditor "CartoonFX.MaterialInspector"
}
