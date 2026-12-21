Shader "Mansion/LiquidWobble"
{
    Properties
    {
        _SideColor ("Deep Wine Body Color", Color) = (0.28, 0.012, 0.035, 1.0)
        _SurfaceColor ("Liquid Top Surface Color", Color) = (0.46, 0.025, 0.06, 1.0)
        _RimGlowColor ("Backlight Ruby Transmission", Color) = (0.72, 0.04, 0.09, 1.0)
        _MeniscusColor ("Meniscus Edge Highlight", Color) = (0.85, 0.12, 0.18, 1.0)
        _MeniscusWidth ("Meniscus Band Thickness", Range(0.001, 0.015)) = 0.0045
        _GlossPower ("Liquid Surface Gloss", Range(16.0, 256.0)) = 120.0
        _SpecStrength ("Surface Specular Strength", Range(0.0, 3.0)) = 1.35

        // Driven per-instance via MaterialPropertyBlock by MansionLiquidWobble.cs
        _PivotWS ("Liquid Center World Pos", Vector) = (0, 0, 0, 0)
        _FillWorldY ("Liquid Fill World Y", Float) = 0.0
        _WobbleX ("Slosh Tilt X", Float) = 0.0
        _WobbleZ ("Slosh Tilt Z", Float) = 0.0
        _SloshEnergy ("Current Slosh Ripple Energy", Float) = 0.0
    }

    SubShader
    {
        // Renders in Opaque Geometry+10 so URP's _CameraOpaqueTexture captures the sloshing ruby wine
        // BEFORE Mansion/CrystalGlass renders on top with real screen-space optical refraction!
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry+10"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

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
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 viewDirWS  : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _SideColor;
                half4 _SurfaceColor;
                half4 _RimGlowColor;
                half4 _MeniscusColor;
                float _MeniscusWidth;
                float _GlossPower;
                float _SpecStrength;
                float4 _PivotWS;
                float _FillWorldY;
                float _WobbleX;
                float _WobbleZ;
                float _SloshEnergy;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.posWS = posWS;
                OUT.normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.viewDirWS = normalize(_WorldSpaceCameraPos - posWS);
                return OUT;
            }

            half4 frag(Varyings IN, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float3 rel = IN.posWS - _PivotWS.xyz;

                // Dynamic capillary wave ripple across liquid surface when sloshing
                float rDist = length(rel.xz);
                float ripple = sin(rDist * 140.0 - _Time.y * 14.0) * 0.0016 * saturate(_SloshEnergy)
                             + sin((rel.x * 95.0 - rel.z * 80.0) + _Time.y * 11.0) * 0.0012 * saturate(_SloshEnergy);

                // Gravity-leveled + spring-sloshed liquid surface height (negative = submerged wine, positive = empty air)
                float planeOffset = rel.x * _WobbleX + rel.z * _WobbleZ + ripple;
                float signedH = (IN.posWS.y - _FillWorldY) + planeOffset;

                // Clip everything above the tilted gravity liquid plane!
                clip(-signedH);

                // Compute surface normal:
                // - Back faces exposed by the clip act as the glossy tilted liquid TOP surface!
                // - Front faces show the curved wine body hugging the inner glass wall!
                float3 tiltedTopN = normalize(float3(_WobbleX, 1.0, _WobbleZ));
                float3 N = isFrontFace ? normalize(IN.normalWS) : tiltedTopN;
                float3 V = normalize(IN.viewDirWS);

                // Real URP Forward+ lighting (Candelabra, Chandelier, Sconces, Player Flashlight!)
                half3 diffLight = half3(0.14, 0.08, 0.08);
                half3 specTotal = half3(0.0, 0.0, 0.0);

                Light mainLt = GetMainLight();
                {
                    float ndl = saturate(dot(N, mainLt.direction));
                    float3 H = normalize(mainLt.direction + V);
                    float sp = pow(saturate(dot(N, H)), _GlossPower);
                    diffLight += mainLt.color * (ndl * 0.55);
                    specTotal += mainLt.color * (sp * _SpecStrength);
                }

                #ifdef _ADDITIONAL_LIGHTS
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.posWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS.xy);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lt = GetAdditionalLight(lightIndex, IN.posWS);
                    float atten = lt.distanceAttenuation * lt.shadowAttenuation;
                    float ndl = saturate(dot(N, lt.direction));
                    float3 H = normalize(lt.direction + V);
                    float sp = pow(saturate(dot(N, H)), _GlossPower);
                    diffLight += lt.color * (ndl * atten * 0.95);
                    specTotal += lt.color * (sp * atten * _SpecStrength);
                LIGHT_LOOP_END
                #endif

                // Bright ruby meniscus line right where the liquid surface meets the glass wall!
                float meniscus = 1.0 - smoothstep(0.0, _MeniscusWidth, abs(signedH));
                float fresnel = pow(1.0 - saturate(dot(N, V)), 2.5);

                half3 col;
                if (isFrontFace)
                {
                    // Wine body seen through side of glass: deep burgundy core + warm glowing ruby edges under candlelight!
                    half3 body = _SideColor.rgb * (0.35 + diffLight * 1.15);
                    half3 rubyRim = _RimGlowColor.rgb * (fresnel * (0.40 + diffLight * 0.95));
                    col = body + rubyRim + _MeniscusColor.rgb * (meniscus * 0.45);
                }
                else
                {
                    // Exposed liquid top surface: richer ruby wine with glossy surface reflection + crisp meniscus edge!
                    half3 topCol = _SurfaceColor.rgb * (0.45 + diffLight * 1.25);
                    col = lerp(topCol, _MeniscusColor.rgb * (0.55 + diffLight * 0.8), meniscus * 0.65);
                    col += specTotal * 1.15;
                }

                // Subtle inner ruby glow so wine never collapses to flat charcoal in dim horror corners
                col += _SideColor.rgb * 0.16;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
