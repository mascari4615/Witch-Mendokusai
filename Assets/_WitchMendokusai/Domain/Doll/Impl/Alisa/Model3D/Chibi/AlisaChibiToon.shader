Shader "WM/Alisa Chibi Toon"
{
    Properties
    {
        _BaseMap ("Face texture", 2D) = "white" {}
        _SrcBlend ("Source blend", Float) = 1
        _DstBlend ("Destination blend", Float) = 0
        _ZWrite ("Write depth", Float) = 1
        [HideInInspector] _WM_AvatarFade ("Avatar fade (set per renderer)", Float) = 0
    }
    SubShader
    {
        // 얼굴 부품은 피부 위 1mm 라 깊이가 겹쳐 피부 점이 비침. 뒤에 그리고 깊이를 살짝 당긴다
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest+50" }
        Pass
        {
            Name "AlisaChibi"
            Cull Back
            Offset -2, -2
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _BaseMap;
            float _WM_AvatarFade;
            static const float BAYER[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            struct Attributes { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            // 인물 근접 페이드 (Core/Shaders/WMAvatarFade.hlsl 과 같은 점무늬)
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                uint2 cell = uint2(input.vertex.xy) % 4u;
                clip((BAYER[cell.y * 4u + cell.x] + 0.5) / 16.0 - _WM_AvatarFade);
                fixed4 color = tex2D(_BaseMap, input.uv) * input.color;
                clip(color.a - 0.004);
                return color;
            }
            ENDCG
        }
    }
}
