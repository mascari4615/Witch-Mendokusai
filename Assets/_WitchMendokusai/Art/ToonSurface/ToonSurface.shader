// Toon surface for native content: a lit side and a tinted shade side with an adjustable boundary, an optional rim light, a band highlight for hair, and an inverted-hull outline.
// Property names for the base map, color, cull, blend and alpha clip match the standard surface factory, so it can replace the lit or unlit shader.
// The outline, band highlight, shade richness and vertex color stay off at their defaults, so existing materials look as before.
// _WM_AvatarFade is set per renderer for characters near the camera (WMAvatarFade.hlsl), 0 leaves the surface as is.
// _OutlineSmoothNormals reads the outline direction from the tangent, where the model importer baked position-averaged normals.
// Its w holds a per-vertex width mask, 0 on inward creases where the hull would draw stray lines.
// _OutlinePixelWidth keeps the line continuous: an on-screen width that never drops under one pixel. It applies only while _OutlineWidth is above 0,
// so effects that switch the outline off by that property still work, and a wider _OutlineWidth (status rim) still wins.
// _OutlineDepthOffset pushes the hull away from the camera in meters, so shallow steps (nose, frills) draw no line over the surface
// while the silhouette keeps it.
// Vertex color (keyword _VERTEXCOLOR) multiplies the base color by the mesh color, for flat-colored parts such as face strokes that carry no texture.
// _LightBound 1 is for characters: scene light only moves the tone between _ToneFloor and _ToneCeiling and tints it by _StageTint,
// so a character stays readable in any stage. 0 multiplies the scene light as is (monsters, native content).
// A bound character takes shadows as one soft amount over the body (WMBodyShadow), so window frames and its own hair never cut across the face.
// _BackRimStrength lights the silhouette while the sun is behind the character. Only with _LightBound.
Shader "WM/Toon Surface"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base color", Color) = (1, 1, 1, 1)
        _ShadowColor ("Shade tint", Color) = (0.8, 0.86, 0.98, 1)
        _ShadowExtend ("Shade extent", Range(0, 1)) = 0.5
        _ShadeSoftness ("Shade edge softness", Range(0.001, 0.3)) = 0.04
        _ShadeRichness ("Shade color richness", Range(0, 1)) = 0
        _LightStrength ("Light strength", Range(0, 2)) = 0.9
        _AmbientStrength ("Ambient strength", Range(0, 2)) = 0.4
        [ToggleUI] _LightBound ("Bound brightness (characters)", Float) = 0
        _ToneFloor ("Tone floor (dark scene)", Range(0, 1)) = 0.4
        _ToneCeiling ("Tone ceiling (bright scene)", Range(0, 1)) = 0.8
        _ToneReference ("Scene light that reaches the ceiling", Range(0.05, 2)) = 0.75
        _StageTint ("Scene light color amount", Range(0, 1)) = 0.2
        _BackRimStrength ("Back light rim strength", Range(0, 1)) = 0
        _RimStrength ("Rim strength", Range(0, 1)) = 0.0
        _RimPower ("Rim power", Range(0.5, 8)) = 3
        _BandStrength ("Band highlight strength", Range(0, 1)) = 0
        _BandHeight ("Band highlight height", Range(-1, 1)) = 0.35
        _BandWidth ("Band highlight width", Range(0.02, 0.5)) = 0.12
        _OutlineWidth ("Outline width", Range(0, 0.02)) = 0
        _OutlineTint ("Outline tint", Color) = (0.35, 0.3, 0.32, 1)
        [ToggleUI] _OutlineSmoothNormals ("Outline uses baked smooth normals", Float) = 0
        _OutlinePixelWidth ("Outline pixel width at 1080p (0 = off)", Range(0, 6)) = 0
        _OutlineFarDistance ("Outline thins beyond this distance", Range(1, 30)) = 6
        _OutlineDepthOffset ("Outline push away from camera (m)", Range(0, 0.05)) = 0
        [HideInInspector] _WM_AvatarFade ("Avatar fade (set per renderer)", Float) = 0
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        [Toggle(_VERTEXCOLOR)] _VertexColor ("Multiply by vertex color", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Surface ("Surface", Float) = 0
        [HideInInspector] _AlphaClip ("Alpha clip", Float) = 0
        [HideInInspector] _SrcBlend ("Src blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst blend", Float) = 0
        [HideInInspector] _ZWrite ("Z write", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+400" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Assets/_WitchMendokusai/Core/Shaders/WMAvatarFade.hlsl"
        #include "Assets/_WitchMendokusai/Core/Shaders/WMToonLight.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowColor;
            half _ShadowExtend;
            half _ShadeSoftness;
            half _ShadeRichness;
            half _LightStrength;
            half _AmbientStrength;
            half _RimStrength;
            half _RimPower;
            half _BandStrength;
            half _BandHeight;
            half _BandWidth;
            half _OutlineWidth;
            half4 _OutlineTint;
            half _Cutoff;
            half _OutlineSmoothNormals;
            half _OutlinePixelWidth;
            half _OutlineFarDistance;
            half _OutlineDepthOffset;
            float _WM_AvatarFade;
            half _LightBound;
            half _ToneFloor;
            half _ToneCeiling;
            half _ToneReference;
            half _StageTint;
            half _BackRimStrength;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
            float4 tangentOS : TANGENT;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 positionWS : TEXCOORD2;
            half4 color : COLOR;
            float fogFactor : TEXCOORD3;
            half bodyShadow : TEXCOORD4;
        };
        ENDHLSL

        Pass
        {
            Name "ForwardToon"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            // 몸 표시 비트. 바닥 투영 (GroundProjection.hlsl) 이 이 자리를 건너뜀
            Stencil
            {
                Ref 128
                WriteMask 128
                Pass Replace
            }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local _VERTEXCOLOR
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                output.bodyShadow = _LightBound > 0.5h ? WMBodyShadow(position.positionWS) : 1.0h;
                return output;
            }

            half4 frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                #if defined(_VERTEXCOLOR)
                    base *= input.color;
                #endif
                #if defined(_ALPHATEST_ON)
                    clip(base.a - _Cutoff);
                #endif
                WMAvatarFadeClip(_WM_AvatarFade, input.positionCS.xy);
                float3 normal = normalize(input.normalWS);
                normal = isFrontFace ? normal : -normal;
                Light light = WMToonMainLight(input.positionWS, input.bodyShadow, _LightBound);
                WMToneRange range = { _LightBound, _ToneFloor, _ToneCeiling, _ToneReference, _StageTint };
                half3 toneLight = WMToneLight(normal, light, _LightStrength, _AmbientStrength, range);
                half lit;
                half3 color = WMToonLight(base.rgb, normal, light, _ShadowColor.rgb, _ShadowExtend, _ShadeSoftness, _ShadeRichness, toneLight, lit);
                half3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(1.0h - saturate(dot(normal, view)), _RimPower) * _RimStrength * lit;
                // Bounded characters take their highlights from the bounded light, and only into the room left below white.
                bool isBound = _LightBound > 0.5h;
                half3 highlight = isBound ? toneLight : light.color;
                if (isBound)
                    rim += WMBackRim(normal, view, light.direction, _RimPower) * _BackRimStrength;
                color += rim * highlight * (isBound ? saturate(1.0h - color) : half3(1, 1, 1));
                // A soft band across the surface at a fixed height of the view-space normal, the ring seen on shiny hair.
                half viewHeight = mul((float3x3)UNITY_MATRIX_V, normal).y;
                half band = 1.0h - smoothstep(0.0h, _BandWidth, abs(viewHeight - _BandHeight));
                color += band * _BandStrength * lit * lerp(base.rgb, half3(1, 1, 1), 0.6h) * highlight * (isBound ? saturate(1.0h - color) : half3(1, 1, 1));
                color = MixFog(color, input.fogFactor);
                return half4(color, base.a);
            }
            ENDHLSL
        }

        // Inverted hull outline: the back faces pushed out along the normal by a constant screen width, tinted from the base colour.
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            // 몸 표시 비트. 바닥 투영 (GroundProjection.hlsl) 이 이 자리를 건너뜀
            Stencil
            {
                Ref 128
                WriteMask 128
                Pass Replace
            }
            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            Varyings vertOutline(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                // Along the view ray, so the screen position stays and only the depth moves back
                positionWS -= GetWorldSpaceNormalizeViewDir(positionWS) * _OutlineDepthOffset;
                float4 clip = TransformWorldToHClip(positionWS);
                float3 outlineNormalOS = _OutlineSmoothNormals > 0.5h ? input.tangentOS.xyz : input.normalOS;
                float3 normalWS = TransformObjectToWorldNormal(outlineNormalOS);
                float2 direction = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
                direction = normalize(direction + 1e-5);
                float aspect = _ScreenParams.y / _ScreenParams.x;
                float width = _OutlineWidth;
                if (_OutlinePixelWidth > 0 && _OutlineWidth > 0)
                {
                    float pixels = _OutlinePixelWidth * (_ScreenParams.y / 1080.0) * min(1.0, _OutlineFarDistance / max(clip.w, 1e-3));
                    // One pixel is 2 / screen height in clip space
                    width = max(width, max(pixels, 1.0) * 2.0 / _ScreenParams.y);
                }
                if (_OutlineSmoothNormals > 0.5h)
                    width *= input.tangentOS.w;
                clip.xy += direction * float2(aspect, 1.0) * width * clip.w;
                output.positionCS = clip;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = normalWS;
                output.positionWS = 0;
                output.color = 1;
                output.bodyShadow = 1;
                output.fogFactor = ComputeFogFactor(clip.z);
                return output;
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(base.a - _Cutoff);
                #endif
                clip(_OutlineWidth - 1e-5);
                WMAvatarFadeClip(_WM_AvatarFade, input.positionCS.xy);
                return half4(MixFog(base.rgb * _OutlineTint.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            Varyings vertDepth(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half fragDepth(Varyings input) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip((SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor).a - _Cutoff);
                #endif
                WMAvatarFadeClip(_WM_AvatarFade, input.positionCS.xy);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
