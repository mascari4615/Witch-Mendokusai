// Translucent toon jelly for 3D monster bodies (slime): a see-through body that thickens toward its silhouette, colour from the object-space height, banded toon shade, one small soft highlight, rim light and an opaque inverted-hull outline.
// Colour comes from the height gradient times _BaseColor.rgb, so the monster mesh body can keep pushing hit flash and status tint through _BaseColor. Opacity is its own properties and never reads _BaseColor.a.
// Pass order inside the transparent queue follows the URP tag order: depth prepass (SRPDefaultUnlit) writes the front surface only, so back faces never show through; colour (UniversalForward) blends over it; outline (UniversalForwardOnly) draws last.
// No shadow caster: a translucent body casting a full dark shadow reads wrong next to the 2D sprites.
// Opaque parts (sprout, face) use the same shader with _ColorZWrite on and the prepass off; a merged detail mesh carries its colours and face mask in the vertex colour (_UseVertexColor).
Shader "WM/Jelly Toon"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint (rgb, from the monster body)", Color) = (1, 1, 1, 1)
        [Header(Height gradient)]
        _BottomColor ("Bottom color", Color) = (0.25, 0.55, 0.16, 1)
        _TopColor ("Top color", Color) = (0.66, 0.86, 0.42, 1)
        _HeightMin ("Gradient start height (object units)", Float) = 0
        _HeightMax ("Gradient end height (object units)", Float) = 1
        _GradientPower ("Gradient curve", Range(0.2, 4)) = 1
        _GradientSteps ("Gradient bands (0 = smooth)", Range(0, 8)) = 0
        [Header(Opacity)]
        _OpacityCenter ("Opacity facing the camera", Range(0, 1)) = 0.7
        _OpacityEdge ("Opacity at the silhouette", Range(0, 1)) = 0.95
        [Enum(Off, 0, On, 1)] _ColorZWrite ("Colour pass writes depth (opaque parts: turn on and switch the depth prepass off)", Float) = 0
        _EdgePower ("Edge falloff power", Range(0.5, 8)) = 2.5
        _EdgeDarken ("Edge darken", Range(0, 1)) = 0.35
        _EdgeSaturation ("Edge saturation boost", Range(0, 1)) = 0.3
        [Header(Toon shade)]
        _ShadowColor ("Shade tint", Color) = (0.62, 0.72, 0.6, 1)
        _DeepShadowColor ("Deep shade tint", Color) = (0.42, 0.52, 0.45, 1)
        _ShadeThreshold ("Shade boundary", Range(0, 1)) = 0.5
        _DeepShadeThreshold ("Deep shade boundary", Range(0, 1)) = 0.25
        _ShadeSoftness ("Shade edge softness", Range(0.001, 0.3)) = 0.03
        _LightStrength ("Light strength", Range(0, 2)) = 0.85
        _AmbientStrength ("Ambient strength", Range(0, 2)) = 0.35
        [Header(Highlight)]
        _HighlightColor ("Highlight color", Color) = (0.86, 0.94, 0.66, 1)
        _HighlightStrength ("Highlight strength (0..1 blend toward the color)", Range(0, 1)) = 0.85
        _HighlightDirection ("Highlight spot direction (view space, x right, y up, z toward camera)", Vector) = (-0.45, 0.55, 0.7, 0)
        _HighlightSize ("Highlight size", Range(0.0001, 0.3)) = 0.002
        _HighlightSoftness ("Highlight edge softness", Range(0.0001, 0.2)) = 0.002
        _HighlightMinHeight ("Highlight lowest height (0..1)", Range(0, 1)) = 0.55
        [Header(Rim)]
        _RimColor ("Rim color", Color) = (0.85, 1, 0.7, 1)
        _RimStrength ("Rim strength", Range(0, 2)) = 0.35
        _RimPower ("Rim power", Range(0.5, 8)) = 3
        [Header(Outline)]
        _OutlineColor ("Outline color", Color) = (0.1, 0.22, 0.08, 1)
        _OutlineWidth ("Outline width (screen)", Range(0, 0.02)) = 0.004
        [Header(Painted face (old models with the face in the texture))]
        _BaseMap ("Painted face map", 2D) = "white" {}
        _PaintedFaceStrength ("Painted face strength", Range(0, 1)) = 0
        _PaintedFaceCut ("Painted face darkness cut", Range(0, 1)) = 0.18
        _FaceColor ("Painted face color", Color) = (0.08, 0.1, 0.06, 1)
        [Header(Vertex colour details (merged sprout and face))]
        [Toggle] _UseVertexColor ("Use vertex colour (rgb colour, alpha 1 = face)", Float) = 0
        [Toggle] _ShowFace ("Show face (off drops the face vertices)", Float) = 1
        [Header(Monster body feedback)]
        _Emission ("Hit flash (set by the body)", Range(0, 1)) = 0
        _FlashResponse ("How much this material whitens on hit flash", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-1" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _BottomColor;
            half4 _TopColor;
            float _HeightMin;
            float _HeightMax;
            half _GradientPower;
            half _GradientSteps;
            half _OpacityCenter;
            half _OpacityEdge;
            half _EdgePower;
            half _EdgeDarken;
            half _EdgeSaturation;
            half4 _ShadowColor;
            half4 _DeepShadowColor;
            half _ShadeThreshold;
            half _DeepShadeThreshold;
            half _ShadeSoftness;
            half _LightStrength;
            half _AmbientStrength;
            half4 _HighlightColor;
            half _HighlightStrength;
            float4 _HighlightDirection;
            half _HighlightSize;
            half _HighlightSoftness;
            half _HighlightMinHeight;
            half4 _RimColor;
            half _RimStrength;
            half _RimPower;
            half4 _OutlineColor;
            half _OutlineWidth;
            half _PaintedFaceStrength;
            half _PaintedFaceCut;
            half4 _FaceColor;
            half _UseVertexColor;
            half _ShowFace;
            half _Emission;
            half _FlashResponse;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 positionWS : TEXCOORD2;
            float height : TEXCOORD3;
            half4 color : TEXCOORD4;
        };

        // Merged detail mesh: vertex rgb is the part colour, vertex alpha marks the face (1) against body and sprout (0).
        // With _UseVertexColor off the mesh colours are ignored, so meshes without colours keep the old look.
        // The FBX colours are authored like material colours (sRGB numbers), but mesh colours reach the shader unconverted, so they are linearised here to match.
        half4 DetailColor(half4 vertexColor)
        {
            #if !defined(UNITY_COLORSPACE_GAMMA)
            vertexColor.rgb = SRGBToLinear(vertexColor.rgb);
            #endif
            return _UseVertexColor > 0.5h ? vertexColor : half4(1, 1, 1, 0);
        }

        // The face is dropped (not hidden by alpha, so it costs no blending) when the material shows no face.
        void ClipHiddenFace(half faceMask)
        {
            clip(_ShowFace > 0.5h || faceMask < 0.5h ? 1.0h : -1.0h);
        }

        // Height along world up, measured in object units, so squash by transform scale or by bones keeps the gradient on the body.
        float ObjectHeight(float3 positionOS)
        {
            float3 upOS = normalize(mul((float3x3)GetWorldToObjectMatrix(), float3(0, 1, 0)));
            return saturate((dot(positionOS, upOS) - _HeightMin) / max(_HeightMax - _HeightMin, 1e-4));
        }

        half3 Saturate(half3 color, half amount)
        {
            half luma = dot(color, half3(0.299h, 0.587h, 0.114h));
            return max(0, lerp(luma.xxx, color, 1.0h + amount));
        }
        ENDHLSL

        // Front surface depth only. Keeps the far side of the body and its own folds from showing through the near side.
        Pass
        {
            Name "JellyDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                half faceMask : TEXCOORD0;
            };

            DepthVaryings vertDepth(Attributes input)
            {
                DepthVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.faceMask = DetailColor(input.color).a;
                return output;
            }

            half4 fragDepth(DepthVaryings input) : SV_Target
            {
                ClipHiddenFace(input.faceMask);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "JellyColor"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ColorZWrite]
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.height = ObjectHeight(input.positionOS.xyz);
                output.color = DetailColor(input.color);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half faceMask = input.color.a;
                ClipHiddenFace(faceMask);
                float3 normal = normalize(input.normalWS);
                half3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half height = pow(saturate(input.height), _GradientPower);
                // Bands like the pixel-art slimes: the gradient snaps to a few flat steps.
                height = _GradientSteps >= 1.0h ? saturate(floor(height * _GradientSteps + 0.5h) / _GradientSteps) : height;
                // Sprout: vertex colour times the height gradient (the gradient colours act as shade factors). Face: its flat vertex colour.
                half3 gradient = lerp(_BottomColor.rgb, _TopColor.rgb, height);
                half3 base = lerp(gradient * input.color.rgb, input.color.rgb, faceMask) * _BaseColor.rgb;

                half edge = pow(1.0h - saturate(dot(normal, view)), _EdgePower);
                half3 edgeColor = Saturate(base, _EdgeSaturation) * (1.0h - _EdgeDarken * (1.0h - faceMask));
                base = lerp(base, edgeColor, edge);

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half facing = (dot(normal, light.direction) * 0.5h + 0.5h) * lerp(0.5h, 1.0h, light.shadowAttenuation);
                half lit = smoothstep(_ShadeThreshold - _ShadeSoftness, _ShadeThreshold + _ShadeSoftness, facing);
                half notDeep = smoothstep(_DeepShadeThreshold - _ShadeSoftness, _DeepShadeThreshold + _ShadeSoftness, facing);
                half3 color = lerp(base * _DeepShadowColor.rgb, base * _ShadowColor.rgb, notDeep);
                color = lerp(color, base, lit);
                color *= light.color * _LightStrength + SampleSH(normal) * _AmbientStrength;

                // One small soft dot like the one painted on the 2D sprite: anchored in view space (upper left of the body on screen),
                // so it stays put when the body turns or the light moves. fwidth widens the edge to at least about a pixel so it never stair-steps.
                float3 normalVS = TransformWorldToViewDir(normal, true);
                float spotDistance = 1.0 - saturate(dot(normalVS, normalize(_HighlightDirection.xyz)));
                float spotAntialias = fwidth(spotDistance);
                half spot = 1.0h - smoothstep(_HighlightSize - spotAntialias, _HighlightSize + _HighlightSoftness + spotAntialias, spotDistance);
                spot *= smoothstep(_HighlightMinHeight, _HighlightMinHeight + 0.1h, input.height);
                color = lerp(color, _HighlightColor.rgb, spot * _HighlightStrength);

                half rim = pow(1.0h - saturate(dot(normal, view)), _RimPower) * _RimStrength * lit * (1.0h - faceMask);
                color += rim * _RimColor.rgb;

                half alpha = lerp(_OpacityCenter, _OpacityEdge, edge);
                // The highlight sits on the surface, so it stays solid instead of fading to grey over the ground.
                alpha = max(alpha, saturate(spot * _HighlightStrength));

                // Old models carry eyes and mouth in the texture: dark texels become the face colour and go opaque.
                half4 painted = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half paintedLuma = dot(painted.rgb, half3(0.299h, 0.587h, 0.114h));
                half face = (1.0h - smoothstep(_PaintedFaceCut, _PaintedFaceCut + 0.06h, paintedLuma)) * _PaintedFaceStrength;
                color = lerp(color, _FaceColor.rgb * _BaseColor.rgb, face);
                alpha = lerp(alpha, 1.0h, face);

                // The face stays dark on hit flash so the expression still reads.
                color = lerp(color, half3(1, 1, 1), saturate(_Emission) * _FlashResponse * (1.0h - faceMask));
                return half4(color, alpha);
            }
            ENDHLSL
        }

        // Inverted hull outline, opaque, constant width on screen. Drawn after the body so it only shows around the silhouette.
        Pass
        {
            Name "JellyOutline"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline

            struct OutlineVaryings
            {
                float4 positionCS : SV_POSITION;
                half faceMask : TEXCOORD0;
            };

            OutlineVaryings vertOutline(Attributes input)
            {
                OutlineVaryings output;
                half faceMask = DetailColor(input.color).a;
                float4 clip = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float2 direction = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
                direction = normalize(direction + 1e-5);
                float aspect = _ScreenParams.y / _ScreenParams.x;
                // Face vertices get no hull: eyes and mouth are flat decals on the body, an outline would thicken them.
                clip.xy += direction * float2(aspect, 1.0) * _OutlineWidth * (1.0 - faceMask) * clip.w;
                output.positionCS = clip;
                output.faceMask = faceMask;
                return output;
            }

            half4 fragOutline(OutlineVaryings input) : SV_Target
            {
                clip(_OutlineWidth - 1e-5);
                // No hull on the face at all (its zero-width back faces would only z-fight with the face itself).
                clip(0.5h - input.faceMask);
                half3 color = lerp(_OutlineColor.rgb * _BaseColor.rgb, half3(1, 1, 1), saturate(_Emission) * _FlashResponse);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
