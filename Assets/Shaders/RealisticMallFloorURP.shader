Shader "LetThemEat/RealisticMallFloorURP"
{
    Properties
    {
        [MainColor] _BaseColor ("Base Tile Color", Color) = (0.941, 0.949, 0.961, 1)
        _LightTint ("Store Light Temperature Tint", Color) = (0.96, 0.98, 1.00, 1)
        _GroutColor ("Grout Seam Color", Color) = (0.24, 0.26, 0.30, 1)
        _TileScale ("Tile Scale (Tiles per Meter)", Range(0.25, 4.0)) = 0.55
        _GroutWidth ("Grout Seam Width", Range(0.005, 0.10)) = 0.022
        _BevelWidth ("Tile Bevel Width", Range(0.01, 0.28)) = 0.13
        _CornerRadius ("Tile Corner Roundness", Range(0.005, 0.16)) = 0.06
        _ExtrudeDepth ("3D Extruded Parallax Depth", Range(0.0, 0.12)) = 0.05
        _BevelStrength ("Tile Bevel Normal Strength", Range(0.0, 1.0)) = 0.65
        _TileVariation ("Per-Tile Tonal Variation", Range(0.0, 0.15)) = 0.022
        _SpeckleStrength ("Ceramic Micro-Grain Strength", Range(0.0, 0.25)) = 0.018
        _Smoothness ("Medium-Gloss Smoothness", Range(0.1, 0.99)) = 0.68
        _FresnelStrength ("Fresnel Sheen Strength", Range(0.0, 1.0)) = 0.33
        _CeilingStripIntensity ("Overhead Ceiling Reflection", Range(0.0, 2.0)) = 0.66
        _StripSpacing ("Ceiling Bay Spacing", Range(2.0, 24.0)) = 11.5
        _AtriumHalfSize ("Grand Court Skylight Half-Size", Range(4.0, 40.0)) = 18.0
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
                float _BevelWidth;
                float _CornerRadius;
                float _ExtrudeDepth;
                float _BevelStrength;
                float _TileVariation;
                float _SpeckleStrength;
                float _Smoothness;
                float _FresnelStrength;
                float _CeilingStripIntensity;
                float _StripSpacing;
                float _AtriumHalfSize;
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

            // Rounded-box SDF pillow heightfield h(u,v) in [0..1]:
            // Tight hairline recessed grout seam -> steep plump rounded pillow bevel -> raised clean ceramic top
            float SamplePillowHeight(float2 tileFrac, float groutHalf, float bevelW, float cornerR, out float sdfOut)
            {
                float2 p = abs(tileFrac - 0.5);
                float safeCorner = clamp(cornerR, 0.005, 0.22);
                float innerHalf = max(0.05, 0.5 - groutHalf - safeCorner);
                float2 q = p - innerHalf;
                float sdf = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - safeCorner;
                sdfOut = sdf;

                // Distance inward from grout groove lip into the ceramic tile pillow
                float dIn = max(0.0, -sdf);
                float t = saturate(dIn / max(bevelW, 0.002));
                // Steep rise out of the seam that rolls smoothly into a plump pillow shoulder
                float pillow = 1.0 - pow(1.0 - t, 2.55);
                // Very subtle convex ceramic crown across the raised tile top
                float2 cOff = tileFrac - 0.5;
                float crown = saturate(1.0 - dot(cOff, cOff) * 2.2) * 0.045;
                return saturate(pillow * 0.955 + crown * step(0.0001, dIn));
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

            // Architectural zone-varied ceiling reflection sampling (Grand Court skylights + varied corridor bays + dark unlit bays)
            float3 SampleVariedCeilingReflection(float2 ceilPos, out float intensityOut)
            {
                // Zone A: Central Grand Court Skylight Coffered Atrium
                float maxAtriumAxis = max(abs(ceilPos.x), abs(ceilPos.y));
                float atriumMask = 1.0 - smoothstep(_AtriumHalfSize - 2.5, _AtriumHalfSize + 2.5, maxAtriumAxis);

                float2 skyGrid = abs(frac(ceilPos / 9.0) - 0.5) * 2.0;
                float mullionX = smoothstep(0.84, 0.94, skyGrid.x);
                float mullionZ = smoothstep(0.84, 0.94, skyGrid.y);
                float skylightPane = 1.0 - max(mullionX, mullionZ);
                // Soft sky-blue / warm daylight zenith glow across the glass skylight coffers
                float centerBoost = 0.78 + 0.26 * (1.0 - saturate(length(ceilPos) / max(_AtriumHalfSize, 1.0)));
                float skylightIntensity = skylightPane * centerBoost * 1.02;
                float3 skylightColor = float3(0.88, 0.95, 1.04) * skylightIntensity;

                // Zone B: Non-repetitive hashed corridor & store ceiling bays
                float baySize = max(_StripSpacing, 2.0);
                float2 bayCoord = ceilPos / baySize;
                float2 bayID = floor(bayCoord);
                float2 bayLocal = frac(bayCoord) - 0.5;

                float hStyle = Hash21(bayID * 1.13 + 7.41);
                float hDim   = Hash21(bayID * 2.71 + 19.37);
                float hShift = Hash21(bayID * 3.17 + 41.23);
                float hAxis  = Hash21(bayID * 5.03 + 11.89);

                float bayVal = 0.0;
                float3 bayTint = float3(0.98, 0.99, 1.02);

                // Orient panels along the corridor direction (or hash-varied inside stores)
                bool alongX = abs(ceilPos.x) > abs(ceilPos.y);
                if (abs(ceilPos.x) > 14.0 && abs(ceilPos.y) > 14.0)
                {
                    alongX = (hAxis > 0.5);
                }

                float2 aligned = alongX ? bayLocal.xy : bayLocal.yx;
                float2 jitter = float2((hShift - 0.5) * 0.14, (hAxis - 0.5) * 0.12);
                float2 p = aligned - jitter;

                // ~32% of ceiling bays are intentionally UNLIT / dark structural soffits (ZERO reflection!)
                if (hStyle >= 0.32 && hStyle < 0.60)
                {
                    // Broad rectangular recessed architectural light troffer panel
                    float px = 1.0 - smoothstep(0.18, 0.25, abs(p.x));
                    float pz = 1.0 - smoothstep(0.08, 0.15, abs(p.y));
                    float core = px * pz;
                    float halo = (1.0 - smoothstep(0.15, 0.42, abs(p.x))) * (1.0 - smoothstep(0.06, 0.30, abs(p.y))) * 0.24;
                    bayVal = saturate(core + halo) * lerp(0.75, 1.05, hDim);
                    bayTint = float3(0.95, 0.98, 1.04);
                }
                else if (hStyle >= 0.60 && hStyle < 0.82)
                {
                    // Warm circular pendant / recessed architectural downlight pool
                    float r = length(p * float2(1.0, 1.05));
                    float core = 1.0 - smoothstep(0.05, 0.14, r);
                    float softPool = (1.0 - smoothstep(0.08, 0.34, r)) * 0.35;
                    bayVal = saturate(core * 0.95 + softPool) * lerp(0.70, 1.00, hDim);
                    bayTint = float3(1.04, 0.93, 0.78);
                }
                else if (hStyle >= 0.82)
                {
                    // Twin slim fluorescent mall tubes (with occasional dim/flickering dead tube!)
                    float tubeA = (1.0 - smoothstep(0.015, 0.052, abs(p.y - 0.13))) * (1.0 - smoothstep(0.24, 0.34, abs(p.x)));
                    float tubeB = (1.0 - smoothstep(0.015, 0.052, abs(p.y + 0.13))) * (1.0 - smoothstep(0.24, 0.34, abs(p.x)));
                    float tubeBAlive = 1.0;
                    if (hDim < 0.24)
                    {
                        float flick = step(0.35, sin(_Time.y * 17.0 + hDim * 90.0) * sin(_Time.y * 5.3 + hShift * 31.0));
                        tubeBAlive = 0.15 + 0.45 * flick;
                    }
                    float halo = (1.0 - smoothstep(0.10, 0.34, abs(p.y))) * (1.0 - smoothstep(0.20, 0.44, abs(p.x))) * 0.20;
                    bayVal = saturate(max(tubeA, tubeB * tubeBAlive) + halo);
                    bayTint = float3(0.97, 0.99, 1.02);
                }

                float3 corridorColor = bayTint * bayVal;
                intensityOut = lerp(bayVal, skylightIntensity, atriumMask);
                return lerp(corridorColor, skylightColor, atriumMask);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float upFactor = saturate(N.y * 2.0 - 0.5);

                // 1. Extruded Pillowed White Ceramic Tile Grid in world XZ space
                //    2-Step Parallax UV Relief Offset for genuine 3D extruded tile depth!
                float2 baseTileUV = IN.positionWS.xz * _TileScale;
                float groutHalf = clamp(_GroutWidth, 0.005, 0.09);
                float bevelW = max(_BevelWidth, 0.02);
                float cornerR = _CornerRadius;

                float2 parallaxDir = (V.xz / max(V.y, 0.35)) * _ExtrudeDepth * upFactor;

                float sdf0;
                float h0 = SamplePillowHeight(frac(baseTileUV), groutHalf, bevelW, cornerR, sdf0);
                float2 uvStep1 = baseTileUV - parallaxDir * (1.0 - h0);

                float sdf1;
                float h1 = SamplePillowHeight(frac(uvStep1), groutHalf, bevelW, cornerR, sdf1);
                float2 tileUV = baseTileUV - parallaxDir * (1.0 - 0.5 * (h0 + h1));

                float2 tileID = floor(tileUV);
                float2 tileFrac = frac(tileUV);

                float sdfFinal;
                float tileHeight = SamplePillowHeight(tileFrac, groutHalf, bevelW, cornerR, sdfFinal);

                // Crisp anti-aliased tight hairline recessed grout seam (~2.2% width)
                float fwMax = max(max(fwidth(baseTileUV.x), fwidth(baseTileUV.y)), 0.0006);
                float tileMask = 1.0 - smoothstep(-fwMax, fwMax, sdfFinal);

                // Analytical-style central-difference gradient (dh/du, dh/dv) of the rounded-box pillow heightfield
                float eps = 0.0045;
                float sdfTmp;
                float hPosU = SamplePillowHeight(float2(min(0.999, tileFrac.x + eps), tileFrac.y), groutHalf, bevelW, cornerR, sdfTmp);
                float hNegU = SamplePillowHeight(float2(max(0.001, tileFrac.x - eps), tileFrac.y), groutHalf, bevelW, cornerR, sdfTmp);
                float hPosV = SamplePillowHeight(float2(tileFrac.x, min(0.999, tileFrac.y + eps)), groutHalf, bevelW, cornerR, sdfTmp);
                float hNegV = SamplePillowHeight(float2(tileFrac.x, max(0.001, tileFrac.y - eps)), groutHalf, bevelW, cornerR, sdfTmp);

                float dhdu = (hPosU - hNegU) / (2.0 * eps);
                float dhdv = (hPosV - hNegV) / (2.0 * eps);
                float2 grad = float2(dhdu, dhdv) * (0.145 * _BevelStrength * tileMask);
                grad = clamp(grad, -0.82, 0.82);

                // Strong 3D pillow normal tilt: light-facing shoulders gleam white, shadow-facing bevels show cool-gray drop-off!
                float3 tileN = normalize(N + float3(-grad.x, 0.0, -grad.y));
                float3 surfN = normalize(lerp(N, tileN, upFactor));

                // Subtle per-tile tonal variation so white ceramic tiles feel individually kiln-fired & non-flat
                float tileRand = Hash21(tileID) * 2.0 - 1.0;
                float tileWarmth = Hash21(tileID + 17.3) * 2.0 - 1.0;
                float3 tileTone = 1.0 + tileRand * _TileVariation
                    + float3(0.006, 0.003, -0.007) * (tileWarmth * _TileVariation * 2.8);

                // Ultra-subtle ceramic micro-grain glaze variation
                float2 speckUV1 = floor(IN.positionWS.xz * 26.0);
                float2 speckUV2 = floor(IN.positionWS.xz * 58.0);
                float s1 = Hash21(speckUV1);
                float s2 = Hash21(speckUV2 + 31.7);
                float sDark = Hash21(speckUV1 + 73.1);
                float brightChip = step(0.94, s1) * 0.45 + step(0.96, s2) * 0.35;
                float darkChip = step(0.95, sDark) * 0.32;

                float3 ceramicAlbedo = _BaseColor.rgb * tileTone;
                ceramicAlbedo += (brightChip * float3(0.98, 0.99, 1.00) - darkChip * float3(0.30, 0.32, 0.36)) * _SpeckleStrength;
                ceramicAlbedo = saturate(ceramicAlbedo);

                // Deeply shadowed hairline grout groove + soft crevice ambient occlusion along the lower pillow skirt
                float creviceAO = lerp(0.68, 1.0, smoothstep(0.02, 0.58, tileHeight));
                float3 groutCol = _BaseColor.rgb * _GroutColor.rgb * 0.62;
                float3 tileAlbedo = lerp(groutCol, ceramicAlbedo * creviceAO, tileMask);
                float3 albedo = lerp(_BaseColor.rgb, tileAlbedo, upFactor);

                // Matte recessed grout vs. medium-gloss satin-glazed white ceramic tile surface
                float tileSmoothness = lerp(0.08, _Smoothness, tileMask);
                float localSmoothness = lerp(_Smoothness * 0.45, tileSmoothness, upFactor);

                // 2. Schlick Fresnel (satin-glazed white porcelain F0 = 0.04, medium gloss)
                float ndotv = saturate(dot(surfN, V));
                float fresnel = 0.04 + 0.96 * pow(1.0 - ndotv, 4.4);
                // Medium-gloss softer, broader specular lobe (Blinn-Phong power ~28..42 at _Smoothness = 0.68)
                float specPower = lerp(16.0, 52.0, saturate(localSmoothness * 0.92));
                float glossFactor = localSmoothness * localSmoothness;

                // 3. Main overhead directional mall light (crisp pillow bevel light-vs-shadow contrast + medium-gloss sheen)
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                float ndotl = saturate(dot(surfN, L));

                // Emphasize pillow bevel light-vs-shadow contrast (reference-matched bright white vs cool gray drop-off!)
                float bevelSlope = saturate(length(grad) * 1.45) * upFactor;
                float bevelLit = dot(normalize(float3(-grad.x, 0.35, -grad.y)), L);
                float3 bevelShadeTint = lerp(float3(0.84, 0.87, 0.92), float3(1.03, 1.03, 1.04), smoothstep(-0.35, 0.45, bevelLit));
                float3 pillowAlbedo = lerp(albedo, saturate(albedo * bevelShadeTint), bevelSlope * 0.72);

                float3 H = normalize(L + V);
                float ndoth = saturate(dot(surfN, H));
                float mainSpec = pow(ndoth, specPower) * (0.28 + 0.46 * localSmoothness);

                // Crisp satin-white ceramic catchlight hugging the light-facing rounded pillow shoulder
                float bevelCatch = bevelSlope * pow(saturate(dot(surfN, normalize(L + V * 0.55))), 12.0) * (0.36 + 0.32 * localSmoothness);

                float3 ambientSH = SampleSH(surfN);
                float3 castShadowTint = lerp(float3(0.74, 0.78, 0.86), float3(1.0, 1.0, 1.0), mainLight.shadowAttenuation);
                float3 directDiffuse = pillowAlbedo * mainLight.color * (ndotl * mainAtten) * _LightTint.rgb;
                float3 ambientDiffuse = pillowAlbedo * ambientSH * 0.92 * castShadowTint * _LightTint.rgb;
                float3 mainSpecular = mainLight.color * _LightTint.rgb * (mainSpec * (0.26 + fresnel * 1.05) + bevelCatch * 0.44) * mainAtten;

                // 4. Varied non-repetitive overhead mall ceiling light reflections (softened for medium-gloss satin ceramic)
                float3 R = reflect(-V, surfN);
                float inAtrium = 1.0 - smoothstep(_AtriumHalfSize - 2.0, _AtriumHalfSize + 4.0, max(abs(IN.positionWS.x), abs(IN.positionWS.z)));
                float ceilHeight = lerp(7.6, 15.5, inAtrium);
                float rayT = ceilHeight / max(R.y, 0.09);
                float2 ceilPos = IN.positionWS.xz + R.xz * min(rayT, 56.0);

                float reflIntensity;
                float3 variedCeil = SampleVariedCeilingReflection(ceilPos, reflIntensity);

                float reflFade = saturate(1.0 - rayT / 58.0) * smoothstep(0.03, 0.18, R.y) * upFactor;
                float shadowReflMask = lerp(0.58, 1.0, mainLight.shadowAttenuation);
                float reflScale = reflFade * glossFactor * (0.18 + fresnel * _FresnelStrength * 1.65) * _CeilingStripIntensity * shadowReflMask;
                float3 ceilingReflection = variedCeil * _LightTint.rgb * reflScale;

                // Soft medium-gloss ceramic glaze sheen
                float3 fresnelGlaze = (ambientSH + float3(0.52, 0.55, 0.60)) * _LightTint.rgb
                    * (fresnel * _FresnelStrength * 0.28 + bevelSlope * 0.08) * glossFactor * upFactor * lerp(0.70, 1.0, mainLight.shadowAttenuation);

                // 5. URP Additional Lights (per-store Warm White / Bright White / Neon point lights)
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
                    float addSpec = pow(saturate(dot(surfN, addH)), specPower) * (0.28 + 0.48 * localSmoothness);
                    float3 addRadiance = addLight.color * addAtten;
                    addLighting += (pillowAlbedo * addNdotL + addSpec * (0.28 + fresnel * 1.05)) * addRadiance;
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
                float _BevelWidth;
                float _CornerRadius;
                float _ExtrudeDepth;
                float _BevelStrength;
                float _TileVariation;
                float _SpeckleStrength;
                float _Smoothness;
                float _FresnelStrength;
                float _CeilingStripIntensity;
                float _StripSpacing;
                float _AtriumHalfSize;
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
