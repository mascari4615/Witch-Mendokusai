// 눈물: 볼 위를 흐르는 물. 그림 자산 없이 거리 함수로 그림. 승인된 WebGL 미리보기 (memo facearch shaders/tear.frag) 를 옮김
//
// 머리 표면을 잘게 나눈 패치 (Head 뼈 자식) 위에 그려서 볼에 붙어 있음. 조각마다 두 좌표:
//   경로 좌표 (s, d)  uv0. s 는 머리 표면에 투영한 중력을 따라간 경로 위치 (아래 눈꺼풀에서 0), d 는 가로 거리. 굽기 단위
//   눈 좌표   (x, y)  uv1. 눈 폭 1, y 아래로. 고임과 눈 물막은 이 공간의 눈꺼풀 선 (_Arc, _Lid) 에 앉음
// 고임 (눈 좌표), 방울과 자국 (경로 좌표) 은 같은 단위의 부호 거리를 부드럽게 합친 한 덩어리 물이라 테두리 하나, 음영 하나
// 기울기는 표면 접선 T (s 가 느는 쪽, MikkTSpace 접선) 와 B 로 두 공간을 같이 움직여 중앙 차분
//
// 미리보기와 다른 점: 굴절 (뒤 장면을 휘어 읽기) 이 없음. Opaque Texture 를 켜지 않고, 결과를 "남길 몫" 으로 계산해
// 미리 곱한 알파 (Blend One OneMinusSrcAlpha) 로 섞음. 최종 = rgb + keep * 뒤 화면
// 시간 흐름 (맺힘, 흘러내림, 매달림, 마름) 은 C# TearTimeline 이 계산해 _Bead, _Pool, _Wet 로 줌
Shader "WM/Avatar Tear"
{
    Properties
    {
        _Milk ("Milk (0 clear, 1 anime white)", Range(0, 1)) = 0.55
        [HideInInspector] _WM_AvatarFade ("Avatar fade (set per renderer)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -8

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_WitchMendokusai/Core/Shaders/WMAvatarFade.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Milk;
                float _WM_AvatarFade;
            CBUFFER_END

            // TearPropertyWriter 가 MaterialPropertyBlock 으로 씀
            float4 _Arc[8];         // 아래 눈꺼풀 선 y, _XRange 를 32 등분
            float4 _Lid[8];         // 윗눈꺼풀 가장자리 y
            float4 _XRange;         // xy
            float4 _Iris;           // 중심 x, y, 반지름 (눈 단위)
            float4 _Anchor;         // 눈물 시작점 (눈 단위)
            float _UnitW;           // 눈 단위 하나 = 굽기 단위 몇
            float _Side;            // 오른쪽 칸 +1, 왼쪽 -1
            float4 _Wet[16];        // 젖음, 경로를 64 등분
            float _PathLen;
            float4 _Bead;           // s 중심, 반지름, 꼬리 길이, 목 비율
            float4 _Pool;           // 차오름, 반 길이, 높이 (눈 단위)
            float _Amount;
            float _DropRadius;      // 양을 곱한 기준 방울 반지름 (TearTimeline.BaseRadius)
            float _TearTime;
            float4 _EyeGradX;       // 패치 메시 공간: 한 굽기 단위 움직일 때 눈 x 변화
            float4 _EyeGradY;
            float4 _FaceRight;      // 패치 메시 공간의 얼굴 축 (단위 벡터)
            float4 _FaceUp;
            float4 _FaceFront;
            float4 _LightOS;        // 패치 메시 공간, 빛 쪽

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 pathUV : TEXCOORD0;
                float2 eyeUV : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalOS : TEXCOORD1;
                float4 tangentOS : TEXCOORD2;
                float2 pathUV : TEXCOORD3;
                float2 eyeUV : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalOS = input.normalOS;
                output.tangentOS = input.tangentOS;
                output.pathUV = input.pathUV;
                output.eyeUV = input.eyeUV;
                return output;
            }

            float Pick(float4 v, uint c) { return c == 0u ? v.x : (c == 1u ? v.y : (c == 2u ? v.z : v.w)); }

            float Arc32(float x)
            {
                float f = saturate((x - _XRange.x) / (_XRange.y - _XRange.x)) * 31.0;
                uint i = (uint)floor(f); uint j = min(i + 1u, 31u);
                return lerp(Pick(_Arc[i / 4u], i % 4u), Pick(_Arc[j / 4u], j % 4u), f - i);
            }

            float Lid32(float x)
            {
                float f = saturate((x - _XRange.x) / (_XRange.y - _XRange.x)) * 31.0;
                uint i = (uint)floor(f); uint j = min(i + 1u, 31u);
                return lerp(Pick(_Lid[i / 4u], i % 4u), Pick(_Lid[j / 4u], j % 4u), f - i);
            }

            float Wet64(float s)
            {
                float f = saturate(s / max(_PathLen, 1e-3)) * 63.0;
                uint i = (uint)floor(f); uint j = min(i + 1u, 63u);
                return lerp(Pick(_Wet[i / 4u], i % 4u), Pick(_Wet[j / 4u], j % 4u), f - i);
            }

            float Dome(float t) { t = saturate(t); return sqrt(1.0 - (1.0 - t) * (1.0 - t)); }
            float SmoothMin(float a, float b, float k) { k = max(k, 1e-4); float h = saturate(0.5 + 0.5 * (b - a) / k); return lerp(b, a, h) - k * h * (1.0 - h); }

            // 반지름이 다른 두 원을 이은 캡슐: 원점의 r1, (0, h) 의 r2
            float UnevenCapsule(float2 p, float r1, float r2, float h)
            {
                p.x = abs(p.x);
                float b = (r1 - r2) / h, a = sqrt(max(1.0 - b * b, 0.0));
                float k = dot(p, float2(-b, a));
                if (k < 0.0) return length(p) - r1;
                if (k > a * h) return length(p - float2(0.0, h)) - r2;
                return dot(p, float2(a, b)) - r1;
            }

            float ReferenceRadius() { return _DropRadius; }

            // 방울: 경로 좌표, 꼬리는 위로 (s 가 작은 쪽)
            float BeadDistance(float2 sd)
            {
                float r = _Bead.y;
                if (r <= 1e-4) return 1e3;
                return UnevenCapsule(float2(sd.y, _Bead.x - sd.x), r, r * _Bead.w, max(_Bead.z, 1e-3));
            }

            // 젖은 자국: 젖음을 따라 폭이 변하는 경로 위의 붓질 (방울 바로 뒤가 넓고 마르면서 사라짐)
            float TrailHalfWidth(float s) { float w = Wet64(s); return _Amount * (0.32 * w * w + 0.10 * smoothstep(0.0, 0.2, w)) * (0.85 + 0.15 * sin(s * 3.1 + 1.7)); }
            float TrailDistance(float2 sd)
            {
                float head = _Bead.y > 1e-4 ? _Bead.x : _PathLen;
                float sc = clamp(sd.x, 0.0, min(head, _PathLen));
                float hw = TrailHalfWidth(sc);
                return hw < 1e-3 ? 1e3 : length(float2(sd.x - sc, sd.y)) - hw;
            }

            // 고임: 아래 눈꺼풀 선 위에 앉은 원 다섯의 부드러운 사슬 (바깥 눈초리 쪽이 두껍고 조금 높음), 윗눈꺼풀이 가림. 눈 단위로 받아 굽기 단위로 냄
            float PoolDistance(float2 e)
            {
                if (_Pool.x <= 0.0) return 1e3;
                float len = _Pool.y, hgt = _Pool.z;
                float d = 1e3;
                [unroll] for (int k = 0; k < 5; k++)
                {
                    float q = k / 2.0 - 1.0;
                    float x = _Anchor.x + 0.2 * len + q * 0.78 * len;
                    float r = hgt * 0.5 * (1.0 - 0.45 * q * q) * (0.85 + 0.25 * q);
                    float y = Arc32(x) - 0.55 * r - 0.25 * hgt * max(q, 0.0);
                    r *= 1.0 + 0.05 * sin(_TearTime * 5.7 + k * 1.9);
                    d = SmoothMin(d, length((e - float2(x, y)) * float2(1.0, 1.1)) - r, 0.7 * hgt);
                }
                d = max(d, (Lid32(e.x) + 0.003) - e.y);
                return d * _UnitW;
            }

            // 합친 물 -> (높이, 부호 거리), 굽기 단위
            float2 Water(float2 sd, float2 e)
            {
                float neck = 0.5 * ReferenceRadius();
                float sdf = SmoothMin(PoolDistance(e), BeadDistance(sd), neck);
                sdf = SmoothMin(sdf, TrailDistance(sd), 0.3 * neck);
                float r0 = 0.45 * ReferenceRadius();
                return float2(0.5 * r0 * Dome(-sdf / r0), sdf);
            }

            // 패치 메시 방향의 벡터 v (길이는 굽기 단위) 만큼 두 공간을 같이 움직인 자리의 물
            float2 FieldAt(float3 v, float3 T, float3 B, float2 sd, float2 e)
            {
                return Water(sd + float2(dot(v, T), dot(v, B)), e + float2(dot(v, _EyeGradX.xyz), dot(v, _EyeGradY.xyz)));
            }

            float3 Sky(float3 nv) { return lerp(float3(0.80, 0.84, 0.92), 1.0, saturate(nv.z * 0.5 + 0.5)); }

            // 둥근 셀 하이라이트: 거리 dist, 반지름 r (굽기 단위), 화소 단위로 테두리를 부드럽게
            float DotAt(float dist, float r, float pxPerUnit) { return 1.0 - smoothstep(-0.6, 0.6, (dist - r) * pxPerUnit); }

            half4 Frag(Varyings input) : SV_Target
            {
                WMAvatarFadeClip(_WM_AvatarFade, input.positionCS.xy);
                float2 sd = input.pathUV;
                float2 e = input.eyeUV;
                float3 N = normalize(input.normalOS);
                float3 T = normalize(input.tangentOS.xyz - dot(input.tangentOS.xyz, N) * N);
                float3 B = normalize(cross(N, T)) * (input.tangentOS.w < 0.0 ? -1.0 : 1.0);
                float3 L = normalize(_LightOS.xyz);
                float3 V = normalize(TransformWorldToObjectDir(GetWorldSpaceNormalizeViewDir(input.positionWS)));
                float3 Lt = L - dot(L, N) * N;
                float3 Ld = length(Lt) > 1e-4 ? normalize(Lt) : -T;
                // 화소당 굽기 단위: 경로 좌표의 화면 기울기
                float unitsPerPx = 0.5 * (length(float2(ddx(sd.x), ddy(sd.x))) + length(float2(ddx(sd.y), ddy(sd.y))));
                float pxPerUnit = 1.0 / max(unitsPerPx, 1e-5);

                const float eps = 0.012;
                float2 f0 = Water(sd, e);
                float dT = (FieldAt(T * eps, T, B, sd, e).x - FieldAt(-T * eps, T, B, sd, e).x) / (2.0 * eps);
                float dB = (FieldAt(B * eps, T, B, sd, e).x - FieldAt(-B * eps, T, B, sd, e).x) / (2.0 * eps);
                float3 n = normalize(N - T * dT - B * dB);
                float h = f0.x, sdf = f0.y;
                float sdfPx = sdf * pxPerUnit;
                float cov = saturate(0.5 - sdfPx);
                float r = max(_Bead.y, 0.5 * ReferenceRadius());

                // 최종 = rgb + keep * 뒤 화면
                float3 rgb = 0.0;
                float keep = 1.0;
                float vis = 0.0;

                // 접촉 그림자 (빛 반대쪽 피부) 와 가장자리 너머의 옅은 커스틱
                {
                    float shSdf = FieldAt(Ld * 0.16 * r, T, B, sd, e).y;
                    float sh = (1.0 - smoothstep(-0.02, 0.10 + 0.15 * r, shSdf)) * (1.0 - cov);
                    float m = 1.0 - 0.143 * sh;
                    rgb *= m; keep *= m;
                    float glow = smoothstep(0.22 * r, 0.0, sdf) * step(0.0, sdf) * (1.0 - smoothstep(-0.05, 0.05, FieldAt(Ld * 0.8 * r, T, B, sd, e).y));
                    rgb += 0.14 * glow * float3(1.0, 0.92, 0.80);
                    vis = max(vis, max(sh, glow));
                }

                if (cov > 0.0)
                {
                    float tn = saturate(h / (0.225 * ReferenceRadius()));
                    float3 nv = TransformWorldToViewDir(TransformObjectToWorldNormal(n));
                    float fres = pow(1.0 - saturate(dot(n, V)), 2.5);
                    // 물 = 뒤 피부 (굴절 없이 비침) 를 하늘빛 반사와 젖빛으로 덮음
                    float3 wRgb = 0.0;
                    float wKeep = 0.977;
                    float sk = saturate(0.15 + 0.85 * fres) * (0.25 + 0.30 * tn);
                    wRgb = lerp(wRgb, Sky(nv), sk); wKeep *= 1.0 - sk;
                    float mk = _Milk * (0.25 + 0.6 * tn);
                    wRgb = lerp(wRgb, float3(0.97, 0.975, 0.99), mk); wKeep *= 1.0 - mk;
                    // 커스틱: 렌즈로 모인 빛이 먼 쪽에
                    float cz = smoothstep(0.05, 0.45, dot(n - N, -Ld)) * (1.0 - 0.5 * tn);
                    wRgb += 0.35 * cz * float3(1.0, 0.97, 0.90);
                    // 덩어리 전체를 두르는 어두운 가는 테두리 (뒤 피부를 어둡게)
                    float rimPx = 1.1 + 0.02 * pxPerUnit;
                    float rim = smoothstep(-rimPx, -0.3, sdfPx) * (1.0 - smoothstep(-0.3, 0.6, sdfPx));
                    float rk = 0.75 * rim;
                    wRgb *= 1.0 - rk; wKeep = wKeep * (1.0 - rk) + 0.477 * rk;
                    // 하이라이트: 빛 쪽 둥근 셀 점 (고임 하나, 방울 윗부분 하나, 먼 쪽 작은 반사점) 과 되비친 빛의 작은 반짝임
                    float hl = 0.0;
                    {
                        float2 led = float2(dot(Ld, _Side * _FaceRight.xyz), dot(Ld, -_FaceUp.xyz));
                        led = length(led) > 1e-4 ? normalize(led) : float2(-0.7, -0.7);
                        float2 lsd = float2(dot(Ld, T), dot(Ld, B));
                        lsd = length(lsd) > 1e-4 ? normalize(lsd) : float2(-1.0, 0.0);
                        float jit = 0.004 * sin(_TearTime * 21.0);
                        float hg = _Pool.z, q3 = 0.5;
                        float x3 = _Anchor.x + 0.2 * _Pool.y + q3 * 0.78 * _Pool.y;
                        float r3 = hg * 0.5 * (1.0 - 0.45 * q3 * q3) * (0.85 + 0.25 * q3);
                        float2 pc = float2(x3, Arc32(x3) - 0.55 * r3 - 0.25 * hg * q3) + led * 0.38 * r3 + jit;
                        float pr = 0.30 * r3 * (0.7 + 0.3 * _Pool.x);
                        if (_Pool.x > 0.0) hl = max(hl, DotAt(length((e - pc) * float2(1.0, 1.25)) * _UnitW, pr * _UnitW, pxPerUnit));
                        if (_Bead.y > 1e-4)
                        {
                            float2 bc = float2(_Bead.x, 0.0) + _Bead.y * float2(-0.30, 0.0) + _Bead.y * 0.34 * float2(min(lsd.x, 0.0), lsd.y);
                            hl = max(hl, DotAt(length((sd - bc) * float2(0.85, 1.0)), 0.21 * _Bead.y, pxPerUnit));
                            float2 bc2 = float2(_Bead.x, 0.0) - _Bead.y * 0.5 * lsd;
                            hl = max(hl, 0.8 * DotAt(length(sd - bc2), 0.07 * _Bead.y, pxPerUnit));
                        }
                        float3 bounce = normalize(0.55 * _FaceRight.xyz + 0.6 * _FaceFront.xyz - 0.55 * _FaceUp.xyz);
                        hl = max(hl, smoothstep(0.994, 0.998, dot(n, normalize(bounce + V))) * 0.5);
                    }
                    float hk = hl * step(sdfPx, -1.0);
                    wRgb = lerp(wRgb, 1.0, hk); wKeep *= 1.0 - hk;
                    rgb = lerp(rgb, wRgb, cov); keep = lerp(keep, wKeep, cov);
                    vis = 1.0;
                }

                // 눈 위 물막 (눈꺼풀 안쪽만): 아래 눈꺼풀 선을 따라 밝은 젖은 선, 아래 홍채에 떨리는 반짝임
                {
                    float ya = Arc32(e.x), yl = Lid32(e.x);
                    float inside = saturate((ya - e.y) * _UnitW * pxPerUnit) * saturate((e.y - yl - 0.004) * _UnitW * pxPerUnit);
                    if (e.x < _XRange.x || e.x > _XRange.y) inside = 0.0;
                    if (inside > 0.0)
                    {
                        float3 Xw = normalize(_Side * (_FaceRight.xyz - dot(N, _FaceRight.xyz) * N));
                        float3 Yw = normalize(-_FaceUp.xyz + dot(N, _FaceUp.xyz) * N);
                        float fill = max(_Pool.x, 0.3);
                        float brim = smoothstep(0.016 + 0.01 * fill, 0.002, ya - e.y) * smoothstep(0.0, 0.004, ya - e.y);
                        float sp = 0.0;
                        [unroll] for (int k = 0; k < 3; k++)
                        {
                            float a = -0.55 + 0.55 * k;
                            float2 q = _Iris.xy + _Iris.z * 0.80 * float2(sin(a), cos(a));
                            q += 0.0045 * float2(sin(_TearTime * 23.0 + k * 2.1), cos(_TearTime * 19.0 + k * 1.3));
                            float rad = (0.010 + 0.004 * k) * (0.7 + 0.3 * fill);
                            float d = length((e - q) * float2(1.0, 1.15)) - rad;
                            sp = max(sp, (1.0 - smoothstep(-0.5, 0.8, d * _UnitW * pxPerUnit)) * (0.65 + 0.35 * sin(_TearTime * 3.0 + k * 2.0)));
                        }
                        float2 lq = (e - _Iris.xy) / 0.55;
                        float3 ns = normalize(Xw * lq.x + Yw * lq.y + _FaceFront.xyz * sqrt(max(1.0 - dot(lq, lq), 0.05)));
                        float sheen = pow(max(dot(ns, normalize(L + V)), 0.0), 40.0);
                        float f = inside * saturate(0.45 * brim * fill + 0.9 * sp + 0.10 * sheen) * (1.0 - 0.7 * cov);
                        rgb = lerp(rgb, 1.0, f); keep *= 1.0 - f;
                        vis = max(vis, f);
                    }
                }

                if (vis <= 0.001) discard;
                return half4(rgb, 1.0 - keep);
            }
            ENDHLSL
        }
    }
}
