// 경험치 오브. 흰 바탕에 등급 색을 옅게 얹고, 그 위에 빗물 위 기름막 같은 옅은 무지갯빛이 천천히 흐름
// 등급 색은 _BaseColor (ExpObject 가 넣음), 진하기는 _TierTint, 무지갯빛 세기는 _Iridescence
// 흰색으로 뭉개지지 않게 밝기를 1 근처로 묶고, 비스듬한 면은 조금 어둡게 해서 면이 갈려 보이게 함
Shader "WM/Exp Orb Holo"
{
    Properties
    {
        _BaseColor ("Tier color", Color) = (0.45, 0.75, 1, 1)
        [HDR] _EmissionColor ("Emission", Color) = (1.4, 2.3, 3.3, 1)
        _TierTint ("Tier tint", Range(0, 1)) = 0.5
        _Iridescence ("Iridescence", Range(0, 1)) = 0.17
        _FilmScale ("Film band scale", Float) = 0.8
        _FilmViewShift ("Film view angle shift", Float) = 1.1
        _FilmSpeed ("Film flow speed", Float) = 0.3
        _PulseSpeed ("Breath speed", Float) = 0.9
        _PulseDepth ("Breath depth", Range(0, 0.3)) = 0.05
        _Intensity ("Intensity", Float) = 1.05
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
            float _TierTint;
            float _Iridescence;
            float _FilmScale;
            float _FilmViewShift;
            float _FilmSpeed;
            float _PulseSpeed;
            float _PulseDepth;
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
                // 색 섞기는 눈에 보이는 값 (sRGB) 에서 하고 마지막에 linear 로 바꿈
                float3 white = float3(0.93, 0.96, 1.0);
                float3 tier = LinearToSRGB(_BaseColor.rgb);
                // 가운데를 보는 면은 희게, 비스듬한 면은 등급 색이 더 보이게
                float3 color = lerp(white, tier, saturate(_TierTint * lerp(1.35, 0.8, facing)));
                // 기름막: 보는 각, 면 위치, 시간에 따라 분홍, 노랑, 초록, 하늘 띠가 흐름. 평균은 0 이라 밝기는 그대로
                float film = facing * _FilmViewShift + dot(input.positionOS, float3(1.0, 0.7, 0.45)) * _FilmScale
                    + _Time.y * _FilmSpeed + input.phase;
                float3 bands = 0.5 * cos(TWO_PI * (film + float3(0.0, 0.33, 0.67)));
                color = saturate(color + bands * _Iridescence);
                float breath = 1.0 + _PulseDepth * sin((_Time.y * _PulseSpeed + input.phase) * TWO_PI);
                // 등급이 높을수록 (_EmissionColor) 아주 조금 더 밝음
                half power = max(_EmissionColor.r, max(_EmissionColor.g, _EmissionColor.b));
                float tierGlow = lerp(1.0, pow(max(power, 0.001), 0.35) * 0.65, 0.2);
                float shade = lerp(0.72, 1.0, facing);
                return half4(SRGBToLinear(color) * (_Intensity * shade * breath * tierGlow), 1);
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
