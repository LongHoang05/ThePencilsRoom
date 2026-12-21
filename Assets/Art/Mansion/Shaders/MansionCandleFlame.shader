Shader "Mansion/CandleFlame"
{
    Properties
    {
        _BaseBlueColor ("Base Blue Color", Color) = (0.18, 0.36, 1.0, 0.75)
        [HDR] _CoreColor ("Hot Core Color (HDR)", Color) = (2.8, 2.35, 1.55, 1.0)
        [HDR] _TipColor ("Flame Tip Color (HDR)", Color) = (2.1, 0.72, 0.10, 0.9)
        _FlickerSpeed ("Flicker Speed", Range(1.0, 14.0)) = 5.2
        _SwayAmount ("Horizontal Sway (m)", Range(0.0, 0.35)) = 0.14
        _StretchAmount ("Vertical Breath", Range(0.0, 0.25)) = 0.08
        _PhaseOffset ("Per-Candle Phase Offset", Float) = 0.0
        _WindBoost ("Dynamic Draft / Wind Boost", Range(0.0, 3.0)) = 0.0
        _Brightness ("Overall Brightness", Range(0.0, 2.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+30"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "CandleFlamePass"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 viewDirWS  : TEXCOORD1;
                float  height01   : TEXCOORD2;
                float  pulse      : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseBlueColor;
                half4 _CoreColor;
                half4 _TipColor;
                float _FlickerSpeed;
                float _SwayAmount;
                float _StretchAmount;
                float _PhaseOffset;
                float _WindBoost;
                float _Brightness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // Procedural teardrop mesh has local Y in [0..1] (0 = wick base, 1 = sharp tip)
                float h = saturate(IN.positionOS.y);
                float t = _Time.y * _FlickerSpeed + _PhaseOffset;

                // Dual-frequency organic sway; wick base (h=0) stays locked, upper flame dances naturally
                float windMul = 1.0 + _WindBoost * 1.45;
                float swayMask = pow(h, 1.45);
                float swayX = (sin(t * 1.37) * 0.65 + sin(t * 2.91 + 1.4) * 0.35) * _SwayAmount * windMul;
                float swayZ = (cos(t * 1.13 + 0.7) * 0.60 + sin(t * 2.53 + 2.1) * 0.40) * _SwayAmount * windMul;
                // Slight directional draft lean when wind boost is active
                swayX += _WindBoost * 0.16 * swayMask;

                float stretch = 1.0 + (sin(t * 2.15 + 0.5) * 0.6 + sin(t * 4.7) * 0.4) * _StretchAmount * windMul;

                float3 posOS = IN.positionOS.xyz;
                posOS.y *= stretch;
                posOS.x += swayX * swayMask;
                posOS.z += swayZ * swayMask;

                float3 posWS = TransformObjectToWorld(posOS);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.viewDirWS = normalize(_WorldSpaceCameraPos - posWS);
                OUT.height01 = h;
                OUT.pulse = 0.90 + 0.10 * sin(t * 3.4 + 0.8);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float h = IN.height01;

                // Physically-inspired candle flame vertical temperature gradient:
                // 0.00..0.18: faint blue oxygen zone -> 0.18..0.58: bright incandescent white-gold core -> 0.58..1.0: warm orange-amber tip
                half3 col = lerp(_BaseBlueColor.rgb, _CoreColor.rgb, smoothstep(0.04, 0.28, h));
                col = lerp(col, _TipColor.rgb, smoothstep(0.45, 0.88, h));

                // Soft glowing plasma silhouette (bright solid core, feathered luminous edge)
                float ndotv = abs(dot(normalize(IN.normalWS), normalize(IN.viewDirWS)));
                float edgeSoft = pow(saturate(ndotv), 0.65);

                // Inner hot core intensification
                float coreHot = smoothstep(0.08, 0.30, h) * (1.0 - smoothstep(0.48, 0.82, h));
                col += half3(0.55, 0.45, 0.25) * (coreHot * edgeSoft);

                // Alpha fade at wick base and pointed tip
                float baseFade = smoothstep(0.0, 0.10, h);
                float tipFade = 1.0 - smoothstep(0.66, 1.0, h);
                float alpha = saturate(baseFade * tipFade * (0.28 + 0.72 * edgeSoft));

                // Subtly dim the very bottom blue zone so it looks airy & translucent
                alpha *= lerp(0.55, 1.0, smoothstep(0.06, 0.22, h));

                half3 finalRgb = col * (IN.pulse * _Brightness);
                return half4(finalRgb, alpha * saturate(_Brightness));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
