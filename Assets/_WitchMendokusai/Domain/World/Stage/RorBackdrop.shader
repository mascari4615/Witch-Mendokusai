// 원경 능선과 먼 구조물. 정점 색 곱 틴트, 해 방향 간단 명암, 층마다 정해진 비율로 안개색으로 바램
// 장면 안개를 쓰지 않음. 선형 안개 끝보다 먼 물체가 단색으로 지워지므로 층마다 바램을 직접 정함 (RorBackdrop 이 값을 넣음)
Shader "WM/RorBackdrop"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _HazeColor ("Haze color", Color) = (1, 0.76, 0.6, 1)
        _Haze ("Haze", Range(0, 1)) = 0.5
        _SunDir ("Light direction (xyz)", Vector) = (0, -1, 0, 0)
        _LightStrength ("Light strength", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint; float4 _HazeColor; float _Haze; float4 _SunDir; float _LightStrength;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float4 col : COLOR; };
            V vert(A i)
            {
                V o; o.cs = TransformObjectToHClip(i.pos.xyz); o.n = TransformObjectToWorldNormal(i.n); o.col = i.col; return o;
            }
            half4 frag(V i, bool facing : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (facing ? 1.0 : -1.0);
                float lit = saturate(dot(n, -normalize(_SunDir.xyz)) * 0.5 + 0.5);
                float shade = lerp(1.0 - _LightStrength, 1.0 + _LightStrength * 0.3, lit);
                float3 c = i.col.rgb * _Tint.rgb * shade;
                c = lerp(c, _HazeColor.rgb, _Haze);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
