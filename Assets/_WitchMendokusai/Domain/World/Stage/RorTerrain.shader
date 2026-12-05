// RoR 식 시험 스테이지 (Roost, Meadow, Canyon) 지형. WM/ForestTerrain 복제본
// 바뀐 곳: 바위 층과 절벽 벽을 삼평면 표집 (옆 두 면은 육각 회전 없는 일반 표집, v 가 월드 높이라 수평 지층 유지, 윗면만 육각)
// 벽 경계 흔들기, 월드 높이 띠, 풀 명도 얼룩, 그늘색, 밑면용 전체 바위
// 좌표는 오브젝트 공간. 굽기 RorStageBaker 가 값을 넣음
Shader "WM/RorTerrain"
{
    Properties
    {
        _Control ("Control", 2D) = "red" {}
        _L0 ("L0 (rgb, a=height)", 2D) = "white" {}
        _L1 ("L1", 2D) = "white" {}
        _L2 ("L2", 2D) = "white" {}
        _L3 ("L3 rock top", 2D) = "white" {}
        _Noise ("Noise", 2D) = "gray" {}
        _Wall ("Cliff wall side (rgb, a=height)", 2D) = "gray" {}
        _WallTile ("Wall tile (m)", Float) = 6
        _WallOn ("Wall on steep faces", Float) = 1
        _WallSteep ("Wall start and full normal y", Vector) = (0.82, 0.62, 0, 0)
        _WallNoise ("Wall edge noise", Float) = 0
        _WallBand ("World height band", Float) = 0
        _AllRock ("Rock everywhere (underside)", Float) = 0
        _Patch ("Grass patch strength", Float) = 0.3
        _ShadeTint ("Shade tint", Color) = (1, 1, 1, 1)
        _Tiles ("Tile size per layer (m)", Vector) = (3, 5, 3, 6)
        _WorldSize ("World origin xz, size xz", Vector) = (0, 0, 100, 100)
        _Hex ("Hex tiling on", Float) = 1
        _Macro ("Macro variation", Float) = 1
        _Far ("Distance blend", Float) = 1
        _HeightBlend ("Height blend depth", Float) = 0.2
        _Linear ("Share of plain (soft) blend", Float) = 0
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

            TEXTURE2D(_Control); SAMPLER(sampler_Control);
            TEXTURE2D(_L0); TEXTURE2D(_L1); TEXTURE2D(_L2); TEXTURE2D(_L3); SAMPLER(sampler_L0);
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            TEXTURE2D(_Wall);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tiles; float4 _WorldSize; float _Hex; float _Macro; float _Far; float _HeightBlend; float _Linear; float _WallTile; float _WallOn;
            float4 _WallSteep; float _WallNoise; float _WallBand; float _AllRock; float _Patch; float4 _ShadeTint;
            CBUFFER_END

            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; float3 os : TEXCOORD3; };

            V vert(A i)
            {
                V o; VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz);
                o.cs = p.positionCS; o.ws = p.positionWS; o.os = i.pos.xyz; o.n = TransformObjectToWorldNormal(i.n);
                o.fog = ComputeFogFactor(p.positionCS.z); return o;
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

            // 칸 넷을 섞으면 표본끼리 평균에 가까워져 대비가 죽음 (벽이 한 색 점토처럼 보임). 가중치 제곱합으로 평균 둘레 편차를 되키움
            float4 VarianceKeep(float4 blended, float4 mean, float2 w)
            {
                float4 k = float4((1.0 - w.x) * (1.0 - w.y), w.x * (1.0 - w.y), (1.0 - w.x) * w.y, w.x * w.y);
                float norm = rsqrt(max(dot(k, k), 0.25));
                return mean + (blended - mean) * min(norm, 2.0);
            }

            // 반복 안 보이게: 칸마다 다른 이동 (회전 없음, 수평 지층 유지) 으로 네 칸 표본을 부드럽게 섞고, 느린 큰 잡음으로 두 배율을 섞음
            float4 SampleNoRepeat(Texture2D t, float2 uv)
            {
                float2 dx = ddx(uv), dy = ddy(uv);
                float2 cell = floor(uv); float2 f = frac(uv);
                float2 w = f * f * (3.0 - 2.0 * f);
                float4 c00 = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, uv + Hash2(cell), dx, dy);
                float4 c10 = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, uv + Hash2(cell + float2(1, 0)), dx, dy);
                float4 c01 = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, uv + Hash2(cell + float2(0, 1)), dx, dy);
                float4 c11 = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, uv + Hash2(cell + float2(1, 1)), dx, dy);
                float4 mean = SAMPLE_TEXTURE2D_LOD(t, sampler_L0, float2(0.5, 0.5), 9);
                float4 near = VarianceKeep(lerp(lerp(c00, c10, w.x), lerp(c01, c11, w.x), w.y), mean, w);
                float2 uv2 = uv * 0.37 + 0.21;
                float2 dx2 = dx * 0.37, dy2 = dy * 0.37;
                float2 cell2 = floor(uv2); float2 f2 = frac(uv2);
                float2 w2 = f2 * f2 * (3.0 - 2.0 * f2);
                float4 d00 = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, uv2 + Hash2(cell2 + 7.0), dx2, dy2);
                float4 d10 = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, uv2 + Hash2(cell2 + float2(8, 7)), dx2, dy2);
                float4 d01 = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, uv2 + Hash2(cell2 + float2(7, 8)), dx2, dy2);
                float4 d11 = SAMPLE_TEXTURE2D_GRAD(t, sampler_L0, uv2 + Hash2(cell2 + float2(8, 8)), dx2, dy2);
                float4 big = VarianceKeep(lerp(lerp(d00, d10, w2.x), lerp(d01, d11, w2.x), w2.y), mean, w2);
                float mixer = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv * 0.031 + 0.4, 0).r;
                return lerp(near, big, smoothstep(0.3, 0.7, mixer) * 0.55);
            }

            float4 Layer(Texture2D t, float2 xz, float tile, float far)
            {
                float2 uv = xz / tile;
                float4 nearC = _Hex > 0.5 ? SampleHex(t, uv) : SAMPLE_TEXTURE2D(t, sampler_L0, uv);
                if (_Far < 0.5) return nearC;
                float4 farC = _Hex > 0.5 ? SampleHex(t, uv * 0.23 + 0.37) : SAMPLE_TEXTURE2D(t, sampler_L0, uv * 0.23 + 0.37);
                return lerp(nearC, lerp(nearC, farC, 0.35), far);
            }

            // 바위 삼평면: 옆 두 면은 벽 질감 일반 표집 (u 수평, v 월드 높이), 윗면과 밑면은 L3 육각
            float4 Rock(float3 p, float3 n, float far)
            {
                float3 tw = pow(abs(n), 4.0);
                tw /= max(dot(tw, 1), 1e-4);
                float4 side = SampleNoRepeat(_Wall, float2(p.z, p.y) / _WallTile) * tw.x
                    + SampleNoRepeat(_Wall, float2(p.x, p.y) / _WallTile) * tw.z;
                float4 top = Layer(_L3, p.xz, _Tiles.w, far);
                float4 rock = side + top * tw.y;
                // 월드 높이를 따라 굵은 명도 띠. 질감 한 장 반복을 가림
                float band = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(p.y * 0.045, (p.x + p.z) * 0.002 + 0.61)).r;
                rock.rgb *= lerp(1.0, lerp(0.84, 1.12, band), _WallBand * (1.0 - tw.y));
                return rock;
            }

            half4 frag(V i) : SV_Target
            {
                float2 xz = i.os.xz;
                float2 cuv = (xz - _WorldSize.xy) / _WorldSize.zw;
                float4 ctl = SAMPLE_TEXTURE2D(_Control, sampler_Control, cuv);
                float dist = distance(GetCameraPositionWS(), i.ws);
                float far = saturate((dist - 40.0) / 80.0);
                float3 n = normalize(i.n);
                float4 c0 = Layer(_L0, xz, _Tiles.x, far);
                float4 c1 = Layer(_L1, xz, _Tiles.y, far);
                float4 c2 = Layer(_L2, xz, _Tiles.z, far);
                float4 c3 = Rock(i.os, n, far);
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
                    // 풀 명도 얼룩 두 단계: 경계가 또렷한 큰 얼룩 둘을 겹침
                    float n3 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * 0.023 + 0.53).r;
                    float steps = smoothstep(0.44, 0.52, n1) * 0.5 + smoothstep(0.5, 0.58, n3) * 0.5;
                    alb *= lerp(1.0, lerp(0.86, 1.08, steps), _Patch * saturate(w.x + w.y));
                }
                if (_WallOn > 0.5)
                {
                    // 절벽 면: 가파른 곳은 바위 삼평면으로 교체. 경계는 큰 잡음으로 흔들어 고른 줄을 깸
                    float wobble = (SAMPLE_TEXTURE2D(_Noise, sampler_Noise, xz * 0.019 + 0.77).r - 0.5) * 2.0 * _WallNoise;
                    float wall = smoothstep(_WallSteep.x, _WallSteep.y, n.y + wobble + (c3.a - 0.5) * 0.08);
                    wall = max(wall, _AllRock);
                    alb = lerp(alb, c3.rgb, wall);
                }
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float nl = saturate(dot(n, L.direction));
                float3 lit = alb * (L.color * nl * L.shadowAttenuation + SampleSH(n) * _ShadeTint.rgb);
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
            float4 v(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half f() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
