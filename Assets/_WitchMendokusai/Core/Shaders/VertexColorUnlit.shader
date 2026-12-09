// 정점 색을 그대로 내는 조명 없는 반투명 면. 벡터 얼굴 부품 (눈, 눈썹, 입, 기호) 용
// 색은 메시 정점 색 (RGBA) 한 벌뿐이고 텍스처가 없음. 부품이 얼굴 앞에 떠 있어 깊이는 쓰지 않음
Shader "WM/Vertex Color Unlit"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        _StencilRef ("Stencil Ref", Range(0, 15)) = 0
        [HideInInspector] _WM_AvatarFade ("Avatar fade (set per renderer)", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comp", Float) = 8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull [_Cull]
            Stencil
            {
                Ref [_StencilRef]
                Comp [_StencilComp]
                Pass Keep
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WMAvatarFade.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _WM_AvatarFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                WMAvatarFadeClip(_WM_AvatarFade, input.positionCS.xy);
                return input.color;
            }
            ENDHLSL
        }
    }
}
