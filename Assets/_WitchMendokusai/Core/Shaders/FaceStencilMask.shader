// 시험용. 그리지 않고 스텐실 값만 씀. 얼굴 앞면을 덮는 얇은 판에 붙여, 눈썹이 앞머리 위로 나오되 뒤통수에서는 안 비치게 함
// 앞면 (Cull Back) 만 쓰므로 판의 뒷면이 보이는 방향에서는 값이 안 써짐
Shader "WM/Face Stencil Mask"
{
    Properties
    {
        _StencilRef ("Stencil Ref", Range(1, 15)) = 1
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
