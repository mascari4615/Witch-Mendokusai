// 경험치 오브. 흰색에 가까운 바탕에 옅은 오로라 색 (하늘, 파랑, 얼음빛, 남빛) 이 흐르는 홀로그램 발광
// 색상환 전체를 돌지 않음. 등급 색 (_BaseColor) 은 _TierTint 만큼만 섞음
// 기본 0: 섞으면 초록과 빨강 등급 때문에 무지개로 보임. 등급은 크기와 밝기로 구분
// 밝기는 _EmissionColor 의 가장 큰 성분을 눌러서 씀. 그대로 곱하면 (3~7 배) 전부 흰색으로 날아감
Shader "WM/Exp Orb Holo"
{
    Properties
    {
        _BaseColor ("Tier color", Color) = (0.45, 0.75, 1, 1)
        [HDR] _EmissionColor ("Emission", Color) = (1.4, 2.3, 3.3, 1)
        _AuroraA ("Aurora A", Color) = (0.55, 0.9, 1, 1)
        _AuroraB ("Aurora B", Color) = (0.32, 0.55, 1, 1)
        _AuroraC ("Aurora C", Color) = (0.82, 0.92, 1, 1)
        _AuroraD ("Aurora D", Color) = (0.55, 0.68, 1, 1)
        _TierTint ("Tier tint", Range(0, 1)) = 0
        _WhiteCore ("White core", Range(0, 1)) = 0.3
        _FlowSpeed ("Color flow speed", Float) = 0.55
        _FlowScale ("Color flow scale", Float) = 0.6
        _ViewShift ("View angle color shift", Float) = 0.9
        _PulseSpeed ("Glint speed", Float) = 1.6
        _PulseDepth ("Glint depth", Range(0, 1)) = 0.3
        _SweepSpeed ("Sweep speed", Float) = 0.9
        _SweepStrength ("Sweep strength", Float) = 0.6
        _Intensity ("Intensity", Float) = 0.74
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _AuroraA;
            half4 _AuroraB;
            half4 _AuroraC;
            half4 _AuroraD;
            float _TierTint;
            float _WhiteCore;
            float _FlowSpeed;
            float _FlowScale;
            float _ViewShift;
            float _PulseSpeed;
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

            half3 Aurora(float value)
            {
                float step = frac(value) * 4.0;
                float blend = smoothstep(0.0, 1.0, frac(step));
                if (step < 1.0) return lerp(_AuroraA.rgb, _AuroraB.rgb, blend);
                if (step < 2.0) return lerp(_AuroraB.rgb, _AuroraC.rgb, blend);
                if (step < 3.0) return lerp(_AuroraC.rgb, _AuroraD.rgb, blend);
                return lerp(_AuroraD.rgb, _AuroraA.rgb, blend);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = saturate(dot(normalWS, viewWS));
                float flow = _Time.y * _FlowSpeed + input.phase
                    + dot(input.positionOS, float3(1.0, 0.7, 0.45)) * _FlowScale + facing * _ViewShift;
                half3 aurora = Aurora(flow);
                half3 color = lerp(aurora, aurora * _BaseColor.rgb * 1.6, _TierTint);
                // 가운데를 보는 면은 희게, 비스듬한 면은 색이 진하게
                color = lerp(color, half3(1, 1, 1), _WhiteCore * facing * facing);
                float glint = 1.0 + _PulseDepth * sin((_Time.y * _PulseSpeed + input.phase) * TWO_PI);
                half power = max(_EmissionColor.r, max(_EmissionColor.g, _EmissionColor.b));
                // 비스듬히 훑고 지나가는 얇은 흰 띠
                float sweepWave = sin((dot(input.positionOS, float3(0.6, 1.0, 0.3)) * 0.8 - _Time.y * _SweepSpeed + input.phase) * TWO_PI);
                color += pow(saturate(sweepWave), 8) * _SweepStrength;
                return half4(color * (pow(max(power, 0.001), 0.35) * _Intensity * glint), 1);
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
