Shader "RiverLord/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.16, 0.34, 0.32, 0.78)
        _DeepColor ("Deep Color", Color) = (0.07, 0.16, 0.18, 0.92)
        _FoamColor ("Foam Color", Color) = (0.78, 0.76, 0.68, 1)
        _SpecularTint ("Specular Color", Color) = (0.86, 0.78, 0.58, 1)
        _WaveHeight ("Wave Height", Float) = 0.08
        _WaveSpeed ("Wave Speed", Float) = 0.85
        _WaveScale ("Wave Scale", Float) = 0.22
        _RippleSpeedA ("Ripple Speed A", Float) = 0.07
        _RippleSpeedB ("Ripple Speed B", Float) = -0.05
        _RippleScale ("Ripple Scale", Float) = 1.8
        _FoamWidth ("Foam Width", Float) = 0.18
        _Smoothness ("Smoothness", Range(0,1)) = 0.72
        _FresnelPower ("Fresnel Power", Float) = 3.2
        _NormalMap ("Flow Normal", 2D) = "bump" {}
        _FoamMap ("Shore Foam", 2D) = "white" {}
        _CausticsMap ("Riverbed Caustics", 2D) = "black" {}
        _NormalStrength ("Normal Strength", Range(0,2)) = 0.85
        _FoamStrength ("Foam Strength", Range(0,2)) = 0.72
        _CausticsStrength ("Caustics Strength", Range(0,1)) = 0.22
        _TextureScale ("Texture Scale", Float) = 0.18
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

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_FoamMap);
            SAMPLER(sampler_FoamMap);
            TEXTURE2D(_CausticsMap);
            SAMPLER(sampler_CausticsMap);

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
                float4 _NormalMap_ST;
                float4 _FoamMap_ST;
                float4 _CausticsMap_ST;
                float _NormalStrength;
                float _FoamStrength;
                float _CausticsStrength;
                float _TextureScale;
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

            float3 UnpackFlowNormal(float4 packed)
            {
                float3 n;
                n.xy = packed.xy * 2.0 - 1.0;
                n.z = sqrt(saturate(1.0 - dot(n.xy, n.xy)));
                return n;
            }

            float3 RippleNormal(float2 uv, float time)
            {
                float2 uvA = uv * _RippleScale + float2(time * _RippleSpeedA, time * _RippleSpeedA * 0.6);
                float2 uvB = uv * (_RippleScale * 1.37) + float2(time * _RippleSpeedB, -time * _RippleSpeedB * 0.8);
                float n1 = Noise(uvA);
                float n2 = Noise(uvB);
                float nx = (n1 - 0.5) + (n2 - 0.5) * 0.7;
                float nz = (Noise(uvA + 1.7) - 0.5) + (Noise(uvB + 2.3) - 0.5) * 0.7;
                float3 procedural = normalize(float3(nx * 0.55, 1.0, nz * 0.55));

                float2 texUvA = uv * _TextureScale + float2(time * _RippleSpeedA, time * 0.035);
                float2 texUvB = uv * (_TextureScale * 1.41) + float2(-time * 0.028, time * _RippleSpeedB);
                float3 nTexA = UnpackFlowNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, texUvA));
                float3 nTexB = UnpackFlowNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, texUvB));
                float3 mapped = normalize(float3((nTexA.x + nTexB.x) * 0.5, 1.0, (nTexA.y + nTexB.y) * 0.5));
                return normalize(lerp(procedural, mapped, saturate(_NormalStrength)));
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

                float2 causticUv = input.positionWS.xz * (_TextureScale * 1.15) + float2(_Time.y * 0.03, -_Time.y * 0.02);
                float caustics = SAMPLE_TEXTURE2D(_CausticsMap, sampler_CausticsMap, causticUv).r;
                waterCol += caustics * _CausticsStrength * float3(0.18, 0.22, 0.16) * (1.0 - depthMix);

                float shore = saturate(1.0 - min(input.uv.y, 1.0 - input.uv.y) / max(_FoamWidth, 0.001));
                float foamNoise = Noise(input.positionWS.xz * 2.4 + _Time.y * 0.35);
                float2 foamUv = input.positionWS.xz * (_TextureScale * 1.6) + float2(_Time.y * 0.04, _Time.y * 0.015);
                float foamTex = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, foamUv).r;
                float foam = saturate(shore * (0.45 + foamNoise * 0.35 + foamTex * _FoamStrength));
                waterCol = lerp(waterCol, _FoamColor.rgb, foam * 0.78);

                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);
                float ndotl = saturate(dot(normalWS, lightDir));
                float3 halfDir = normalize(lightDir + viewDir);
                float spec = pow(saturate(dot(normalWS, halfDir)), lerp(24.0, 96.0, _Smoothness));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), _FresnelPower);

                float3 lit = waterCol * (0.38 + ndotl * 0.62) * mainLight.color;
                lit += _SpecularTint.rgb * spec * mainLight.color * (0.28 + fresnel * 0.7);
                lit += waterCol * fresnel * 0.14;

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
