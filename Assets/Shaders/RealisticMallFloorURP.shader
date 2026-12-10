Shader "LetThemEat/RealisticMallFloorURP"
{
    Properties
    {
        [MainColor] _BaseColor ("Base Tile Color", Color) = (0.76, 0.78, 0.80, 1)
        _LightTint ("Store Light Temperature Tint", Color) = (0.941, 0.969, 1.00, 1)
        _GroutColor ("Grout Seam Color", Color) = (0.42, 0.44, 0.47, 1)
        _TileScale ("Tile Scale (Tiles per Meter)", Range(0.25, 4.0)) = 0.65
        _GroutWidth ("Grout Seam Width", Range(0.005, 0.08)) = 0.022
        _TileVariation ("Per-Tile Tonal Variation", Range(0.0, 0.15)) = 0.045
        _SpeckleStrength ("Terrazzo Speckle Strength", Range(0.0, 0.25)) = 0.08
        _Smoothness ("Gloss Smoothness", Range(0.1, 0.99)) = 0.88
        _FresnelStrength ("Fresnel Sheen Strength", Range(0.0, 1.0)) = 0.48
        _CeilingStripIntensity ("Overhead Ceiling Strip Reflection", Range(0.0, 2.0)) = 0.70
        _StripSpacing ("Ceiling Light Grid Spacing", Range(2.0, 16.0)) = 6.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _FORWARD_PLUS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _LightTint;
                float4 _GroutColor;
                float _TileScale;
                float _GroutWidth;
                float _TileVariation;
                float _SpeckleStrength;
                float _Smoothness;
                float _FresnelStrength;
                float _CeilingStripIntensity;
                float _StripSpacing;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float  fogFactor   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float upFactor = saturate(N.y * 2.0 - 0.5);

                // 1. Procedural glossy porcelain / terrazzo tile grid in world XZ space
                float2 tileUV = IN.positionWS.xz * _TileScale;
                float2 tileID = floor(tileUV);
                float2 tileFrac = frac(tileUV);

                // Crisp anti-aliased recessed grout seams
                float2 distToEdge = min(tileFrac, 1.0 - tileFrac);
                float2 fw = max(fwidth(tileUV), 0.0005);
                float2 groutAA = smoothstep(_GroutWidth - fw, _GroutWidth + fw, distToEdge);
                float tileMask = groutAA.x * groutAA.y;

                // Subtle per-tile tonal variation
                float tileRand = Hash21(tileID) * 2.0 - 1.0;
                float tileWarmth = Hash21(tileID + 17.3) * 2.0 - 1.0;
                float3 tileTone = 1.0 + tileRand * _TileVariation
                    + float3(0.012, 0.004, -0.012) * (tileWarmth * _TileVariation * 4.0);

                // Fine multi-scale terrazzo mineral stone speckle
                float2 speckUV1 = floor(IN.positionWS.xz * 26.0);
                float2 speckUV2 = floor(IN.positionWS.xz * 58.0);
                float s1 = Hash21(speckUV1);
                float s2 = Hash21(speckUV2 + 31.7);
                float sDark = Hash21(speckUV1 + 73.1);
                float brightChip = step(0.92, s1) * 0.65 + step(0.95, s2) * 0.45;
                float darkChip = step(0.93, sDark) * 0.55;

                float3 terrazzoAlbedo = _BaseColor.rgb * tileTone;
                terrazzoAlbedo += (brightChip * float3(0.96, 0.95, 0.92) - darkChip * float3(0.35, 0.36, 0.40)) * _SpeckleStrength;
                terrazzoAlbedo = saturate(terrazzoAlbedo);

                float3 groutCol = _BaseColor.rgb * _GroutColor.rgb;
                float3 tileAlbedo = lerp(groutCol, terrazzoAlbedo, tileMask);
                float3 albedo = lerp(_BaseColor.rgb, tileAlbedo, upFactor);

                // Matte grout vs. high-gloss polished tile surface
                float tileSmoothness = lerp(0.14, _Smoothness, tileMask);
                float localSmoothness = lerp(_Smoothness * 0.42, tileSmoothness, upFactor);

                // Subtle micro-bevel normal near grout seams so overhead strips glint on tile edges
                float bevelWidth = _GroutWidth * 2.6;
                float2 edgeSign = step(0.5, tileFrac) * 2.0 - 1.0;
                float2 bevelMask = (1.0 - smoothstep(_GroutWidth, bevelWidth, distToEdge)) * tileMask;
                float3 tileN = normalize(N + float3(edgeSign.x * bevelMask.x * 0.07, 0.0, edgeSign.y * bevelMask.y * 0.07));
                float3 surfN = normalize(lerp(N, tileN, upFactor));

                // 2. Schlick Fresnel (glazed porcelain / polished terrazzo F0 = 0.04)
                float ndotv = saturate(dot(surfN, V));
                float fresnel = 0.04 + 0.96 * pow(1.0 - ndotv, 5.0);
                float specPower = exp2(lerp(3.0, 9.5, localSmoothness));
                float glossFactor = localSmoothness * localSmoothness;

                // 3. Main bright-white overhead directional ceiling light (Diffuse + Blinn-Phong)
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                float ndotl = saturate(dot(surfN, L));

                float3 H = normalize(L + V);
                float ndoth = saturate(dot(surfN, H));
                float mainSpec = pow(ndoth, specPower) * (0.35 + 0.65 * localSmoothness);

                float3 ambientSH = SampleSH(surfN);
                float3 directDiffuse = albedo * mainLight.color * (ndotl * mainAtten) * _LightTint.rgb;
                float3 ambientDiffuse = albedo * ambientSH * 0.88 * _LightTint.rgb;
                float3 mainSpecular = mainLight.color * _LightTint.rgb * mainSpec * mainAtten * (0.30 + fresnel * 1.45);

                // 4. Procedural overhead grid of bright-white fluorescent mall ceiling strip reflections
                float3 R = reflect(-V, surfN);
                float ceilHeight = 6.2;
                float rayT = ceilHeight / max(R.y, 0.10);
                float2 ceilPos = IN.positionWS.xz + R.xz * min(rayT, 45.0);

                float2 gridUV = abs(frac(ceilPos / _StripSpacing) - 0.5) * 2.0;
                float stripXCore = 1.0 - smoothstep(0.04, 0.14, gridUV.x);
                float stripXSeg  = 1.0 - smoothstep(0.55, 0.72, gridUV.y);
                float stripZCore = 1.0 - smoothstep(0.04, 0.14, gridUV.y);
                float stripZSeg  = 1.0 - smoothstep(0.55, 0.72, gridUV.x);

                float stripPattern = saturate(max(stripXCore * stripXSeg, stripZCore * stripZSeg));
                float haloX = (1.0 - smoothstep(0.0, 0.45, gridUV.x)) * (1.0 - smoothstep(0.35, 0.90, gridUV.y));
                float haloZ = (1.0 - smoothstep(0.0, 0.45, gridUV.y)) * (1.0 - smoothstep(0.35, 0.90, gridUV.x));
                float stripHalo = saturate(max(haloX, haloZ)) * 0.28;

                float reflFade = saturate(1.0 - rayT / 48.0) * smoothstep(0.02, 0.18, R.y) * upFactor;
                float sheenMask = (stripPattern + stripHalo) * reflFade * glossFactor * (0.28 + fresnel * _FresnelStrength * 2.4);
                float3 ceilingReflection = _LightTint.rgb * float3(1.00, 1.00, 1.02) * sheenMask * _CeilingStripIntensity;
                float3 fresnelGlaze = (ambientSH + float3(0.52, 0.55, 0.60)) * _LightTint.rgb * fresnel * _FresnelStrength * glossFactor * 0.34 * upFactor;

                // 5. URP Additional Lights (per-store Warm White / Bright White point lights)
                float3 addLighting = float3(0.0, 0.0, 0.0);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = surfN;
                inputData.viewDirectionWS = V;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionHCS.xy);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                    float3 addL = normalize(addLight.direction);
                    float addAtten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    float addNdotL = saturate(dot(surfN, addL));
                    float3 addH = normalize(addL + V);
                    float addSpec = pow(saturate(dot(surfN, addH)), specPower) * (0.35 + 0.65 * localSmoothness);
                    float3 addRadiance = addLight.color * addAtten;
                    addLighting += (albedo * addNdotL + addSpec * (0.35 + fresnel * 1.40)) * addRadiance;
                LIGHT_LOOP_END
                #endif

                float3 finalColor = directDiffuse + ambientDiffuse + mainSpecular + ceilingReflection + fresnelGlaze + addLighting;
                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, _BaseColor.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _LightTint;
                float4 _GroutColor;
                float _TileScale;
                float _GroutWidth;
                float _TileVariation;
                float _SpeckleStrength;
                float _Smoothness;
                float _FresnelStrength;
                float _CeilingStripIntensity;
                float _StripSpacing;
            CBUFFER_END

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.positionHCS = posCS;
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
