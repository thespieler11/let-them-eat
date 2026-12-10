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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShadowTint;
                float _HighlightBoost;
                float _RimDarken;
                float _RimPower;
                float _EmissiveStrength;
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
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float4 baseColor = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);

                float ndotl = dot(N, L) * mainLight.shadowAttenuation;

                // 3-step stylized toon ramp: cool twilight shadow -> midtone -> warm key highlight
                float bandMid = smoothstep(0.08, 0.14, ndotl);
                float bandHi  = smoothstep(0.54, 0.60, ndotl);

                float3 ambientBounce = SampleSH(N) * 0.35;
                float3 shadowFill = _ShadowTint.rgb + ambientBounce;
                float3 keyColor = mainLight.color.rgb;

                float3 midLit = lerp(shadowFill, keyColor * 0.88 + shadowFill * 0.22, bandMid);
                float3 lighting = lerp(midLit, keyColor * _HighlightBoost, bandHi);

                // Subtle upward-facing twilight skylight lift for crisp floor/character separation
                float skyLift = saturate(N.y * 0.5 + 0.5);
                lighting += float3(0.04, 0.05, 0.08) * skyLift;

                float3 shaded = baseColor.rgb * lighting;

                // Subtle dark comic Fresnel silhouette edge darkening (Zombieville 3D arcade look)
                float fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                float rimMask = smoothstep(0.45, 0.78, fresnel) * saturate(1.0 - _EmissiveStrength);
                float3 comicInkTint = shaded * (1.0 - _RimDarken) * float3(0.68, 0.74, 0.88);
                shaded = lerp(shaded, comicInkTint, rimMask);

                // Optional emissive override for neon mall signs, reticles, and muzzle flashes
                float emissiveMix = saturate(_EmissiveStrength);
                float3 finalColor = lerp(shaded, baseColor.rgb * (1.0 + _EmissiveStrength * 0.55), emissiveMix);

                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, baseColor.a);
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
