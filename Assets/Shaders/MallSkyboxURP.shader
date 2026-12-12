Shader "LetThemEat/MallSkyboxURP"
{
    Properties
    {
        _BiomeIndex ("Biome Index (0=Classic,1=BlackFriday,2=Flooded,3=Backrooms)", Float) = 0.0
        _SkyHorizonColor ("Sky Horizon Color", Color) = (0.847, 0.816, 0.761, 1.0)
        _SkyMidColor ("Sky Mid Color", Color) = (0.557, 0.773, 0.949, 1.0)
        _SkyZenithColor ("Sky Zenith Color", Color) = (0.784, 0.894, 1.000, 1.0)
        _CeilingBounceColor ("Ceiling Soffit Bounce Color", Color) = (0.890, 0.862, 0.810, 1.0)
        _MullionColor ("Skylight Truss Grid Color", Color) = (0.440, 0.465, 0.505, 1.0)
        _CloudColor ("Cloud / Accent Glow Color", Color) = (1.000, 0.985, 0.940, 1.0)
        _SunDir ("Sun Direction", Vector) = (0.36, 0.78, 0.51, 0.0)
        _CloudSpeed ("Cloud Drift Speed", Float) = 0.016
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "MallSkyboxPass"
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _BiomeIndex;
                float4 _SkyHorizonColor;
                float4 _SkyMidColor;
                float4 _SkyZenithColor;
                float4 _CeilingBounceColor;
                float4 _MullionColor;
                float4 _CloudColor;
                float4 _SunDir;
                float _CloudSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS      : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm3(float2 p)
            {
                float v = 0.0;
                float amp = 0.52;
                v += ValueNoise(p) * amp;
                p = p * 2.04 + float2(17.1, 31.7);
                amp *= 0.5;
                v += ValueNoise(p) * amp;
                p = p * 2.07 + float2(52.3, 11.4);
                amp *= 0.5;
                v += ValueNoise(p) * amp;
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 dir = normalize(IN.dirOS);
                float y = dir.y;
                float t = _Time.y;

                // Warm architectural plaster/soffit bounce below the horizon (never cold black!)
                if (y < 0.0)
                {
                    float downT = saturate(-y * 2.4);
                    float3 lowerCol = lerp(_SkyHorizonColor.rgb, _CeilingBounceColor.rgb * 0.84, downT);
                    return half4(lowerCol, 1.0);
                }

                float3 sunDir = normalize(_SunDir.xyz + float3(0.0, 0.0001, 0.0));
                float sunDot = saturate(dot(dir, sunDir));
                float2 domeUV = dir.xz / max(0.14, y + 0.11);

                // =========================================================================
                // STAGE 4 — BACKROOMS WING: Endless Acoustic Drop-Ceiling & Fluorescent Bays
                // =========================================================================
                if (_BiomeIndex >= 2.5)
                {
                    float2 ceilUV = dir.xz / max(0.08, y + 0.04);
                    float2 tileCoord = ceilUV * 0.92;
                    float2 tileId = floor(tileCoord);
                    float2 tileF = frac(tileCoord);

                    // Mineral-fiber acoustic tile stipple & subtle per-tile warm tonal variation
                    float tileRand = Hash21(tileId);
                    float stipple = ValueNoise(tileCoord * 16.0) * 0.065;
                    float3 tileBase = lerp(_SkyMidColor.rgb, _SkyZenithColor.rgb, tileRand * 0.65) - stipple;

                    // Metallic T-bar ceiling grid lines
                    float gridEdgeX = min(tileF.x, 1.0 - tileF.x);
                    float gridEdgeY = min(tileF.y, 1.0 - tileF.y);
                    float tbarMask = 1.0 - smoothstep(0.025, 0.055, min(gridEdgeX, gridEdgeY));

                    // Recessed sodium-yellow fluorescent panel bays on a regular 3x2 architectural rhythm
                    float bayX = fmod(abs(tileId.x) + 0.5, 3.0);
                    float bayY = fmod(abs(tileId.y) + 0.5, 2.0);
                    float isLightTile = step(bayX, 0.95) * step(bayY, 0.95);
                    float panelInset = smoothstep(0.08, 0.14, gridEdgeX) * smoothstep(0.08, 0.14, gridEdgeY);

                    // Subtle nostalgic fluorescent hum flicker on occasional bays
                    float buzzSeed = Hash21(tileId + float2(7.3, 19.1));
                    float buzz = (buzzSeed > 0.86) ? (0.86 + 0.14 * sin(t * 28.0 + buzzSeed * 40.0)) : 1.0;
                    float3 panelGlow = _CloudColor.rgb * (1.18 * buzz);

                    float3 ceilCol = lerp(tileBase, panelGlow, isLightTile * panelInset);
                    ceilCol = lerp(ceilCol, _MullionColor.rgb, tbarMask * 0.85);

                    // Warm sodium indoor distance haze near the horizon so the ceiling dissolves naturally
                    float horizonHaze = 1.0 - smoothstep(0.02, 0.24, y);
                    float3 finalBackrooms = lerp(ceilCol, _SkyHorizonColor.rgb, horizonHaze);
                    return half4(finalBackrooms, 1.0);
                }

                // =========================================================================
                // STAGE 2 — BLACK FRIDAY: Cozy Winter Twilight Sky + Golden Fairy-Light Glow
                // =========================================================================
                if (_BiomeIndex >= 0.5 && _BiomeIndex < 1.5)
                {
                    float gradMid = smoothstep(0.0, 0.38, y);
                    float gradTop = smoothstep(0.30, 0.90, y);
                    float3 sky = lerp(_SkyHorizonColor.rgb, _SkyMidColor.rgb, gradMid);
                    sky = lerp(sky, _SkyZenithColor.rgb, gradTop);

                    // Soft twilight drifting clouds
                    float2 cloudUV = domeUV * 0.32 + float2(t * _CloudSpeed * 0.7, t * _CloudSpeed * 0.35);
                    float clouds = smoothstep(0.46, 0.78, Fbm3(cloudUV));
                    float3 duskCloudTint = lerp(_SkyHorizonColor.rgb * 1.15, _CloudColor.rgb * 0.45, 0.35);
                    sky = lerp(sky, duskCloudTint, clouds * 0.34 * smoothstep(0.05, 0.35, y));

                    // Crisp twinkling winter stars / fairy-light glints visible through the skylight
                    float2 starGrid = floor(domeUV * 14.0);
                    float2 starF = frac(domeUV * 14.0) - 0.5;
                    float starChance = Hash21(starGrid);
                    float starBright = step(0.955, starChance);
                    float starDist = length(starF);
                    float twinkle = 0.55 + 0.45 * sin(t * (2.6 + starChance * 4.0) + starChance * 60.0);
                    float starDot = smoothstep(0.16, 0.02, starDist) * starBright * twinkle * smoothstep(0.15, 0.45, y);
                    sky += float3(1.0, 0.94, 0.78) * starDot * 0.95;

                    // Overhead skylight steel trusses + warm golden holiday fairy-light rim glow!
                    float2 trussCell = abs(frac(domeUV * 0.42) - 0.5);
                    float mainTruss = 1.0 - smoothstep(0.022, 0.048, min(trussCell.x, trussCell.y));
                    float2 fineCell = abs(frac(domeUV * 1.68) - 0.5);
                    float fineMullion = 1.0 - smoothstep(0.015, 0.036, min(fineCell.x, fineCell.y));
                    float roofMask = smoothstep(0.10, 0.32, y);

                    // Fairy-light golden beading along major skylight trusses
                    float beadPos = abs(frac((domeUV.x + domeUV.y) * 3.4) - 0.5);
                    float fairyGlow = (1.0 - smoothstep(0.025, 0.085, min(trussCell.x, trussCell.y)))
                                    * (0.55 + 0.45 * smoothstep(0.32, 0.05, beadPos))
                                    * (0.85 + 0.15 * sin(t * 4.5 + domeUV.x * 6.0));

                    sky = lerp(sky, _MullionColor.rgb * 0.65, fineMullion * 0.24 * roofMask);
                    sky = lerp(sky, _MullionColor.rgb * 0.52, mainTruss * 0.62 * roofMask);
                    sky += _CloudColor.rgb * fairyGlow * 0.42 * roofMask;

                    // Warm golden-plum cornice soffit bounce near horizon
                    float cornice = 1.0 - smoothstep(0.0, 0.14, y);
                    sky = lerp(sky, lerp(_SkyHorizonColor.rgb, _CloudColor.rgb * 0.62, 0.22), cornice * 0.72);
                    return half4(sky, 1.0);
                }

                // =========================================================================
                // STAGE 3 — FLOODED MALL: Overcast Stormy Misty Teal Skylight
                // =========================================================================
                if (_BiomeIndex >= 1.5 && _BiomeIndex < 2.5)
                {
                    float gradMid = smoothstep(0.0, 0.42, y);
                    float gradTop = smoothstep(0.35, 0.92, y);
                    float3 sky = lerp(_SkyHorizonColor.rgb, _SkyMidColor.rgb, gradMid);
                    sky = lerp(sky, _SkyZenithColor.rgb, gradTop);

                    // Heavy layered stormy overcast cloud deck
                    float2 stormUV1 = domeUV * 0.36 + float2(t * _CloudSpeed * 1.25, t * _CloudSpeed * 0.45);
                    float2 stormUV2 = domeUV * 0.72 - float2(t * _CloudSpeed * 0.65, t * _CloudSpeed * 0.30);
                    float c1 = Fbm3(stormUV1);
                    float c2 = Fbm3(stormUV2);
                    float storm = saturate(c1 * 0.68 + c2 * 0.42);
                    float3 darkCloud = _SkyZenithColor.rgb * 0.76;
                    float3 paleBreak = _SkyHorizonColor.rgb * 1.18;
                    sky = lerp(sky, lerp(darkCloud, paleBreak, smoothstep(0.38, 0.76, storm)), 0.58 * smoothstep(0.04, 0.30, y));

                    // Soft diffused daylight shafts through cloud breaks
                    float shaft = pow(sunDot, 5.0) * (0.45 + 0.55 * smoothstep(0.45, 0.80, c1));
                    sky += float3(0.76, 0.90, 0.92) * shaft * 0.28;

                    // Weathered architectural skylight truss grid
                    float2 trussCell = abs(frac(domeUV * 0.44) - 0.5);
                    float mainTruss = 1.0 - smoothstep(0.024, 0.050, min(trussCell.x, trussCell.y));
                    float2 fineCell = abs(frac(domeUV * 1.76) - 0.5);
                    float fineMullion = 1.0 - smoothstep(0.014, 0.034, min(fineCell.x, fineCell.y));
                    float roofMask = smoothstep(0.10, 0.30, y);

                    sky = lerp(sky, _MullionColor.rgb, fineMullion * 0.26 * roofMask);
                    sky = lerp(sky, _MullionColor.rgb * 0.82, mainTruss * 0.62 * roofMask);

                    // Misty slate-teal horizon soffit blend
                    float cornice = 1.0 - smoothstep(0.0, 0.14, y);
                    sky = lerp(sky, _SkyHorizonColor.rgb, cornice * 0.75);
                    return half4(sky, 1.0);
                }

                // =========================================================================
                // STAGE 1 — CLASSIC 90s MALL: Warm Sunlit Daylight Mall Glass-Atrium Skylight
                // =========================================================================
                {
                    float gradMid = smoothstep(0.0, 0.36, y);
                    float gradTop = smoothstep(0.32, 0.92, y);
                    float3 sky = lerp(_SkyHorizonColor.rgb, _SkyMidColor.rgb, gradMid);
                    sky = lerp(sky, _SkyZenithColor.rgb, gradTop);

                    // Warm sunlit glow & soft solar bloom through skylight glass
                    float sunGlow = pow(sunDot, 10.0) * 0.38 + pow(sunDot, 64.0) * 0.42;
                    sky += float3(1.00, 0.95, 0.82) * sunGlow;

                    // Soft drifting white-cream daylight clouds
                    float2 cloudUV1 = domeUV * 0.30 + float2(t * _CloudSpeed, t * _CloudSpeed * 0.42);
                    float2 cloudUV2 = domeUV * 0.58 + float2(t * _CloudSpeed * 0.55, -t * _CloudSpeed * 0.25);
                    float cloudDensity = Fbm3(cloudUV1) * 0.68 + Fbm3(cloudUV2) * 0.32;
                    float cloudMask = smoothstep(0.47, 0.78, cloudDensity) * smoothstep(0.06, 0.32, y);
                    float3 sunlitCloud = lerp(float3(0.95, 0.96, 0.98), _CloudColor.rgb, 0.65 + 0.35 * sunDot);
                    sky = lerp(sky, sunlitCloud, cloudMask * 0.72);

                    // Overhead architectural steel skylight truss grid + glass glazing mullions
                    float2 trussCell = abs(frac(domeUV * 0.42) - 0.5);
                    float mainTruss = 1.0 - smoothstep(0.022, 0.048, min(trussCell.x, trussCell.y));
                    float2 fineCell = abs(frac(domeUV * 1.68) - 0.5);
                    float fineMullion = 1.0 - smoothstep(0.012, 0.030, min(fineCell.x, fineCell.y));
                    float roofMask = smoothstep(0.11, 0.32, y);

                    // Warm sunlit cream specular bounce on the steel trusses
                    float3 litTruss = lerp(_MullionColor.rgb, _CeilingBounceColor.rgb, 0.32);
                    sky = lerp(sky, litTruss * 1.06, fineMullion * 0.22 * roofMask);
                    sky = lerp(sky, litTruss * 0.84, mainTruss * 0.52 * roofMask);

                    // Warm golden-cream ceiling-soffit cornice bounce near the horizon
                    float cornice = 1.0 - smoothstep(0.0, 0.16, y);
                    sky = lerp(sky, _CeilingBounceColor.rgb, cornice * 0.76);

                    return half4(sky, 1.0);
                }
            }
            ENDHLSL
        }
    }

    Fallback Off
}
