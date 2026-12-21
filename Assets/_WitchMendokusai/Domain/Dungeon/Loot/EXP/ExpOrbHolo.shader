// 경험치 오브. 흰 바탕에 등급 색을 옅게 얹고, 그 위에 빗물 위 기름막 같은 옅은 무지갯빛이 천천히 흐름
// 등급 색은 _BaseColor (ExpObject 가 넣음), 진하기는 _TierTint, 무지갯빛 세기는 _Iridescence
// 발광은 모서리의 HDR 띠 (블룸) 와 둘레의 더하기 후광 패스가 냄. 면 가운데는 밝히지 않음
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
        _RimGlow ("Edge glow (HDR)", Range(0, 6)) = 1.6
        _HaloStrength ("Halo strength", Range(0, 4)) = 0.9
        _HaloRadius ("Halo radius (orb widths)", Range(0.8, 4)) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+500" }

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
            float _RimGlow;
            float _HaloStrength;
            float _HaloRadius;
        CBUFFER_END

        // 빛 색. 등급 색에 흰색을 조금 섞음 (linear)
        half3 GlowColor()
        {
            return lerp(_BaseColor.rgb, half3(1, 1, 1), 0.2);
        }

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
                half3 surface = SRGBToLinear(color) * (_Intensity * shade * breath * tierGlow);
                // 면의 가장자리만 1 을 넘겨 블룸을 냄. 큐브 좌표 (-0.5 ~ 0.5) 에서 두 번째로 큰 값이 모서리까지의 가까움
                float3 q = abs(input.positionOS) * 2.0;
                float nearEdge = max(min(q.x, q.y), min(max(q.x, q.y), q.z));
                surface += GlowColor() * (pow(saturate(nearEdge), 8) * _RimGlow * breath);
                return half4(surface, 1);
            }
            ENDHLSL
        }

        // 둘레 후광. 큐브를 부풀려 앞면만 더하기로 그리고, 시선이 오브 중심을 비켜 가는 거리로 옅어짐
        Pass
        {
            Name "Halo"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex VertHalo
            #pragma fragment FragHalo
            #pragma multi_compile_instancing

            struct HaloVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 centerWS : TEXCOORD1;
                float width : TEXCOORD2;
            };

            HaloVaryings VertHalo(Attributes input)
            {
                HaloVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz * (_HaloRadius * 2.0));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.centerWS = TransformObjectToWorld(float3(0, 0, 0));
                output.width = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                return output;
            }

            half4 FragHalo(HaloVaryings input) : SV_Target
            {
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float miss = length(cross(input.centerWS - input.positionWS, viewWS));
                float falloff = saturate(1.0 - miss / (_HaloRadius * input.width));
                float breath = 1.0 + _PulseDepth * 3.0 * sin((_Time.y * _PulseSpeed + frac(dot(input.centerWS.xz, float2(0.371, 0.573)))) * TWO_PI);
                return half4(GlowColor() * (falloff * falloff * _HaloStrength * breath), 0);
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
