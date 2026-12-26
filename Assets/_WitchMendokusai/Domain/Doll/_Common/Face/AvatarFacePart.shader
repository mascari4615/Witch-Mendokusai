// 머리에 얹는 벡터 얼굴 부품 (눈, 입, 눈썹, 눈 위 주름). 색은 메시 정점 색 한 벌이고 텍스처가 없음
// 정점 색은 sRGB 값이라 선형으로 바꿔 몸 텍스처와 같은 공간에서 섞음. 안개는 몸 (URP Unlit) 과 같이 받음
// 깊이는 읽기만 (머리카락과 몸 뒤에서 가려짐). 부품끼리의 앞뒤는 재질의 그리기 순서가 정함
// 스텐실: 눈알 층은 눈구멍 마스크 (WM/Face Stencil Mask) 안에서만, 아래 눈꺼풀 선은 그 안의 홍채 위에서만 그림
// _ToonLit 이 1 이면 몸 (WM/Toon Surface) 과 같은 빛 계산을 거침. 몸이 빛을 받는 캐릭터만 켬 (눈꺼풀 살색이 몸과 어긋나지 않게)
// _CoverDistance 가 0 보다 크면 앞을 덮은 것이 그 거리 (m) 안일 때 그 위로 보임 (앞머리에 가린 눈썹). 가린 부분만 머리를 옆에서 볼수록 옅어지고 뒤에서는 안 보임. 옆에서 당기는 거리를 줄이면 머리카락 굴곡대로 잘려서 진하기로 조절
//   작은 값 (0.01) 은 깜빡일 때 얼굴 살에 묻히는 눈을 드러내는 데 씀 (욘)
// _LineWidth 가 0 보다 크면 uv0.x (선 안쪽 거리) 로 선 폭을 자름
Shader "WM/Avatar Face Part"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _LineWidth ("Line Width", Float) = 0
        _LineSoft ("Line Soft", Float) = 0
        _CoverDistance ("Show through covers within (m)", Range(0, 0.3)) = 0
        [ToggleUI] _ToonLit ("Lit like the toon body", Float) = 0
        _HeadScale ("Head size (chibi = 1)", Range(0.1, 2)) = 1
        _ShadowColor ("Shade tint", Color) = (0.8, 0.86, 0.98, 1)
        _ShadowExtend ("Shade extent", Range(0, 1)) = 0.5
        _ShadeSoftness ("Shade edge softness", Range(0.001, 0.3)) = 0.04
        _ShadeRichness ("Shade color richness", Range(0, 1)) = 0
        _LightStrength ("Light strength", Range(0, 2)) = 0.9
        _AmbientStrength ("Ambient strength", Range(0, 2)) = 0.4
        [ToggleUI] _LightBound ("Bound brightness (characters)", Float) = 0
        _ToneFloor ("Tone floor (dark scene)", Range(0, 1)) = 0.4
        _ToneCeiling ("Tone ceiling (bright scene)", Range(0, 1)) = 0.8
        _ToneReference ("Scene light that reaches the ceiling", Range(0.05, 2)) = 0.75
        _StageTint ("Scene light color amount", Range(0, 1)) = 0.2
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/_WitchMendokusai/Core/Shaders/WMToonLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _LineWidth;
                float _LineSoft;
                float _CoverDistance;
                float _WM_AvatarFade;
                half _ToonLit;
                float _HeadScale;
                half4 _ShadowColor;
                half _ShadowExtend;
                half _ShadeSoftness;
                half _ShadeRichness;
                half _LightStrength;
                half _AmbientStrength;
                half _LightBound;
                half _ToneFloor;
                half _ToneCeiling;
                half _ToneReference;
                half _StageTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                half bodyShadow : TEXCOORD4;
                float2 cover : TEXCOORD5; // x 당기기 전 깊이 (m), y 가린 부분의 진하기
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
                output.normalWS = TransformObjectToWorldNormal(WMFaceNormal(input.positionOS.xyz / _HeadScale));
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.bodyShadow = _ToonLit > 0.5h && _LightBound > 0.5h ? WMBodyShadow(output.positionWS) : 1.0h;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.cover = float2(0, 1);
                if (_CoverDistance > 0)
                {
                    // 화면 자리는 그대로 두고 깊이만 카메라 쪽으로 당김. 얼굴 부품 메시에는 노멀이 없어 머리의 앞 (메시 -Y) 으로 잼
                    output.cover.y = smoothstep(0.35, 0.65, dot(TransformObjectToWorldDir(float3(0, -1, 0)), GetWorldSpaceNormalizeViewDir(output.positionWS)));
                    float3 pulled = TransformWorldToView(output.positionWS);
                    output.cover.x = -pulled.z;
                    pulled.z = min(pulled.z + _CoverDistance, max(pulled.z, -_ProjectionParams.y * 1.01));
                    float4 pulledCS = TransformWViewToHClip(pulled);
                    output.positionCS.z = pulledCS.z / pulledCS.w * output.positionCS.w;
                }
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                WMAvatarFadeClip(_WM_AvatarFade, input.positionCS.xy);
                half4 color = input.color * _BaseColor;
                if (_LineWidth > 0)
                    color.a *= 1 - smoothstep(_LineWidth - _LineSoft, _LineWidth + _LineSoft, input.uv.x);
                if (_CoverDistance > 0)
                {
                    float sceneDepth = LinearEyeDepth(SampleSceneDepth(input.positionCS.xy / _ScaledScreenParams.xy), _ZBufferParams);
                    color.a *= lerp(1, input.cover.y, smoothstep(0.002, 0.008, input.cover.x - sceneDepth));
                }
                if (_ToonLit > 0.5h)
                {
                    Light light = WMToonMainLight(input.positionWS, input.bodyShadow, _LightBound);
                    float3 normal = normalize(input.normalWS);
                    WMToneRange range = { _LightBound, _ToneFloor, _ToneCeiling, _ToneReference, _StageTint };
                    half3 toneLight = WMToneLight(normal, light, _LightStrength, _AmbientStrength, range);
                    half lit;
                    color.rgb = WMToonLight(color.rgb, normal, light, _ShadowColor.rgb, _ShadowExtend, _ShadeSoftness, _ShadeRichness, toneLight, lit);
                }
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }
    }
}
