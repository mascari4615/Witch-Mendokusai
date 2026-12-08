// 그리지 않고 스텐실 값만 씀. 얼굴 앞면을 덮는 판 (눈썹을 앞머리 위로 냄) 과 눈구멍 모양 메시 (눈알 층을 자름) 가 씀
// 둘이 서로의 값을 지우지 않게 쓰는 비트를 _StencilWriteMask 로 나눔
// 앞면 (Cull Back) 만 쓰므로 판의 뒷면이 보이는 방향에서는 값이 안 써짐
Shader "WM/Face Stencil Mask"
{
    Properties
    {
        _StencilRef ("Stencil Ref", Range(1, 15)) = 1
        _StencilWriteMask ("Stencil Write Mask", Range(0, 255)) = 255
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZWrite Off
            ZTest Always
            Cull Back
            Stencil
            {
                Ref [_StencilRef]
                WriteMask [_StencilWriteMask]
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
