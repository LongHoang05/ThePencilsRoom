Shader "Mansion/CrystalGlass"
{
    Properties
    {
        _GlassColor ("Glass Optical Tint", Color) = (0.94, 0.96, 0.95, 1.0)
        _EdgeColor ("Dark Refractive Edge Color", Color) = (0.14, 0.16, 0.17, 1.0)
        _BodyDensity ("Glass Body Opacity / Absorption", Range(0.0, 0.98)) = 0.08
        _EdgeStrength ("Total Internal Reflection Edge Contrast", Range(0.0, 1.0)) = 0.72
        _RefractionStrength ("Screen Refraction Distortion", Range(0.0, 0.08)) = 0.030
        _ChromaticDispersion ("Crystal Chromatic Dispersion", Range(0.0, 0.005)) = 0.0014
        _FresnelPower ("Fresnel Rim Sharpness", Range(1.2, 6.0)) = 2.6
        _SpecColor ("Specular Highlight Color", Color) = (1.0, 0.96, 0.88, 1.0)
        _GlossPrimary ("Primary Specular Sharpness", Range(32.0, 512.0)) = 240.0
        _GlossSecondary ("Broad Vertical Sheen Sharpness", Range(6.0, 96.0)) = 26.0
        _SpecStrength ("Specular Highlight Intensity", Range(0.0, 4.0)) = 2.2
        _DustAmount ("Subtle Vintage Surface Dust", Range(0.0, 0.5)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+15"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        // Single UniversalForward pass so URP 17 NEVER skips it, writes depth cleanly for white hover outlines,
        // and performs true real-time Screen-Space Refraction + Dark Edge Total Internal Reflection + Forward+ Specular Glints!
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 viewDirWS  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _GlassColor;
                half4 _EdgeColor;
                half4 _SpecColor;
                float _BodyDensity;
                float _EdgeStrength;
                float _RefractionStrength;
                float _ChromaticDispersion;
                float _FresnelPower;
                float _GlossPrimary;
                float _GlossSecondary;
                float _SpecStrength;
                float _DustAmount;
            CBUFFER_END

            // Lightweight procedural vintage dust/micro-smudge noise for antique wine bottles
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

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.posWS = posWS;
                OUT.normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.viewDirWS = normalize(_WorldSpaceCameraPos - posWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);
                float3 normalVS = normalize(TransformWorldToViewDir(N));

                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, _FresnelPower);
                float sharpRim = pow(1.0 - ndotv, _FresnelPower * 1.9);

                // 1. Real optical screen-space refraction with subtle RGB crystal dispersion
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS.xy);
                float2 refractOff = normalVS.xy * _RefractionStrength * (0.30 + 0.70 * fresnel);
                float2 dispOff = normalVS.xy * _ChromaticDispersion * (0.35 + 0.65 * fresnel);

                half rCol = SampleSceneColor(saturate(screenUV + refractOff + dispOff)).r;
                half gCol = SampleSceneColor(saturate(screenUV + refractOff)).g;
                half bCol = SampleSceneColor(saturate(screenUV + refractOff - dispOff)).b;
                half3 bgRefracted = half3(rCol, gCol, bCol);

                // 2. Accumulate real indoor URP lighting (Candelabra, Chandelier, Sconces, Flashlight!)
                half3 specTotal = half3(0.0, 0.0, 0.0);
                half3 diffLight = half3(0.10, 0.095, 0.085);

                Light mainLt = GetMainLight();
                {
                    float3 H = normalize(mainLt.direction + V);
                    float ndh = saturate(dot(N, H));
                    float sp = pow(ndh, _GlossPrimary) + pow(ndh, _GlossSecondary) * 0.22;
                    specTotal += mainLt.color * (sp * _SpecStrength);
                    diffLight += mainLt.color * (saturate(dot(N, mainLt.direction)) * 0.45);
                }

                #ifdef _ADDITIONAL_LIGHTS
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.posWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lt = GetAdditionalLight(lightIndex, IN.posWS);
                    float atten = lt.distanceAttenuation * lt.shadowAttenuation;
                    float3 H = normalize(lt.direction + V);
                    float ndh = saturate(dot(N, H));
                    // Sharp pinpoint glint + broad vertical studio/candlelight reflection streak (matches bottle & goblet refs!)
                    float sp = pow(ndh, _GlossPrimary) * 1.15 + pow(ndh, _GlossSecondary) * 0.28;
                    specTotal += lt.color * (sp * atten * _SpecStrength);
                    diffLight += lt.color * (saturate(dot(N, lt.direction)) * atten * 0.75);
                LIGHT_LOOP_END
                #endif

                // Subtle studio-like vertical reflection band on smooth curved glass so glass silhouette reads clearly even from side angles!
                float3 R = reflect(-V, N);
                float vertBand = pow(saturate(1.0 - abs(R.y) * 1.35), 3.0) * pow(saturate(abs(R.x * 0.7 + R.z * 0.7)), 4.0);
                specTotal += diffLight * (vertBand * 0.35);

                // 3. Physically plausible optical body tint + DARK total-internal-reflection edge contour!
                //    - Clear wine glass (Photo 3): clear refracted center + unmistakable crisp dark grey/silver edges & stem!
                //    - Olive wine bottle (Photo 2): rich translucent dark olive-amber body + deep smoky olive edges + bright vertical reflection streaks!
                half3 solidGlassBody = _GlassColor.rgb * (0.24 + diffLight * 1.15);
                half3 tintedBg = bgRefracted * lerp(half3(1.0, 1.0, 1.0), _GlassColor.rgb, saturate(_BodyDensity + 0.15));
                half3 baseGlass = lerp(tintedBg, solidGlassBody, _BodyDensity);

                // Darken curved silhouette edges like real thick crystal/olive glass total internal reflection
                half3 darkEdge = lerp(baseGlass * _EdgeColor.rgb, _EdgeColor.rgb * (0.28 + diffLight * 0.45), 0.55);
                half3 glassCol = lerp(baseGlass, darkEdge, saturate(fresnel * _EdgeStrength));

                // Subtle razor-thin bright outer Fresnel sheen on the extreme grazing edge
                glassCol += _SpecColor.rgb * (sharpRim * 0.22 * (0.35 + diffLight));

                // Optional subtle antique dust veil on old wine bottles (like Photo 2!)
                if (_DustAmount > 0.001)
                {
                    float dustN = ValueNoise(IN.posWS.xz * 26.0 + IN.posWS.y * 18.0) * 0.65
                                + ValueNoise(IN.posWS.xy * 65.0) * 0.35;
                    float dustMask = smoothstep(0.45, 0.88, dustN) * _DustAmount;
                    half3 dustCol = half3(0.44, 0.42, 0.36) * (0.25 + diffLight * 0.9);
                    glassCol = lerp(glassCol, dustCol, dustMask);
                }

                // Add crisp HDR specular highlights on top
                half3 finalCol = glassCol + specTotal * _SpecColor.rgb;
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
