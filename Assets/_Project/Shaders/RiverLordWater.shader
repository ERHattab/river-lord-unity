Shader "RiverLord/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.18, 0.62, 0.58, 0.78)
        _DeepColor ("Deep Color", Color) = (0.05, 0.28, 0.38, 0.92)
        _FoamColor ("Foam Color", Color) = (0.92, 0.96, 0.90, 1)
        _SpecularTint ("Specular Color", Color) = (1.0, 0.94, 0.72, 1)
        _WaveHeight ("Wave Height", Float) = 0.08
        _WaveSpeed ("Wave Speed", Float) = 0.85
        _WaveScale ("Wave Scale", Float) = 0.22
        _RippleSpeedA ("Ripple Speed A", Float) = 0.07
        _RippleSpeedB ("Ripple Speed B", Float) = -0.05
        _RippleScale ("Ripple Scale", Float) = 1.8
        _FoamWidth ("Foam Width", Float) = 0.18
        _Smoothness ("Smoothness", Range(0,1)) = 0.82
        _FresnelPower ("Fresnel Power", Float) = 3.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "RiverLordWaterForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float4 _SpecularTint;
                float _WaveHeight;
                float _WaveSpeed;
                float _WaveScale;
                float _RippleSpeedA;
                float _RippleSpeedB;
                float _RippleScale;
                float _FoamWidth;
                float _Smoothness;
                float _FresnelPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                float wave : TEXCOORD4;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float3 RippleNormal(float2 uv, float time)
            {
                float2 uvA = uv * _RippleScale + float2(time * _RippleSpeedA, time * _RippleSpeedA * 0.6);
                float2 uvB = uv * (_RippleScale * 1.37) + float2(time * _RippleSpeedB, -time * _RippleSpeedB * 0.8);
                float n1 = Noise(uvA);
                float n2 = Noise(uvB);
                float nx = (n1 - 0.5) + (n2 - 0.5) * 0.7;
                float nz = (Noise(uvA + 1.7) - 0.5) + (Noise(uvB + 2.3) - 0.5) * 0.7;
                return normalize(float3(nx * 0.55, 1.0, nz * 0.55));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float wave = sin((posWS.x * _WaveScale) + t) * 0.55
                           + sin((posWS.z * _WaveScale * 1.35) - t * 1.15) * 0.45;
                posWS.y += wave * _WaveHeight;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.wave = wave;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 rippleN = RippleNormal(input.positionWS.xz, _Time.y);
                float3 normalWS = normalize(lerp(normalize(input.normalWS), rippleN, 0.72));

                float depthMix = saturate(0.35 + input.uv.y * 0.45 + input.wave * 0.12);
                float3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthMix);

                float shore = saturate(1.0 - min(input.uv.y, 1.0 - input.uv.y) / max(_FoamWidth, 0.001));
                float foamNoise = Noise(input.positionWS.xz * 2.4 + _Time.y * 0.35);
                float foam = saturate(shore * (0.55 + foamNoise * 0.7));
                waterCol = lerp(waterCol, _FoamColor.rgb, foam * 0.85);

                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);
                float ndotl = saturate(dot(normalWS, lightDir));
                float3 halfDir = normalize(lightDir + viewDir);
                float spec = pow(saturate(dot(normalWS, halfDir)), lerp(24.0, 96.0, _Smoothness));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), _FresnelPower);

                float3 lit = waterCol * (0.38 + ndotl * 0.62) * mainLight.color;
                lit += _SpecularTint.rgb * spec * mainLight.color * (0.35 + fresnel);
                lit += waterCol * fresnel * 0.18;

                float alpha = lerp(_ShallowColor.a, _DeepColor.a, depthMix);
                alpha = saturate(alpha + foam * 0.12 + fresnel * 0.08);

                lit = MixFog(lit, input.fogFactor);
                return half4(lit, alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
