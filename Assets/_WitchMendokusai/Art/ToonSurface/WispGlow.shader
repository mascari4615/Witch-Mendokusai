// Star wisp body for 3D monsters: an opaque toon flame (WispMeshFactory) copied from the 2D star wisp sprite.
// Orange ramp along the height (dark belly rim, orange body, yellow top), a fixed upper-right highlight, rim darkening by fresnel, a dark outline from an inverted hull.
// The face is drawn in the fragment from the direction to the bulb centre (front is +Z): two dark oval eyes with slanted angry brows, and a pale star on the belly.
// The body is rebuilt from the camera axes in the vertex stage (see TiltBasis) so a high camera still sees the flame. The tail tip sways and the whole body bobs in the vertex stage, phase per object so a crowd does not move in step. No shadow caster.
// MonsterMeshBody pushes _BaseColor (tint, status, flash) and _Emission (hit flash) through a property block.
Shader "WM/Wisp Glow"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint (rgb, from the monster body)", Color) = (1, 1, 1, 1)
        [Header(Shape (match WispShape))]
        _BulbCenterHeight ("Bulb centre height (object units)", Float) = 0.42
        _BulbRadius ("Bulb radius (object units)", Float) = 0.42
        _TailLength ("Tail length above the bulb centre (object units)", Float) = 0.68
        _TotalHeight ("Total height (object units)", Float) = 1.04
        [Header(Colour)]
        _ShadeColor ("Dark orange (belly rim, edge)", Color) = (0.64, 0.22, 0.07, 1)
        _BodyColor ("Orange (body)", Color) = (0.98, 0.55, 0.05, 1)
        _LightColor ("Yellow (top, highlight)", Color) = (0.99, 0.72, 0.10, 1)
        _EdgePower ("Rim darkening power", Range(0.5, 8)) = 2.2
        _EdgeMix ("Rim darkening mix", Range(0, 1)) = 0.75
        _HighlightMix ("Highlight mix", Range(0, 1)) = 1
        [Header(Outline)]
        _OutlineColor ("Outline color", Color) = (0.157, 0.133, 0.149, 1)
        _OutlineSize ("Outline offset (object units)", Range(0, 0.1)) = 0.03
        [Header(Face)]
        _EyeColor ("Eye and brow color", Color) = (0.16, 0.12, 0.14, 1)
        _EyeOffset ("Eye centre (x half spacing, y height) in bulb-radius units", Vector) = (0.26, 0.17, 0, 0)
        _EyeRadius ("Eye radii (x width, y height) in bulb-radius units", Vector) = (0.105, 0.14, 0, 0)
        _BrowThickness ("Brow half thickness", Range(0.01, 0.15)) = 0.055
        _StarColor ("Star color", Color) = (1, 0.93, 0.58, 1)
        _StarOffset ("Star centre in bulb-radius units", Vector) = (0, -0.4, 0, 0)
        _StarSize ("Star outer radius in bulb-radius units", Range(0.05, 0.6)) = 0.28
        _StarGlow ("Star glow", Range(0, 1)) = 0.35
        _StarStrength ("Star on or off (0 hides star and glow)", Range(0, 1)) = 1
        _BrowStrength ("Brows on or off (0 hides them)", Range(0, 1)) = 1
        [Toggle] _FaceOnly ("Draw only the eyes and brows, as a face overlay on top of other layers (use a later render queue)", Float) = 0
        _FaceShift ("Face centre shift in bulb-radius units (x toward screen right), roll in radians (y)", Vector) = (0, 0, 0, 0)
        [Header(Camera tilt)]
        _TiltAmount ("Tilt the body up toward the screen-up direction (0 upright in the world, 1 upright on screen)", Range(0, 1)) = 0.9
        [Header(Motion)]
        _FlickerAmount ("Tail sway (object units)", Range(0, 0.5)) = 0.05
        _FlickerSpeed ("Tail sway speed", Range(0, 12)) = 3.5
        _BobAmount ("Bob height (object units)", Range(0, 0.5)) = 0.05
        _BobSpeed ("Bob speed", Range(0, 8)) = 2
        [Header(Monster body feedback)]
        _Emission ("Hit flash (set by the body)", Range(0, 1)) = 0
        _FlashResponse ("How much this material whitens on hit flash", Range(0, 1)) = 1
        _Fade ("Death fade by screen-door dither, the body stays opaque (set by the death ghost, 1 leaves it unchanged)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _BulbCenterHeight;
            float _BulbRadius;
            float _TailLength;
            float _TotalHeight;
            half4 _ShadeColor;
            half4 _BodyColor;
            half4 _LightColor;
            half _EdgePower;
            half _EdgeMix;
            half _HighlightMix;
            half4 _OutlineColor;
            half _OutlineSize;
            half4 _EyeColor;
            float4 _EyeOffset;
            float4 _EyeRadius;
            half _BrowThickness;
            half4 _StarColor;
            float4 _StarOffset;
            half _StarSize;
            half _StarGlow;
            half _StarStrength;
            half _BrowStrength;
            half _FaceOnly;
            float4 _FaceShift;
            half _TiltAmount;
            half _FlickerAmount;
            half _FlickerSpeed;
            half _BobAmount;
            half _BobSpeed;
            half _Emission;
            half _FlashResponse;
            half _Fade;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float3 restPositionOS : TEXCOORD2;
        };

        // Per-object phase from the object's world position, so neighbours do not sway and bob together.
        float ObjectPhase()
        {
            float2 seed = float2(unity_ObjectToWorld._m03, unity_ObjectToWorld._m23);
            return frac(sin(dot(seed, float2(12.9898, 78.233))) * 43758.5453) * 6.2831853;
        }

        // 0 at the bulb centre and below, 1 at the tail tip.
        float TailProgress(float heightOS)
        {
            return saturate((heightOS - _BulbCenterHeight) / max(_TailLength, 1e-4));
        }

        // Sway grows toward the tail tip and is zero on the bulb. Bob moves the whole body.
        float3 MovedPosition(float3 positionOS, float phase)
        {
            float tail = TailProgress(positionOS.y);
            float weight = tail * tail;
            float sway = sin(_Time.y * _FlickerSpeed + phase) * _FlickerAmount * weight;
            return positionOS + float3(sway, sin(_Time.y * _BobSpeed + phase) * _BobAmount, 0);
        }

        // The body stands on screen, not only in the world: from a high camera an upright flame foreshortens into a ball, so the object axes are
        // rebuilt from the camera. Up leans from the world up toward the camera up by _TiltAmount, front (+Z) faces the camera, +X is screen right.
        // Scale and squash come from the object matrix columns. The object yaw is ignored on purpose (the 2D wisp is a camera-facing sprite too).
        void TiltBasis(out float3 rightAxis, out float3 upAxis, out float3 backAxis)
        {
            float3 toCamera = normalize(UNITY_MATRIX_V[2].xyz);
            float3 cameraUp = normalize(UNITY_MATRIX_V[1].xyz);
            upAxis = normalize(lerp(float3(0, 1, 0), cameraUp, _TiltAmount));
            rightAxis = normalize(cross(upAxis, toCamera));
            backAxis = cross(rightAxis, upAxis);
        }

        // Death fade without a blend state: the body is opaque (it covers what is behind it and writes depth), so it thins out by dropping a growing share of its pixels
        // in a fixed screen pattern (interleaved gradient noise). _Fade 1 draws everything, 0 nothing.
        void ClipByFade(float4 positionCS)
        {
            if (_Fade < 0.999h)
            {
                float pattern = frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))));
                clip(_Fade - pattern - 0.0001);
            }
        }

        Varyings BuildVaryings(Attributes input, float3 positionOS)
        {
            Varyings output;
            float3 moved = MovedPosition(positionOS, ObjectPhase());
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
            output.restPositionOS = input.positionOS.xyz;
            return output;
        }
        ENDHLSL

        // Outline: the same body pushed outward along its normals, back faces only, flat dark colour. Drawn first, the body covers all but the rim.
        Pass
        {
            Name "WispOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ZTest LEqual
            Cull Front

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline

            Varyings vertOutline(Attributes input)
            {
                float3 expanded = input.positionOS.xyz + normalize(input.normalOS) * _OutlineSize;
                return BuildVaryings(input, expanded);
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                clip(0.5h - _FaceOnly);
                ClipByFade(input.positionCS);
                half3 color = lerp(_OutlineColor.rgb, half3(1, 1, 1), saturate(_Emission) * _FlashResponse);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "WispColor"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            Varyings vert(Attributes input)
            {
                return BuildVaryings(input, input.positionOS.xyz);
            }

            // Eye: filled ellipse in the bulb-direction plane, front half only.
            half EyeMask(float2 flat, float side)
            {
                float2 local = (flat - float2(side * _EyeOffset.x, _EyeOffset.y)) / _EyeRadius.xy;
                return 1.0h - smoothstep(0.88h, 1.0h, length(local));
            }

            // Brow: a thick slanted segment above the eye, the inner end lower than the outer end (angry).
            half BrowMask(float2 flat, float side)
            {
                float2 inner = float2(side * (_EyeOffset.x - 0.1), _EyeOffset.y + _EyeRadius.y - 0.07);
                float2 outer = float2(side * (_EyeOffset.x + 0.12), _EyeOffset.y + _EyeRadius.y + 0.05);
                float2 along = outer - inner;
                float t = saturate(dot(flat - inner, along) / dot(along, along));
                float distanceToBrow = length(flat - (inner + along * t));
                return 1.0h - smoothstep(_BrowThickness * 0.8h, _BrowThickness, distanceToBrow);
            }

            // Signed distance to a five-point star pointing up (negative inside). Radius r, inner ratio ratio.
            float StarDistance(float2 p, float r, float ratio)
            {
                const float2 k1 = float2(0.809016994375, -0.587785252292);
                const float2 k2 = float2(-k1.x, k1.y);
                p.x = abs(p.x);
                p -= 2.0 * max(dot(k1, p), 0.0) * k1;
                p -= 2.0 * max(dot(k2, p), 0.0) * k2;
                p.x = abs(p.x);
                p.y -= r;
                float2 edge = ratio * float2(-k1.y, k1.x) - float2(0, 1);
                float along = clamp(dot(p, edge) / dot(edge, edge), 0.0, r);
                return length(p - edge * along) * sign(p.y * edge.x - p.x * edge.y);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                half3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = pow(1.0h - saturate(dot(normal, view)), _EdgePower);

                half height = saturate(input.restPositionOS.y / max(_TotalHeight, 1e-4));
                half3 color = lerp(_ShadeColor.rgb, _BodyColor.rgb, saturate(height / 0.5h));
                color = lerp(color, _LightColor.rgb, 0.5h * smoothstep(0.5h, 1.0h, height));
                color = lerp(color, _ShadeColor.rgb, fresnel * _EdgeMix);
                // Fixed highlight from the upper right toward the camera (view space), like the sprite's pale patch.
                float3 normalView = TransformWorldToViewDir(normal);
                half highlight = smoothstep(0.5h, 0.78h, dot(normalView, normalize(float3(0.45, 0.65, 0.6))));
                color = lerp(color, _LightColor.rgb, highlight * _HighlightMix);
                color *= _BaseColor.rgb;

                // Face: on the bulb only (the tail has none), front hemisphere only.
                float3 fromBulbCentre = input.restPositionOS - float3(0, _BulbCenterHeight, 0);
                float3 bulbDirection = fromBulbCentre / max(length(fromBulbCentre), 1e-4);
                half front = step(0.0, bulbDirection.z) * step(length(fromBulbCentre), _BulbRadius * 1.05) * step(fromBulbCentre.y, 0.8 * _BulbRadius);
                float2 flat = bulbDirection.xy;

                // The face can sit off the bulb centre and be rolled (the sprites of the other wisps have it to the right of centre). The star stays on the bulb.
                // the front faces the camera, so object -X is screen right: a positive shift (screen right) moves the face centre to -X
                float2 faceFlat = flat + float2(_FaceShift.x, 0.0);
                float rollSin;
                float rollCos;
                sincos(_FaceShift.y, rollSin, rollCos);
                faceFlat = float2(rollCos * faceFlat.x - rollSin * faceFlat.y, rollSin * faceFlat.x + rollCos * faceFlat.y);
                half eye = max(EyeMask(faceFlat, -1), EyeMask(faceFlat, 1));
                half brow = max(BrowMask(faceFlat, -1), BrowMask(faceFlat, 1)) * _BrowStrength;
                half faceMark = saturate(eye + brow) * front;
                clip(_FaceOnly > 0.5h ? faceMark - 0.5h : 1.0h);
                ClipByFade(input.positionCS);

                float starDistance = StarDistance((flat - _StarOffset.xy) / _StarSize, 1.0, 0.5) * _StarSize;
                half star = (1.0h - smoothstep(-0.01h, 0.015h, starDistance)) * front * (1.0h - faceMark) * _StarStrength;
                half starGlow = saturate(exp(-max(starDistance, 0.0) * 10.0)) * _StarGlow * front * _StarStrength;

                color = lerp(color, _StarColor.rgb, saturate(starGlow));
                color = lerp(color, _StarColor.rgb, star);
                color = lerp(color, _EyeColor.rgb, faceMark);
                half flash = saturate(_Emission) * _FlashResponse * (1.0h - faceMark);
                color = lerp(color, half3(1, 1, 1), flash);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
