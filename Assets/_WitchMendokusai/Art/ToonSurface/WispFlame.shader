// Burning flame shell for 3D wisps. Drawn on the WispMeshFactory body (or a taller copy) as one layer of a stack: the same mesh is rendered three times
// (hot inner, orange middle, red outer) from materials of this shader that differ only in inflate, noise scale and colours.
// Shape comes from the vertex stage: the shell is pushed out along its normals by lobes that crawl upward, and the tail sways, so the outline licks like a fire.
// Opacity comes from the fragment stage: scrolling 3D value noise, eroded toward the tail tip (so the tip breaks into tongues), and a fresnel term that leaves the middle
// of the shell clear so the opaque face core inside stays readable. Colour is a three step ramp (red, orange, hot) driven by the noise and the height.
// Blend is premultiplied: _Solid 0 adds light like a glow, 1 covers like smoke. Transparent, no depth write, no shadow.
// The body stands on screen, not only in the world (same camera basis as WM/Wisp Glow, see TiltBasis).
// MonsterMeshBody pushes _BaseColor (tint, status, flash) and _Emission (hit flash) through a property block.
Shader "WM/Wisp Flame"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint (rgb, from the monster body)", Color) = (1, 1, 1, 1)
        [Header(Shape (match WispShape))]
        _BulbCenterHeight ("Bulb centre height (object units)", Float) = 0.42
        _TailLength ("Tail length above the bulb centre (object units)", Float) = 0.68
        _TotalHeight ("Total height (object units)", Float) = 1.04
        [Header(Colour)]
        _OuterColor ("Outer (red, cool edge)", Color) = (0.91, 0.26, 0.10, 1)
        _MidColor ("Middle (orange)", Color) = (1.0, 0.62, 0.15, 1)
        _HotColor ("Hot (near white yellow)", Color) = (1.0, 0.95, 0.65, 1)
        _Brightness ("Colour brightness (above 1 blooms with HDR)", Range(0.2, 4)) = 1.4
        [Header(Flame body)]
        _Inflate ("Shell offset along the normal (object units, negative sinks into the core)", Range(-0.2, 0.4)) = 0.06
        _Lobes ("Lobes around the shell", Range(1, 12)) = 5
        _LobeAmount ("Lobe push (object units)", Range(0, 0.3)) = 0.07
        _LobeSpeed ("Lobe crawl speed", Range(0, 12)) = 4
        _Rise ("How much the tail stretches up with the noise (object units)", Range(0, 0.6)) = 0.18
        [Header(Ribbon tongues)]
        _Ribbon ("0 shell on the wisp body, 1 flat ribbon tongues", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _TongueFlicker ("Tongue length flicker (fraction)", Range(0, 0.6)) = 0.25
        [Header(Noise)]
        _NoiseScale ("Noise scale", Range(0.5, 12)) = 3.2
        _ScrollSpeed ("Noise scroll speed (up)", Range(0, 8)) = 2.2
        _Erode ("Erosion toward the tail tip", Range(0, 2)) = 0.9
        _Bias ("Opacity bias (up fills the shell)", Range(-0.6, 0.8)) = 0.25
        _Soft ("Edge softness", Range(0.02, 0.6)) = 0.18
        _BottomErode ("Erosion on the underside of the bulb (0 keeps a smooth round belly, up frays it into flame)", Range(0, 2)) = 0
        _EdgeErode ("Extra erosion at the silhouette (breaks the smooth rim)", Range(0, 1.5)) = 0.45
        [Header(View)]
        _CenterAlpha ("Opacity where the shell faces the camera", Range(0, 1)) = 0.12
        _EdgePower ("Fresnel power (higher keeps the centre clear longer)", Range(0.3, 6)) = 1.4
        _Opacity ("Overall opacity", Range(0, 1)) = 0.9
        _Fade ("Death fade, multiplies the opacity (set by the death ghost, 1 leaves it unchanged)", Range(0, 1)) = 1
        _Solid ("0 adds light, 1 covers", Range(0, 1)) = 0.35
        [Header(Camera tilt)]
        _TiltAmount ("Tilt the body up toward the screen-up direction", Range(0, 1)) = 0.9
        [Header(Motion)]
        _Sway ("Tail sway (object units)", Range(0, 0.5)) = 0.07
        _SwaySpeed ("Tail sway speed", Range(0, 12)) = 3.5
        _BobAmount ("Bob height (object units)", Range(0, 0.5)) = 0.05
        _BobSpeed ("Bob speed", Range(0, 8)) = 2
        [Header(Monster body feedback)]
        _Emission ("Hit flash (set by the body)", Range(0, 1)) = 0
        _FlashResponse ("How much this material whitens on hit flash", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "WispFlame"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _BulbCenterHeight;
                float _TailLength;
                float _TotalHeight;
                half4 _OuterColor;
                half4 _MidColor;
                half4 _HotColor;
                half _Brightness;
                half _Inflate;
                half _Lobes;
                half _LobeAmount;
                half _LobeSpeed;
                half _Rise;
                half _Ribbon;
                half _TongueFlicker;
                half _EdgeErode;
                half _BottomErode;
                half _NoiseScale;
                half _ScrollSpeed;
                half _Erode;
                half _Bias;
                half _Soft;
                half _CenterAlpha;
                half _EdgePower;
                half _Opacity;
                half _Fade;
                half _Solid;
                half _TiltAmount;
                half _Sway;
                half _SwaySpeed;
                half _BobAmount;
                half _BobSpeed;
                half _Emission;
                half _FlashResponse;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 seed : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 restPositionOS : TEXCOORD2;
                float phase : TEXCOORD3;
                float3 ribbon : TEXCOORD4; // uv.x, uv.y, seed
            };

            // Per-object phase from the object's world position, so neighbours do not burn in step.
            float ObjectPhase()
            {
                float2 seed = float2(unity_ObjectToWorld._m03, unity_ObjectToWorld._m23);
                return frac(sin(dot(seed, float2(12.9898, 78.233))) * 43758.5453) * 6.2831853;
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise(float3 p)
            {
                float3 cell = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash31(cell);
                float n100 = Hash31(cell + float3(1, 0, 0));
                float n010 = Hash31(cell + float3(0, 1, 0));
                float n110 = Hash31(cell + float3(1, 1, 0));
                float n001 = Hash31(cell + float3(0, 0, 1));
                float n101 = Hash31(cell + float3(1, 0, 1));
                float n011 = Hash31(cell + float3(0, 1, 1));
                float n111 = Hash31(cell + float3(1, 1, 1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y), lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            float Fbm(float3 p)
            {
                return ValueNoise(p) * 0.55 + ValueNoise(p * 2.03 + 7.1) * 0.3 + ValueNoise(p * 4.1 + 13.7) * 0.15;
            }

            // The body stands on screen: up leans toward the camera up, front (+Z) faces the camera, +X is screen right. Scale from the object matrix columns.
            void TiltBasis(out float3 rightAxis, out float3 upAxis, out float3 backAxis)
            {
                float3 toCamera = normalize(UNITY_MATRIX_V[2].xyz);
                float3 cameraUp = normalize(UNITY_MATRIX_V[1].xyz);
                upAxis = normalize(lerp(float3(0, 1, 0), cameraUp, _TiltAmount));
                rightAxis = normalize(cross(upAxis, toCamera));
                backAxis = cross(rightAxis, upAxis);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float phase = ObjectPhase();
                float3 rest = input.positionOS.xyz;
                float tail = saturate((rest.y - _BulbCenterHeight) / max(_TailLength, 1e-4));
                float height = saturate(rest.y / max(_TotalHeight, 1e-4));
                float around = atan2(rest.z, rest.x);
                float time = _Time.y;

                // lobes crawl up the shell and grow toward the tail, so the upper outline is ragged and the belly stays round
                float lobe = sin(around * _Lobes + time * _LobeSpeed + rest.y * 7.0 + phase) * 0.5 + 0.5;
                float lobeWeight = 0.35 + 0.65 * smoothstep(0.1, 0.9, height);
                float push = _Inflate + _LobeAmount * lobe * lobeWeight;
                float3 moved = rest + normalize(input.normalOS) * push;
                // ribbon tongues: flicker in length about the base, sway toward the tip with a per-tongue phase, no normal push
                float seed = input.seed.x;
                float along = input.uv.y;
                float3 ribbonMoved = rest;
                float flicker = 1.0 + (Fbm(float3(seed * 17.0, time * 1.7, seed * 5.0)) - 0.5) * 2.0 * _TongueFlicker;
                ribbonMoved.y = _BulbCenterHeight + (rest.y - _BulbCenterHeight) * flicker;
                ribbonMoved.x += sin(time * (_SwaySpeed + seed * 2.0) + seed * 6.2831 + phase + along * 4.5) * _Sway * 1.6 * along * along;
                moved = lerp(moved, ribbonMoved, _Ribbon);
                // the tail stretches up by a slow noise and sways sideways, more toward the tip
                float stretch = Fbm(float3(rest.x * 2.0, time * 0.9, rest.z * 2.0) + phase);
                moved.y += _Rise * tail * stretch;
                moved.x += sin(time * _SwaySpeed + phase + rest.y * 4.0) * _Sway * tail * tail;
                moved.y += sin(time * _BobSpeed + phase) * _BobAmount;

                float3 rightAxis;
                float3 upAxis;
                float3 backAxis;
                TiltBasis(rightAxis, upAxis, backAxis);
                float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
                float3 pivot = unity_ObjectToWorld._m03_m13_m23;
                float3 positionWS = pivot + rightAxis * (moved.x * scale.x) + upAxis * (moved.y * scale.y) + backAxis * (moved.z * scale.z);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = normalize(rightAxis * input.normalOS.x + upAxis * input.normalOS.y + backAxis * input.normalOS.z);
                output.restPositionOS = rest;
                output.phase = phase;
                output.ribbon = float3(input.uv, input.seed.x);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                half3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half edge = 1.0h - saturate(dot(normal, view));

                float3 rest = input.restPositionOS;
                float tail = saturate((rest.y - _BulbCenterHeight) / max(_TailLength, 1e-4));
                float height = saturate(rest.y / max(_TotalHeight, 1e-4));
                float3 samplePoint = rest * _NoiseScale + float3(0, -_Time.y * _ScrollSpeed, 0) + input.phase;
                float noise = Fbm(samplePoint);
                if (_Ribbon > 0.5)
                {
                    // flat tongue: the width and the length both come from the uv, the noise bites the edges and the tip
                    float across = abs(input.ribbon.x * 2.0 - 1.0);
                    float along = input.ribbon.y;
                    float ribbonNoise = Fbm(float3(input.ribbon.x * 2.2 + input.ribbon.z * 9.0, along * 2.8 - _Time.y * _ScrollSpeed, input.ribbon.z * 13.0));
                    float ribbonDensity = ribbonNoise * 1.2 + (1.0 - along) * 0.9 - across * 0.95 - 0.28 + _Bias * 0.5;
                    half ribbonAlpha = smoothstep(0.0h, _Soft, ribbonDensity) * _Opacity * _Fade;
                    half ribbonHeat = saturate((1.0 - along) * 0.8 + (1.0 - across) * 0.3 + ribbonNoise * 0.25 - 0.32);
                    half3 ribbonColor = lerp(_OuterColor.rgb, _MidColor.rgb, smoothstep(0.15h, 0.5h, ribbonHeat));
                    ribbonColor = lerp(ribbonColor, _HotColor.rgb, smoothstep(0.66h, 1.0h, ribbonHeat));
                    ribbonColor *= _Brightness * _BaseColor.rgb;
                    ribbonColor = lerp(ribbonColor, half3(1, 1, 1) * _Brightness, saturate(_Emission) * _FlashResponse);
                    return half4(ribbonColor * ribbonAlpha, ribbonAlpha * _Solid);
                }

                // density: noise minus an erosion that grows up the tail, so the tip splits into tongues and the belly stays whole
                float belly = saturate((_BulbCenterHeight - rest.y) / max(_BulbCenterHeight, 1e-4));
                float density = noise - tail * tail * _Erode + _Bias - edge * edge * _EdgeErode - belly * belly * _BottomErode;
                half alpha = smoothstep(0.0h, _Soft, density);
                half viewAlpha = lerp(_CenterAlpha, 1.0h, pow(edge, _EdgePower));
                alpha *= viewAlpha * _Opacity * _Fade;

                // hot where the noise is dense and low on the body, cool at the edge and the tip
                half heat = saturate(noise * 1.1 + (1.0 - height) * 0.35 - edge * 0.35 - tail * 0.25);
                half3 color = lerp(_OuterColor.rgb, _MidColor.rgb, smoothstep(0.2h, 0.55h, heat));
                color = lerp(color, _HotColor.rgb, smoothstep(0.55h, 0.9h, heat));
                color *= _Brightness * _BaseColor.rgb;
                color = lerp(color, half3(1, 1, 1) * _Brightness, saturate(_Emission) * _FlashResponse);
                return half4(color * alpha, alpha * _Solid);
            }
            ENDHLSL
        }
    }
}
