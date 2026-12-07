Shader "ThePencilRoom/URP_PaintRinseWater"
{
    Properties
    {
        _WaterColor   ("Clear Water Color", Color) = (0.62, 0.82, 0.88, 0.28)
        _DeepColor    ("Murky Pigment Color", Color) = (0.24, 0.36, 0.38, 0.84)
        _Murkiness    ("Paint Murkiness", Range(0, 1)) = 0.0
        _CircularMask ("Circular Basin (0=Rect, 1=Circle)", Range(0, 1)) = 0.0
        _Slosh        ("Slosh Tilt (X,Z) & Agitation (W)", Vector) = (0, 0, 0, 0)
        _DipCenter    ("Brush Dip UV", Vector) = (0.5, 0.5, 0, 0)
        _DipTime      ("Last Dip Time", Float) = -20.0
        _DipStrength  ("Dip Ripple Strength", Range(0, 2)) = 0.0
        _SpecPower    ("Specular Sharpness", Range(32, 512)) = 240.0
        _FresnelPower ("Fresnel Power", Range(1, 6)) = 3.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+5"
        }

        Pass
        {
            Name "ForwardLitStillWater"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  sloshCrest : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterColor;
                half4 _DeepColor;
                half  _Murkiness;
                half  _CircularMask;
                float4 _Slosh;
                float4 _DipCenter;
                float _DipTime;
                float _DipStrength;
                float _SpecPower;
                float _FresnelPower;
            CBUFFER_END

            // Completely glass-still at rest; ONLY creates ripples when dipped/scooped OR actively sloshing!
            float SampleDynamicHeight(float2 uv, float t)
            {
                float h = 0.0;

                // 1. Brief concentric splash ring when dipped or scooped
                float dt = t - _DipTime;
                if (_DipStrength > 0.001 && dt >= 0.0 && dt < 2.2)
                {
                    float dist = length(uv - _DipCenter.xy);
                    float env = exp(-dt * 2.1) * exp(-dist * 4.5);
                    h += sin(dist * 42.0 - dt * 15.0) * env * _DipStrength * 0.010;
                }

                // 2. Real-time inertial liquid sloshing (only active while ladle is moving/swaying!)
                float ag = _Slosh.w;
                if (ag > 0.001 || abs(_Slosh.x) > 0.0005 || abs(_Slosh.z) > 0.0005)
                {
                    float2 cUv = uv - 0.5;
                    // Physical tilted liquid plane climbing up the wall opposite acceleration
                    float tilt = cUv.x * _Slosh.x + cUv.y * _Slosh.z;
                    // Secondary capillary slosh ripples excited by agitation
                    float w1 = sin(cUv.x * 26.0 + t * 11.5) * cos(cUv.y * 22.0 - t * 9.5);
                    float w2 = sin(length(cUv) * 34.0 - t * 14.0);
                    h += tilt + (w1 * 0.65 + w2 * 0.35) * ag * 0.0045;
                }

                return h;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;
                float2 cUv = IN.uv - 0.5;
                float dynH = SampleDynamicHeight(IN.uv, _Time.y);
                // Clamp vertical slosh neatly inside the copper wall height so water never pokes out
                float tiltOffset = clamp(dynH, -0.014, 0.014);
                posOS.y += tiltOffset;

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normalize(normInputs.normalWS);
                OUT.uv = IN.uv;
                OUT.sloshCrest = saturate((cUv.x * _Slosh.x + cUv.y * _Slosh.z) * 42.0);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 uv = IN.uv;
                float2 cUv = uv - 0.5;
                float radialDist = length(cUv);

                // Clean smooth circular cutout when used inside a round bucket or copper ladle
                if (_CircularMask > 0.5 && radialDist > 0.5)
                    discard;

                // Perfectly flat water normal when untouched; sweeps & shimmers dynamically while sloshing or dipped!
                float eps = 0.014;
                float hC = SampleDynamicHeight(uv, t);
                float hX = SampleDynamicHeight(uv + float2(eps, 0.0), t);
                float hY = SampleDynamicHeight(uv + float2(0.0, eps), t);
                float2 grad = float2(hX - hC, hY - hC) / eps;

                // Realistic tiny concave meniscus where water clings to the square or circular wall
                float2 rectEdge = min(uv, 1.0 - uv);
                float minRectEdge = min(rectEdge.x, rectEdge.y);
                float minCircleEdge = max(0.0, 0.5 - radialDist);
                float minEdge = lerp(minRectEdge, minCircleEdge, _CircularMask);

                float meniscus = smoothstep(0.075, 0.0, minEdge);
                float2 edgeDir = normalize(cUv + 1e-4);
                grad -= edgeDir * meniscus * 0.14;

                float3 N = normalize(float3(-grad.x * 2.6, 1.0, -grad.y * 2.6));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Smooth mirror-like Fresnel reflection of the workshop overhead lighting
                half ndotv = saturate(dot(N, V));
                half fresnel = pow(1.0 - ndotv, _FresnelPower);

                Light mainLight = GetMainLight();
                float3 L1 = normalize(mainLight.direction + float3(0.0, 0.35, 0.0));
                float3 H1 = normalize(L1 + V);
                half spec1 = pow(saturate(dot(N, H1)), _SpecPower) * 1.15;

                // Soft overhead workshop fluorescent tube reflection across the water surface
                float3 L2 = normalize(float3(-0.20, 0.94, 0.28));
                float3 H2 = normalize(L2 + V);
                half spec2 = pow(saturate(dot(N, H2)), _SpecPower * 0.36) * 0.55;

                // Subtle white foam/crest glint along the rim where sloshing water surges highest!
                half crestSparkle = meniscus * IN.sloshCrest * saturate(_Slosh.w * 2.2) * 0.55;

                // Static gentle watercolor pigment density variation when water becomes murky
                float softPigment = lerp(0.88, 1.08, smoothstep(0.55, 0.0, radialDist));
                half depthMask = smoothstep(0.02, 0.22, minEdge);
                half3 clearCol = lerp(_WaterColor.rgb * 1.04, _WaterColor.rgb * 0.84, depthMask);
                half3 murkyCol = _DeepColor.rgb * softPigment;
                half3 bodyCol = lerp(clearCol, murkyCol, _Murkiness);

                // Clean glass reflection + crisp edge meniscus shine + slosh crest highlight
                half3 envReflect = half3(0.82, 0.90, 0.94) * (1.0 - _Murkiness * 0.45);
                half3 finalCol = lerp(bodyCol, envReflect, fresnel * 0.62);
                finalCol += half3(0.96, 0.99, 1.0) * (spec1 + spec2 + crestSparkle);
                finalCol += half3(0.38, 0.46, 0.50) * meniscus * 0.42;

                // Crystal-clear translucent when clean (~0.28..0.42), smoothly cloudy when paint washes off (~0.82)
                half baseAlpha = lerp(_WaterColor.a, _DeepColor.a, _Murkiness);
                half finalAlpha = saturate(baseAlpha + fresnel * 0.36 + (spec1 + spec2) * 0.55 + meniscus * 0.16 + crestSparkle * 0.35);

                return half4(finalCol, finalAlpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
