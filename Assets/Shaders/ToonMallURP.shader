Shader "LetThemEat/ToonMallURP"
{
    Properties
    {
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint ("Twilight Shadow Tint", Color) = (0.32, 0.38, 0.52, 1)
        _HighlightBoost ("Highlight Boost", Range(1.0, 1.35)) = 1.12
        _RimDarken ("Comic Rim Darken", Range(0.0, 0.75)) = 0.34
        _RimPower ("Comic Rim Power", Range(1.0, 6.0)) = 2.6
        _EmissiveStrength ("Emissive Strength", Range(0.0, 2.0)) = 0.0
        _CavityAO ("Base Cavity AO", Range(0.0, 0.55)) = 0.22
        _BevelSheen ("Chunky Bevel Sheen", Range(0.0, 0.60)) = 0.16
        _WetSpecular ("Glossy Wet Specular", Range(0.0, 1.50)) = 0.0
        _MetallicSheen ("Brushed Brass & Steel Fresnel Sheen", Range(0.0, 1.0)) = 0.0
        _GlassReflectStreak ("Architectural Plate-Glass Reflection Streak", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _SrcBlend ("__src", Float) = 1.0
        [HideInInspector] _DstBlend ("__dst", Float) = 0.0
        [HideInInspector] _ZWrite ("__zw", Float) = 1.0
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
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShadowTint;
                float _HighlightBoost;
                float _RimDarken;
                float _RimPower;
                float _EmissiveStrength;
                float _CavityAO;
                float _BevelSheen;
                float _WetSpecular;
                float _MetallicSheen;
                float _GlassReflectStreak;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(Props)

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
                float  localY      : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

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
                OUT.localY = IN.positionOS.y;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float4 baseColor = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float ndotv = saturate(dot(N, V));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float shadowAtten = mainLight.shadowAttenuation;

                float ndotl = dot(N, L) * shadowAtten;

                // 3-step stylized Zombieville 3D x Minigore toon ramp with grounded cast shadow contrast
                float bandMid = smoothstep(0.06, 0.14, ndotl);
                float bandHi  = smoothstep(0.52, 0.60, ndotl);

                float3 ambientBounce = SampleSH(N) * 0.34;
                float3 shadowFill = (_ShadowTint.rgb + ambientBounce) * lerp(0.76, 1.0, shadowAtten);
                float3 keyColor = mainLight.color.rgb;

                float3 midLit = lerp(shadowFill, keyColor * 0.90 + shadowFill * 0.20, bandMid);
                float3 lighting = lerp(midLit, keyColor * _HighlightBoost, bandHi);

                // Subtle base / underside cavity ambient occlusion for chunky 3D sculpted depth
                float hemiAO = saturate(N.y * 0.5 + 0.68);
                float baseGrad = saturate(IN.localY + 0.62);
                float cavityFactor = lerp(1.0 - _CavityAO, 1.0, hemiAO * lerp(0.72, 1.0, baseGrad));

                // Warm upward-facing mall skylight lift for crisp floor/character separation
                float skyLift = saturate(N.y * 0.5 + 0.5) * lerp(0.48, 1.0, shadowAtten);
                lighting = (lighting + float3(0.06, 0.058, 0.052) * skyLift) * cavityFactor;

                float3 shaded = baseColor.rgb * lighting;

                // Soft chunky vinyl/metallic bevel catchlight along smooth organic & chamfered curves
                float3 H = normalize(L + V);
                float ndoth = saturate(dot(N, H));
                float bevelSpec = (pow(ndoth, 20.0) * 0.80 + pow(ndoth, 56.0) * 0.35) * _BevelSheen * shadowAtten * saturate(1.0 - _EmissiveStrength);
                shaded += keyColor * bevelSpec * 0.46;

                // Brushed Brass & Satin Stainless Steel Anisotropic-Feel Metallic Fresnel Sheen (Spec 027)
                if (_MetallicSheen > 0.001)
                {
                    float3 R = reflect(-V, N);
                    float metalFresnel = 0.25 + 0.75 * pow(1.0 - ndotv, 3.4);
                    // Anisotropic-feel stretched specular lobe along horizontal brushed metal grain
                    float3 tangentDir = normalize(abs(N.y) < 0.92 ? cross(N, float3(0.0, 1.0, 0.0)) : float3(1.0, 0.0, 0.0));
                    float tdoth = dot(tangentDir, H);
                    float anisoLobe = pow(saturate(sqrt(max(0.0, 1.0 - tdoth * tdoth))), 28.0) * saturate(ndoth * 1.25);
                    float tightSpec = pow(ndoth, 64.0) * 0.90 + pow(ndoth, 18.0) * 0.38;
                    float3 metalTint = lerp(baseColor.rgb, float3(1.00, 0.97, 0.90), 0.48);
                    float3 skyRefl = lerp(float3(0.62, 0.66, 0.74), float3(0.96, 0.97, 1.00), saturate(R.y * 0.5 + 0.5));
                    float brushRipple = 0.92 + 0.08 * sin((IN.positionWS.x + IN.positionWS.z) * 24.0 + IN.positionWS.y * 8.0);
                    float metalLit = lerp(0.52, 1.0, shadowAtten);
                    shaded = lerp(shaded, shaded * 0.78 + baseColor.rgb * skyRefl * 0.42, _MetallicSheen * 0.55);
                    shaded += metalTint * (tightSpec * 0.55 + anisoLobe * 0.42) * _MetallicSheen * metalLit * brushRipple;
                    shaded += skyRefl * metalTint * (metalFresnel * 0.32 * _MetallicSheen);
                }

                // Glossy wet-specular highlight (used for persistent wet crimson blood puddles & footprints!)
                if (_WetSpecular > 0.001)
                {
                    float wetTight = pow(ndoth, 68.0) * _WetSpecular * (0.45 + 0.55 * shadowAtten);
                    float wetBroad = pow(ndoth, 18.0) * _WetSpecular * 0.22 * (0.50 + 0.50 * shadowAtten);
                    float wetFres = pow(1.0 - ndotv, 3.2) * _WetSpecular * 0.24;
                    float3 wetTint = lerp(keyColor, float3(1.0, 0.92, 0.94), 0.35);
                    shaded += wetTint * (wetTight * 0.85 + wetBroad + wetFres);
                }

                // Subtle dark comic Fresnel silhouette edge darkening (reduced on brushed metal & architectural glass)
                float fresnel = pow(1.0 - ndotv, _RimPower);
                float inkSuppress = saturate(1.0 - _EmissiveStrength) * saturate(1.0 - _MetallicSheen * 0.65) * saturate(1.0 - _GlassReflectStreak);
                float rimMask = smoothstep(0.45, 0.78, fresnel) * inkSuppress;
                float3 comicInkTint = shaded * (1.0 - _RimDarken) * float3(0.68, 0.74, 0.88);
                shaded = lerp(shaded, comicInkTint, rimMask);

                // Realistic Architectural Plate-Glass Diagonal Sky-Reflection Glint Streaks & Fresnel Rim (Spec 027)
                float outAlpha = baseColor.a;
                if (_GlassReflectStreak > 0.001)
                {
                    float3 R = reflect(-V, N);
                    float glassFresnel = 0.08 + 0.92 * pow(1.0 - ndotv, 3.0);
                    float diagCoord = (IN.positionWS.x + IN.positionWS.z) * 0.28 + IN.positionWS.y * 0.44 + dot(R, float3(0.45, 0.65, 0.55)) * 1.35;
                    float bandA = frac(diagCoord * 0.55);
                    float bandB = frac(diagCoord * 0.55 + 0.23);
                    float streakPrimary = smoothstep(0.06, 0.14, bandA) * (1.0 - smoothstep(0.18, 0.26, bandA));
                    float streakSecondary = smoothstep(0.04, 0.09, bandB) * (1.0 - smoothstep(0.11, 0.16, bandB)) * 0.62;
                    float streak = saturate(streakPrimary + streakSecondary) * _GlassReflectStreak;

                    float glassSpec = pow(ndoth, 72.0) * 0.95 + pow(ndoth, 18.0) * 0.24;
                    float3 skyAqua = lerp(float3(0.70, 0.90, 0.99), float3(0.98, 0.99, 1.00), saturate(R.y * 0.65 + 0.45));
                    shaded = lerp(shaded, skyAqua * 0.88, saturate(glassFresnel * 0.55 * _GlassReflectStreak));
                    shaded += skyAqua * (streak * 0.52 + glassSpec * 0.42 * _GlassReflectStreak);
                    shaded += float3(0.92, 0.98, 1.00) * (glassFresnel * 0.36 * _GlassReflectStreak);
                    outAlpha = saturate(baseColor.a + (glassFresnel * 0.34 + streak * 0.26) * _GlassReflectStreak);
                }

                // Optional emissive override for neon mall signs, reticles, and muzzle flashes
                float emissiveMix = saturate(_EmissiveStrength);
                float3 finalColor = lerp(shaded, baseColor.rgb * (1.0 + _EmissiveStrength * 0.55), emissiveMix);

                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, outAlpha);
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
                float4 _ShadowTint;
                float _HighlightBoost;
                float _RimDarken;
                float _RimPower;
                float _EmissiveStrength;
                float _CavityAO;
                float _BevelSheen;
                float _WetSpecular;
                float _MetallicSheen;
                float _GlassReflectStreak;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(Props)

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
