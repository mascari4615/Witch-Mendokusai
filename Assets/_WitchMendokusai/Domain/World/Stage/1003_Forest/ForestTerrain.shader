// 숲 스테이지 지형. 제어 텍스처 네 층 (풀, 흙 섞인 풀, 흙길, 바위) 을 육각 타일 표집과 높이 섞기로 그림
// 좌표는 오브젝트 공간. 스테이지가 포털 자리에 맞춰 옮겨져도 무늬와 길이 지형에 붙어 있음
// 원형: 숲 시안 forestz21 연구 셰이더 (memo wm/design/style-pass-20261116)
Shader "WM/ForestTerrain"
{
    Properties
    {
        _Control ("Control", 2D) = "red" {}
        _L0 ("L0 (rgb, a=height)", 2D) = "white" {}
        _L1 ("L1", 2D) = "white" {}
        _L2 ("L2", 2D) = "white" {}
        _L3 ("L3", 2D) = "white" {}
        _Noise ("Noise", 2D) = "gray" {}
        _Wall ("Cliff wall (rgb, a=height)", 2D) = "gray" {}
        _WallTile ("Wall tile (m)", Float) = 3
        _WallOn ("Wall on steep faces", Float) = 0
        _Tiles ("Tile size per layer (m)", Vector) = (3, 5, 3, 6)
        _WorldSize ("World origin xz, size xz", Vector) = (0, 0, 100, 100)
        _Hex ("Hex tiling on", Float) = 1
        _Macro ("Macro variation", Float) = 1
        _Far ("Distance blend", Float) = 1
        _HeightBlend ("Height blend depth", Float) = 0.2
        _Linear ("Share of plain (soft) blend", Float) = 0
        _GrassTint ("Grass layer tint (rgb multiply)", Color) = (1, 1, 1, 1)
        _PathTint ("Path layer tint (rgb multiply)", Color) = (1, 1, 1, 1)
        // 마을 전용 땅 덩어리. 기본 0 이면 아무것도 안 바뀜 (숲 스테이지는 그대로)
        _PatchStrength ("Grass patch strength (0 = off)", Float) = 0
        _PatchScale ("Grass patch frequency (1/m)", Float) = 0.12
        _PatchLight ("Grass patch light tint", Color) = (1, 1, 1, 1)
        _PatchDark ("Grass patch dark tint", Color) = (1, 1, 1, 1)
        _GrassDesat ("Grass desaturation (0..1)", Float) = 0
        _ShadeTint ("Grass shade (ambient) tint", Color) = (1, 1, 1, 1)
        // 풀 위에 덧칠하는 큰 무늬 (잎 무더기, 꽃). 칸 섞기 없이 깔아 외곽이 또렷하게 남음
        _Accent ("Grass accent (rgb, a=coverage)", 2D) = "black" {}
        _AccentTile ("Accent tile size (m)", Float) = 9
        _AccentOn ("Accent on", Float) = 0
        // 마을 전용 마스크 (VillageGroundMask). 길, 디딤돌, 언덕과 물건 밑 그늘. 기본 0 이면 안 씀
        _MaskOn ("Ground mask on", Float) = 0
        _PathBase ("Path base colour", Color) = (0.72, 0.58, 0.4, 1)
        _PathGrain ("Path texture share", Range(0, 1)) = 0.25
        _PaintPathGain ("Painted road edge sharpness", Float) = 0.8
        _PaintRoadOn ("Show painted roads (0 on raised tops)", Float) = 1
        _PathEdgeShade ("Dirt under the grass edge", Color) = (0.78, 0.76, 0.68, 1)
        _StoneColor ("Stepping stone colour", Color) = (0.68, 0.66, 0.57, 1)
        _ContactTint ("Contact shade tint", Color) = (0.66, 0.74, 0.7, 1)
        _StepContact ("Step foot shade", Float) = 1
        _CastShadowTint ("Cast shadow tint (1 = off)", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../../../../Core/Shaders/WMWorldBend.hlsl"

            TEXTURE2D(_Control); SAMPLER(sampler_Control);
            TEXTURE2D(_L0); TEXTURE2D(_L1); TEXTURE2D(_L2); TEXTURE2D(_L3); SAMPLER(sampler_L0);
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            TEXTURE2D(_Wall);
            TEXTURE2D(_Accent); SAMPLER(sampler_Accent);
            TEXTURE2D(_WMGroundMask); SAMPLER(sampler_WMGroundMask);
            float4 _WMGroundMaskRect;
            CBUFFER_START(UnityPerMaterial)
            float4 _Tiles; float4 _WorldSize; float _Hex; float _Macro; float _Far; float _HeightBlend; float _Linear; float _WallTile; float _WallOn; float4 _GrassTint; float4 _PathTint;
            float _PatchStrength; float _PatchScale; float4 _PatchLight; float4 _PatchDark; float _GrassDesat; float4 _ShadeTint;
            float _AccentTile; float _AccentOn;
            float _MaskOn; float4 _PathBase; float _PathGrain; float _PaintPathGain; float _PaintRoadOn; float4 _PathEdgeShade; float4 _StoneColor; float4 _ContactTint; float _StepContact; float4 _CastShadowTint;
            CBUFFER_END

            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; float3 os : TEXCOORD3; };

            V vert(A i)
            {
                V o; VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz);
                // 무늬 표집은 오브젝트 공간 (os) 이라 휘어도 무늬가 안 밀림. 그림자 좌표는 휜 위치로 (그림자를 던지는 소품도 같이 휨)
                o.ws = WMWorldBend(p.positionWS);
                o.cs = TransformWorldToHClip(o.ws); o.os = i.pos.xyz; o.n = TransformObjectToWorldNormal(i.n);
                o.fog = ComputeFogFactor(o.cs.z); return o;
            }

            float2 Hash2(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }

            // 육각 타일 (Mikkelsen 2022): 기운 uv 위 삼각 격자, 꼭짓점마다 칸 하나에 고유 이동과 회전
            float4 SampleHex(Texture2D t, float2 uv)
            {
                float2 dx = ddx(uv), dy = ddy(uv);
                const float2x2 skew = float2x2(1.0, 0.0, -0.57735027, 1.15470054);
                float2 s = mul(skew, uv * 2.3);
                float2 b = floor(s); float3 f = float3(frac(s), 0); f.z = 1.0 - f.x - f.y;
                float2 v1, v2, v3; float3 w;
                if (f.z > 0) { w = float3(f.z, f.y, f.x); v1 = b; v2 = b + float2(0, 1); v3 = b + float2(1, 0); }
                else { w = float3(-f.z, 1.0 - f.y, 1.0 - f.x); v1 = b + 1; v2 = b + float2(1, 0); v3 = b + float2(0, 1); }
                float3 lum; float4 cs[3]; float2 vs[3] = { v1, v2, v3 };
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float2 h = Hash2(vs[k]);
                    float a = h.x * 6.2831853; float ca = cos(a), sa = sin(a);
                    float2x2 r = float2x2(ca, -sa, sa, ca);
                    float2 u = mul(r, uv) + h * 17.0;
                    cs[k] = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, u, mul(r, dx), mul(r, dy));
                }
                // 대비 유지 가중치: 표본 밝기로 날카롭게 해 섞이는 곳이 흐려지지 않게
                lum = float3(dot(cs[0].rgb, 0.333), dot(cs[1].rgb, 0.333), dot(cs[2].rgb, 0.333));
                w = pow(w, 7.0) * (1.0 + 0.6 * lum * 4.0);
                w /= dot(w, 1);
                return cs[0] * w.x + cs[1] * w.y + cs[2] * w.z;
            }

            float4 Layer(Texture2D t, float2 xz, float tile, float far)
            {
                float2 uv = xz / tile;
                float4 nearC = _Hex > 0.5 ? SampleHex(t, uv) : SAMPLE_TEXTURE2D(t, sampler_L0, uv);
                if (_Far < 0.5) return nearC;
                float4 farC = _Hex > 0.5 ? SampleHex(t, uv * 0.23 + 0.37) : SAMPLE_TEXTURE2D(t, sampler_L0, uv * 0.23 + 0.37);
                return lerp(nearC, lerp(nearC, farC, 0.35), far);
            }

            // 잎 끝 모양 가장자리: 흩뿌린 점까지의 거리로 볼록한 둥근 조각 (m)
            float LeafEdge(float2 xz)
            {
                float2 g = xz / 0.17, cell = floor(g);
                float best = 2.0;
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        float2 at = cell + float2(x, y);
                        best = min(best, length(g - at - 0.1 - Hash2(at) * 0.8));
                    }
                return (0.45 - best) * 0.15;
            }

            half4 frag(V i) : SV_Target
            {
                float2 xz = i.os.xz;
                float2 cuv = (xz - _WorldSize.xy) / _WorldSize.zw;
                float4 ctl = SAMPLE_TEXTURE2D(_Control, sampler_Control, cuv);
                // 마스크를 쓰면 칠해 둔 길은 풀로 깔고, 모양은 아래에서 마스크 길과 함께 그림
                float paintPath = ctl.b * _PaintRoadOn;
                if (_MaskOn > 0.5) ctl = float4(ctl.r + ctl.b, ctl.g, 0, ctl.a);
                float dist = distance(GetCameraPositionWS(), i.ws);
                float far = saturate((dist - 40.0) / 80.0);
                float4 c0 = Layer(_L0, xz, _Tiles.x, far);
                float4 c1 = Layer(_L1, xz, _Tiles.y, far);
                float4 c2 = Layer(_L2, xz, _Tiles.z, far);
                float4 c3 = Layer(_L3, xz, _Tiles.w, far);
                // 층별 색 곱 (기본 1). 마을이 풀은 맑게, 길은 옅은 살구빛으로 맞춤
                c0.rgb *= _GrassTint.rgb; c1.rgb *= _GrassTint.rgb; c2.rgb *= _PathTint.rgb;
                // 높이 섞기
                float4 hw = ctl + float4(c0.a, c1.a, c2.a, c3.a) * 0.5;
                float m = max(max(hw.x, hw.y), max(hw.z, hw.w)) - _HeightBlend;
                float4 w = max(hw - m, 0) * step(0.001, ctl);
                w /= max(dot(w, 1), 1e-4);
                w = lerp(w, ctl / max(dot(ctl, 1), 1e-4), _Linear);
                float3 alb = c0.rgb * w.x + c1.rgb * w.y + c2.rgb * w.z + c3.rgb * w.w;
                if (_Macro > 0.5)
                {
                    float n1 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * 0.011).r;
                    float n2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * 0.047 + 0.31).g;
                    alb *= lerp(0.84, 1.14, n1) * lerp(0.93, 1.06, n2);
                    alb = lerp(alb, alb * float3(1.06, 1.02, 0.86), saturate(n2 * 1.6 - 0.5) * 0.6);
                }
                // 마을 땅: 풀 층만 채도를 낮추고, 수 미터 크기의 밝은 노랑 연두와 어두운 청록 덩어리를 섞음. 길과 돌은 그대로
                float grassWeight = saturate(w.x + w.y);
                if (_PatchStrength > 0.001)
                {
                    float luma = dot(alb, float3(0.299, 0.587, 0.114));
                    alb = lerp(alb, lerp(alb, luma.xxx, _GrassDesat), grassWeight);
                    float p1 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * _PatchScale).r;
                    float p2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * _PatchScale * 2.7 + 0.53).g;
                    float patch = smoothstep(0.3, 0.7, p1 * 0.7 + p2 * 0.3);
                    alb *= lerp(float3(1, 1, 1), lerp(_PatchDark.rgb, _PatchLight.rgb, patch), grassWeight * _PatchStrength);
                }
                if (_AccentOn > 0.5)
                {
                    float4 accent = SAMPLE_TEXTURE2D(_Accent, sampler_Accent, xz / _AccentTile);
                    alb = lerp(alb, accent.rgb * _GrassTint.rgb, accent.a * grassWeight);
                }
                float3 n = normalize(i.n);
                if (_WallOn > 0.5)
                {
                    // 절벽 면: 가파른 곳에 옆 투영 벽 텍스처, 윗 가장자리는 부드럽게
                    float3 an = abs(n); float2 wx = float2(i.os.z, i.os.y), wz = float2(i.os.x, i.os.y);
                    float4 cwx = SampleHex(_Wall, wx / _WallTile), cwz = SampleHex(_Wall, wz / _WallTile);
                    float4 cw = lerp(cwz, cwx, saturate((an.x - an.z) * 2 + 0.5));
                    float wall = smoothstep(0.82, 0.62, n.y + (cw.a - 0.5) * 0.2);
                    float3 wcol = cw.rgb * float3(0.98, 0.95, 0.86);
                    // 벽 텍스처로 교체
                    alb = lerp(alb, wcol, wall);
                }
                if (_MaskOn > 0.5)
                {
                    float4 mask = SAMPLE_TEXTURE2D(_WMGroundMask, sampler_WMGroundMask, (xz - _WMGroundMaskRect.xy) / _WMGroundMaskRect.zw);
                    float wobble = (SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * 0.09).r - 0.5) * 0.2;
                    // 양수면 풀, 음수면 흙 (m)
                    float edge = 0.5 - max(mask.r, 0.5 + (paintPath - 0.5) * _PaintPathGain) + wobble + LeafEdge(xz);
                    float aa = max(fwidth(edge), 0.004);
                    float dirt = (1.0 - smoothstep(-aa, aa, edge)) * step(0.001, grassWeight);
                    // 풀 끝은 밝게, 그 아래 흙에는 얇은 그늘
                    alb *= 1.0 + 0.09 * smoothstep(0.08, 0.0, edge) * (1.0 - dirt) * step(0.0, edge);
                    float3 soil = SAMPLE_TEXTURE2D(_L2, sampler_L0, xz / _Tiles.z).rgb * _PathTint.rgb;
                    float tone = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * 0.13 + 0.7).g;
                    float3 path = lerp(_PathBase.rgb, soil, _PathGrain) * lerp(0.93, 1.07, tone);
                    path *= lerp(float3(1, 1, 1), _PathEdgeShade.rgb, smoothstep(-0.13, -0.01, edge));
                    alb = lerp(alb, path, dirt);
                    // 디딤돌: 바깥은 흙에 박힌 그늘, 안은 가운데가 조금 밝은 납작한 돌
                    float stone = smoothstep(0.48, 0.52, mask.a);
                    alb *= lerp(1.0, 0.74, smoothstep(0.24, 0.47, mask.a) * (1.0 - stone));
                    alb = lerp(alb, _StoneColor.rgb * lerp(0.9, 1.04, smoothstep(0.5, 0.62, mask.a)) * lerp(0.95, 1.05, tone), stone);
                    grassWeight *= 1.0 - max(dirt, stone);
                    alb *= lerp(float3(1, 1, 1), _ContactTint.rgb, max(mask.b, mask.g * _StepContact));
                }
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float nl = saturate(dot(n, L.direction));
                float3 shadeTint = lerp(float3(1, 1, 1), _ShadeTint.rgb, grassWeight);
                float3 lit = alb * (L.color * nl * L.shadowAttenuation + SampleSH(n) * shadeTint);
                // 주변광이 세서 직사광만 끄면 그림자가 안 보임. 그림자 안은 색을 한 번 더 곱함
                lit *= lerp(float3(1, 1, 1), _CastShadowTint.rgb, saturate((1.0 - L.shadowAttenuation) * 1.8));
                lit = MixFog(lit, i.fog);
                return half4(lit, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../../../Core/Shaders/WMWorldBend.hlsl"
            float4 v(float4 p : POSITION) : SV_POSITION { return TransformWorldToHClip(WMWorldBend(TransformObjectToWorld(p.xyz))); }
            half f() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
