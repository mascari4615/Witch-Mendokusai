// 머리에 얹는 벡터 얼굴 부품 (눈, 입, 눈썹, 눈 위 주름). 색은 메시 정점 색 한 벌이고 텍스처가 없음
// 정점 색은 sRGB 값이라 선형으로 바꿔 몸 텍스처와 같은 공간에서 섞음. 안개는 몸 (URP Unlit) 과 같이 받음
// 깊이는 읽기만 (머리카락과 몸 뒤에서 가려짐). 부품끼리의 앞뒤는 재질의 그리기 순서가 정함
// 스텐실: 눈알 층은 눈구멍 마스크 (WM/Face Stencil Mask) 안에서만, 아래 눈꺼풀 선은 그 안의 홍채 위에서만 그림
// _ToonLit 이 1 이면 몸 (WM/Toon Surface) 과 같은 빛 계산을 거침. 몸이 빛을 받는 캐릭터만 켬 (눈꺼풀 살색이 몸과 어긋나지 않게)
// _LineWidth 가 0 보다 크면 uv0.x (선 안쪽 거리) 로 선 폭을 자름
Shader "WM/Avatar Face Part"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _LineWidth ("Line Width", Float) = 0
        _LineSoft ("Line Soft", Float) = 0
        [ToggleUI] _ToonLit ("Lit like the toon body", Float) = 0
        _ShadowColor ("Shade tint", Color) = (0.8, 0.86, 0.98, 1)
        _ShadowExtend ("Shade extent", Range(0, 1)) = 0.5
        _ShadeSoftness ("Shade edge softness", Range(0.001, 0.3)) = 0.04
        _ShadeRichness ("Shade color richness", Range(0, 1)) = 0
        _LightStrength ("Light strength", Range(0, 2)) = 0.9
        _AmbientStrength ("Ambient strength", Range(0, 2)) = 0.4
        [HideInInspector] _WM_AvatarFade ("Avatar fade (set per renderer)", Float) = 0
        _StencilRef ("Stencil Ref", Range(0, 255)) = 0
        _StencilReadMask ("Stencil Read Mask", Range(0, 255)) = 255
        _StencilWriteMask ("Stencil Write Mask", Range(0, 255)) = 255
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comp", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass ("Stencil Pass", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Stencil
            {
                Ref [_StencilRef]
                ReadMask [_StencilReadMask]
                WriteMask [_StencilWriteMask]
                Comp [_StencilComp]
                Pass [_StencilPass]
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Assets/_WitchMendokusai/Core/Shaders/WMAvatarFade.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/_WitchMendokusai/Core/Shaders/WMToonLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _LineWidth;
                float _LineSoft;
                float _WM_AvatarFade;
                half _ToonLit;
                half4 _ShadowColor;
                half _ShadowExtend;
                half _ShadeSoftness;
                half _ShadeRichness;
                half _LightStrength;
                half _AmbientStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                output.color.rgb = SRGBToLinear(input.color.rgb);
                #endif
                output.uv = input.uv;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                WMAvatarFadeClip(_WM_AvatarFade, input.positionCS.xy);
                half4 color = input.color * _BaseColor;
                if (_LineWidth > 0)
                    color.a *= 1 - smoothstep(_LineWidth - _LineSoft, _LineWidth + _LineSoft, input.uv.x);
                if (_ToonLit > 0.5h)
                {
                    Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                    half lit;
                    color.rgb = WMToonLight(color.rgb, normalize(input.normalWS), light, _ShadowColor.rgb, _ShadowExtend, _ShadeSoftness, _ShadeRichness, _LightStrength, _AmbientStrength, lit);
                }
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }
    }
}
