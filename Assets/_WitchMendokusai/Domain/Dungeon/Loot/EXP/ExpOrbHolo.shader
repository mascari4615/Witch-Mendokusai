// 경험치 오브. 등급 색을 중심으로 이웃 색까지 흐르며 밝기가 같이 뛰는 홀로그램 발광
// 색상환 전체를 돌지 않음. 중심 색상은 _BaseColor (ExpObject 가 넣음), 오가는 폭은 _HueRange
// 밝기는 _EmissionColor 의 가장 큰 성분을 눌러서 씀. 그대로 곱하면 (3~7 배) 전부 흰색으로 날아감
Shader "WM/Exp Orb Holo"
{
    Properties
    {
        _BaseColor ("Tier color", Color) = (0.45, 0.75, 1, 1)
        [HDR] _EmissionColor ("Emission", Color) = (1.4, 2.3, 3.3, 1)
        _HueRange ("Hue drift (turns)", Range(0, 0.25)) = 0.1
        _Period ("Shimmer period (sec)", Float) = 0.8
        _Saturation ("Saturation", Range(0, 1)) = 0.82
        _WhiteCore ("White core", Range(0, 1)) = 0.3
        _FlowScale ("Color flow scale", Float) = 0.35
        _ViewShift ("View angle color shift", Float) = 0.25
        _PulseDepth ("Brightness pulse depth", Range(0, 1)) = 0.3
        _SweepSpeed ("Sweep speed", Float) = 0.9
        _SweepStrength ("Sweep strength", Float) = 0.45
        _Intensity ("Intensity", Float) = 0.66
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            float _HueRange;
            float _Period;
            float _Saturation;
            float _WhiteCore;
            float _FlowScale;
            float _ViewShift;
            float _PulseDepth;
            float _SweepSpeed;
            float _SweepStrength;
            float _Intensity;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDHLSL

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float phase : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                // 오브마다 다른 박자. 오브 원점의 월드 위치에서 뽑음
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                output.phase = frac(dot(origin.xz, float2(0.371, 0.573)));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = saturate(dot(normalWS, viewWS));
                float beat = _Time.y / max(_Period, 0.05) + input.phase;
                // 면과 위치마다 박자를 조금씩 밀어 한 오브 안에 이웃 색이 같이 보이게 함
                float flow = beat + dot(input.positionOS, float3(1.0, 0.7, 0.45)) * _FlowScale + facing * _ViewShift;
                float tierHue = RgbToHsv(LinearToSRGB(_BaseColor.rgb)).x;
                float hue = frac(tierHue + _HueRange * sin(flow * TWO_PI) + 1.0);
                half3 color = SRGBToLinear(HsvToRgb(float3(hue, _Saturation, 1.0)));
                float pulse = sin(beat * TWO_PI);
                // 가운데를 보는 면은 희게, 밝아지는 순간에 더 희게
                color = lerp(color, half3(1, 1, 1), _WhiteCore * facing * facing * (0.7 + 0.3 * pulse));
                // 비스듬히 훑고 지나가는 얇은 흰 띠
                float sweepWave = sin((dot(input.positionOS, float3(0.6, 1.0, 0.3)) * 0.8 - _Time.y * _SweepSpeed + input.phase) * TWO_PI);
                color += pow(saturate(sweepWave), 8) * _SweepStrength;
                half power = max(_EmissionColor.r, max(_EmissionColor.g, _EmissionColor.b));
                float brightness = pow(max(power, 0.001), 0.35) * _Intensity * (1.0 + _PulseDepth * pulse);
                return half4(color * brightness, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }
    }
}
