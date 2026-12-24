Shader "Mansion/AntiqueWindowGlass"
{
    Properties
    {
        _GlassTint ("Glass Body Tint", Color) = (0.48, 0.54, 0.58, 1.0)
        _DustColor ("Aged Edge Dust / Grime Color", Color) = (0.56, 0.54, 0.48, 1.0)
        _SpecColor ("Glass Reflection Highlight Color", Color) = (0.94, 0.96, 1.0, 1.0)
        _ClearOpacity ("Center Glass Opacity", Range(0.05, 0.85)) = 0.22
        _DustOpacity ("Dusty Edge / Frost Opacity", Range(0.15, 0.98)) = 0.68
        _EdgeFrostWidth ("Per-Pane Edge Dust Width", Range(0.05, 0.45)) = 0.24
        _EdgeFrostStrength ("Per-Pane Edge Dust Strength", Range(0.0, 1.5)) = 0.92
        _CloudGrimeStrength ("Surface Smudge / Condensation Haze", Range(0.0, 1.2)) = 0.58
        _RippleStrength ("Hand-Blown Glass Normal Waviness", Range(0.0, 0.12)) = 0.028
        _ReflectionStrength ("Environment / Room Reflection", Range(0.0, 2.0)) = 0.78
        _FresnelPower ("Fresnel Grazing Sharpness", Range(1.2, 6.0)) = 2.8
        _GlossClear ("Clear Glass Specular Sharpness", Range(24.0, 384.0)) = 160.0
        _SpecStrength ("Specular Glint Intensity", Range(0.0, 3.0)) = 1.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+5"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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
                float3 posOS      : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float3 viewDirWS  : TEXCOORD3;
                float2 uv         : TEXCOORD4;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _GlassTint;
                half4 _DustColor;
                half4 _SpecColor;
                float _ClearOpacity;
                float _DustOpacity;
                float _EdgeFrostWidth;
                float _EdgeFrostStrength;
                float _CloudGrimeStrength;
                float _RippleStrength;
                float _ReflectionStrength;
                float _FresnelPower;
                float _GlossClear;
                float _SpecStrength;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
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

            float Fbm4(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += amp * ValueNoise(p);
                    p = p * 2.03 + float2(17.1, 31.7);
                    amp *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.posWS = posWS;
                OUT.posOS = IN.positionOS.xyz;
                OUT.normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.viewDirWS = normalize(_WorldSpaceCameraPos - posWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                float3 V = normalize(IN.viewDirWS);
                float3 baseN = normalize(IN.normalWS) * (facing >= 0 ? 1.0 : -1.0);

                // World-consistent 2D surface coordinates along the glass plane (works seamlessly regardless of wall yaw!)
                float2 planeCoord = abs(baseN.x) > 0.5
                    ? float2(IN.posWS.z, IN.posWS.y)
                    : float2(IN.posWS.x, IN.posWS.y);

                // 1. Subtle 1950s hand-blown glass waviness (perturbs normal gently so specular & probe reflections shimmer organically)
                float2 rippleUv = planeCoord * 3.8;
                float rH0 = Fbm4(rippleUv);
                float rHx = Fbm4(rippleUv + float2(0.08, 0.0));
                float rHy = Fbm4(rippleUv + float2(0.0, 0.08));
                float3 tangentApprox = normalize(cross(abs(baseN.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0), baseN));
                float3 bitangentApprox = normalize(cross(baseN, tangentApprox));
                float3 N = normalize(baseN + (tangentApprox * (rHx - rH0) + bitangentApprox * (rHy - rH0)) * (_RippleStrength * 14.0));

                // 2. Aged Mansion Edge Dust + Organic Condensation Vignette (matches Blender frosted dusty pane borders!)
                float2 uvFrac = frac(IN.uv);
                float distToUvEdge = min(min(uvFrac.x, 1.0 - uvFrac.x), min(uvFrac.y, 1.0 - uvFrac.y));
                float cornerBoost = saturate(1.0 - length(uvFrac - 0.5) * 1.45);
                float rawEdgeBand = 1.0 - smoothstep(0.0, max(0.02, _EdgeFrostWidth), distToUvEdge);

                // Multi-scale organic dust, smoky haze, & delicate vertical rain/condensation streaks
                float dustLarge = Fbm4(planeCoord * 2.4 + float2(3.1, 7.4));
                float dustFine  = Fbm4(planeCoord * 9.5 + float2(11.3, 2.7));
                float streaks   = Fbm4(float2(planeCoord.x * 16.0, planeCoord.y * 2.2));

                // Break up the uniform UV border organically with FBM dust patches so edges look truly hand-aged
                float edgeDust = saturate(rawEdgeBand * (0.58 + 0.72 * dustLarge) + (1.0 - cornerBoost) * 0.18 * dustFine) * _EdgeFrostStrength;
                float centerSmudge = smoothstep(0.36, 0.84, dustLarge * 0.65 + streaks * 0.35) * _CloudGrimeStrength;
                float dustMask = saturate(max(edgeDust, centerSmudge * 0.72) + dustFine * 0.14);

                // 3. Fresnel & Real Environment Reflection (samples Floor 1/2 Mansion Reflection Probe!)
                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, _FresnelPower);
                float3 R = reflect(-V, N);
                // Dusty patches scatter reflections (higher mip / rougher), clean center stays crisp & glossy!
                float reflMip = lerp(1.0, 5.5, dustMask);
                half4 envSample = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, R, reflMip);
                half3 envRefl = DecodeHDREnvironment(envSample, unity_SpecCube0_HDR);

                // 4. Real URP Forward+ Lighting (Chandelier, Sconces, Candelabra, Player Flashlight!)
                half3 diffLight = half3(0.14, 0.16, 0.19); // subtle cool moonlit ambient base
                half3 specTotal = half3(0.0, 0.0, 0.0);
                float gloss = lerp(_GlossClear, 18.0, dustMask);
                float specScale = lerp(_SpecStrength, _SpecStrength * 0.25, dustMask);

                Light mainLt = GetMainLight();
                {
                    float ndl = saturate(dot(N, mainLt.direction)) * 0.55 + 0.25;
                    diffLight += mainLt.color * (ndl * 0.45);
                    float3 H = normalize(mainLt.direction + V);
                    specTotal += mainLt.color * (pow(saturate(dot(N, H)), gloss) * specScale);
                }

                #ifdef _ADDITIONAL_LIGHTS
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS.xy);
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.posWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lt = GetAdditionalLight(lightIndex, IN.posWS);
                    float atten = lt.distanceAttenuation * lt.shadowAttenuation;
                    float ndl = saturate(dot(N, lt.direction)) * 0.70 + 0.18;
                    diffLight += lt.color * (ndl * atten * 0.85);
                    float3 H = normalize(lt.direction + V);
                    float sp = pow(saturate(dot(N, H)), gloss) + pow(saturate(dot(N, H)), 24.0) * 0.16;
                    specTotal += lt.color * (sp * atten * specScale);
                LIGHT_LOOP_END
                #endif

                // 5. Final Aged Glass Composite: misty cool glass body + dusty frosted edges + room reflections + specular glints
                half3 clearBody = _GlassTint.rgb * (0.28 + diffLight * 0.55);
                half3 dustyBody = _DustColor.rgb * (0.34 + diffLight * 0.92);
                half3 baseCol = lerp(clearBody, dustyBody, dustMask);

                // Add grazing Fresnel environment reflection (stronger on clean glass, muted on thick dust)
                float reflFactor = (0.14 + 0.78 * fresnel) * lerp(1.0, 0.30, dustMask) * _ReflectionStrength;
                half3 finalCol = baseCol + envRefl * reflFactor + specTotal * _SpecColor.rgb;

                // Alpha: translucent in the middle (shows moonlit sky parallax!), frosted & cloudy around dusty pane borders!
                float alpha = saturate(lerp(_ClearOpacity, _DustOpacity, dustMask) + fresnel * 0.24);
                return half4(finalCol, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
