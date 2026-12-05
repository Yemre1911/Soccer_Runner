Shader "SoccerRunner/FreezeIce"
{
    Properties
    {
        [Enum(Wave,0,Opponent,1)] _Mode ("Surface Mode", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0

        [NoScaleOffset] _IceTex ("Ice Texture", 2D) = "gray" {}
        _TextureStrength ("Texture Strength", Range(0, 1)) = 0.8
        _WorldTileSize ("World Tile Size", Float) = 3.5

        _IceColor ("Ice Color", Color) = (0.22, 0.72, 0.95, 1)
        [HDR] _RimColor ("Bright Ice Color", Color) = (0.75, 1.1, 1.35, 1)
        _Coverage ("Ice Coverage", Range(0, 1)) = 0.64
        _PatternScale ("Crack Scale", Float) = 2.1
        _BandWidth ("Wave Band Width", Float) = 0.3
        _WallWhiteness ("Vertical Edge Whiteness", Range(0, 1)) = 0.85

        _ShineStrength ("Shine Strength", Range(0, 1)) = 0.85
        _ShineWidth ("Shine Width", Range(0.1, 2)) = 0.8
        _ShineSpan ("Shine Travel Span", Float) = 14
        _ShineDelay ("Shine Delay After Spread (Seconds)", Range(0, 2)) = 0.06

        [HideInInspector] _WaveCenter ("Wave Center", Vector) = (0, 0, 0, 0)
        [HideInInspector] _WaveRadius ("Wave Radius", Float) = 0
        [HideInInspector] _IceAmount ("Ice Amount", Range(0, 1)) = 1
        [HideInInspector] _FractureDepth ("Fracture Depth", Float) = 3.6
        [HideInInspector] _TimeSinceSpread ("Time Since Spread", Float) = -1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Pass
        {
            Name "FreezeIce"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend SrcAlpha OneMinusSrcAlpha
            Cull [_Cull]
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_IceTex);
            SAMPLER(sampler_IceTex);

            CBUFFER_START(UnityPerMaterial)
                float _Mode;
                float _Cull;
                half4 _IceColor;
                half4 _RimColor;
                float _Coverage;
                float _PatternScale;
                float _BandWidth;
                float _TextureStrength;
                float _WorldTileSize;
                float _WallWhiteness;
                float _ShineStrength;
                float _ShineWidth;
                float _ShineSpan;
                float _ShineDelay;
                float4 _WaveCenter;
                float _WaveRadius;
                float _IceAmount;
                float _FractureDepth;
                float _TimeSinceSpread;
            CBUFFER_END

            float _SideWayStrenght;
            float _BackWardsStrenght;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 flatWS : TEXCOORD0;
                float3 curvedWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.flatWS = positionWS;

                float distanceZ = positionWS.z - _WorldSpaceCameraPos.z;
                float curve = distanceZ * distanceZ;

                positionWS.x += curve * _SideWayStrenght;
                positionWS.y += curve * _BackWardsStrenght;

                output.positionCS = TransformWorldToHClip(positionWS);
                output.curvedWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float IceHash(float2 coords)
            {
                float3 value = frac(coords.xyx * 0.1031);
                value += dot(value, value.yzx + 33.33);
                return frac((value.x + value.y) * value.z);
            }

            float Triangle01(float value)
            {
                return 1.0 - abs(frac(value) * 2.0 - 1.0);
            }

            // Match FractureProfile in FreezeAbility.cs.
            float FractureProfile(float2 offset)
            {
                float broad = Triangle01(offset.x * 0.19 + offset.y * 0.035 + 0.07);
                float split = Triangle01(offset.x * 0.32 - offset.y * 0.05 + 0.42);
                float chip = Triangle01(offset.x * 0.58 + offset.y * 0.08 + 0.61);

                return broad * 0.67 + split * 0.23 + chip * 0.10;
            }

            half3 FrostWhite()
            {
                return lerp(half3(1.0, 1.0, 1.0), _RimColor.rgb, 0.2);
            }

            half3 GetIceColor(half3 textureColor)
            {
                return lerp(
                    _IceColor.rgb,
                    textureColor * lerp(_IceColor.rgb, half3(1, 1, 1), 0.78),
                    _TextureStrength);
            }

            float GetShine(float worldX, float waveZ)
            {
                const float sweepDuration = 0.35;
                float sweepAge = _TimeSinceSpread - max(_ShineDelay, 0.0);

                if (sweepAge <= 0.0 || sweepAge >= sweepDuration ||
                    _ShineStrength <= 0.0)
                {
                    return 0.0;
                }

                float sweepProgress = sweepAge / sweepDuration;
                float halfSpan = max(_ShineSpan * 0.5, 0.1);
                float width = max(_ShineWidth, 0.025);

                float shineCenter = lerp(
                    -halfSpan - width,
                    halfSpan + width,
                    sweepProgress);

                float across = worldX - (waveZ - _WaveRadius * 0.5) * 0.14;
                float distanceToShine = abs(across - shineCenter);

                float softBand = 1.0 - smoothstep(
                    width * 0.15, width, distanceToShine);

                float core = 1.0 - smoothstep(
                    0.0, width * 0.24, distanceToShine);

                float envelope = smoothstep(0.0, 0.08, sweepProgress) *
                    (1.0 - smoothstep(0.92, 1.0, sweepProgress));

                return saturate(softBand * 0.75 + core * 0.25) *
                    envelope * _ShineStrength;
            }

            half4 ShadeOpponent(Varyings input)
            {
                float2 textureUV = input.uv * max(_PatternScale, 0.1);
                half3 textureColor = SAMPLE_TEXTURE2D(
                    _IceTex, sampler_IceTex, textureUV).rgb;

                half luminance = dot(textureColor, half3(0.2126, 0.7152, 0.0722));
                half3 viewDir = GetWorldSpaceNormalizeViewDir(input.curvedWS);
                half facing = saturate(dot(normalize(input.normalWS), viewDir));
                half rim = 1.0h - facing;
                rim *= rim;

                half crystals = smoothstep(0.35h, 0.8h, luminance)
                              * _TextureStrength;

                half3 color = lerp(
                    GetIceColor(textureColor),
                    FrostWhite(),
                    saturate(rim * 0.72h + crystals * 0.46h));

                half alpha = _Coverage * (0.65h + crystals * 0.25h)
                           + rim * 0.28h;

                return half4(color, alpha);
            }

            half4 ShadeWave(Varyings input)
            {
                float2 offset = input.flatWS.xz - _WaveCenter.xz;
                float height = input.flatWS.y - _WaveCenter.y;
                float wall = input.uv.x;

                float2 textureCoords = lerp(offset, float2(offset.y, height), wall);
                float2 textureUV = textureCoords / max(_WorldTileSize, 0.05);
                half3 textureColor = SAMPLE_TEXTURE2D(
                    _IceTex, sampler_IceTex, textureUV).rgb;

                float depth = min(_WaveRadius * 0.42, _FractureDepth);
                float frontDistance = length(offset) + depth * FractureProfile(offset);
                float inside = _WaveRadius - frontDistance;

                float antialias = max(fwidth(inside) * 0.55, 0.012);
                float footprint = smoothstep(-antialias, antialias, inside);

                float2 grid = float2(
                    offset.x + offset.y * 0.38,
                    offset.y - offset.x * 0.23);

                grid *= max(_PatternScale, 0.1) * 0.77;

                float grain = IceHash(floor(grid));
                float patchDelay = lerp(0.10, 0.95, grain);
                float solidIce = smoothstep(patchDelay, patchDelay + 0.12, inside);
                float coverage = lerp(0.30, 1.0, solidIce);

                float bandWidth = max(_BandWidth, 0.025);
                float edge = 1.0 - smoothstep(
                    bandWidth * 0.35, bandWidth * 0.68, max(inside, 0.0));

                float wallFrost = wall * _WallWhiteness;
                float top = lerp(0.78, 1.02, grain);
                float wallMask = lerp(
                    1.0, 1.0 - smoothstep(top - 0.055, top, input.uv.y), wall);

                half3 color = lerp(
                    GetIceColor(textureColor),
                    FrostWhite(),
                    saturate(edge * 0.97 + wallFrost * 0.83));

                float shine = GetShine(input.flatWS.x, offset.y);
                color = lerp(color, FrostWhite() * 1.25h, shine);

                float alpha = _Coverage * coverage + edge * 0.84;
                alpha += wallFrost * (0.20 + solidIce * 0.13);
                alpha += shine * 0.20;
                alpha = saturate(alpha) * footprint * wallMask;
                alpha *= smoothstep(0.0, 0.45, _WaveRadius);

                return half4(color, alpha);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = _Mode > 0.5
                    ? ShadeOpponent(input)
                    : ShadeWave(input);

                color.a = saturate(color.a) * _IceAmount;
                clip(color.a - 0.008);
                color.rgb = MixFog(color.rgb, input.fog);
                return color;
            }
            ENDHLSL
        }
    }
}