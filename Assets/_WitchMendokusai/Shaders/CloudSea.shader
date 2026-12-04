// 구름바다 평면: 월드 xz 두 겹 흐름 무늬 + 화소별 거리 안개 + 먼 끝 지평선색. 부유섬 스테이지 섬 아래 (RorAtmosphere 가 굽기)
// - 안개는 화소마다 계산. 꼭짓점 넷짜리 큰 사각형이라 꼭짓점 안개는 보간이 틀어짐
// - 먼 끝은 하늘 (StageSky) 지평선 아래와 같은 색 (지평선색 + 해 후광). 평면 끝과 원거리 절단 직선 지움
Shader "WM/CloudSea"
{
	Properties
	{
		_TopColor ("Top", Color) = (0.98, 0.83, 0.72, 1)
		_ShadowColor ("Shadow", Color) = (0.77, 0.60, 0.66, 1)
		_Scale ("Scale (1/m)", Float) = 0.012
		_FlowA ("Flow A (xy m/s)", Vector) = (0.4, 0.1, 0, 0)
		_FlowB ("Flow B (xy m/s)", Vector) = (0.9, -0.2, 0, 0)
		_Threshold ("Threshold", Range(0, 1)) = 0.45
		_Softness ("Softness", Range(0.01, 0.5)) = 0.2

		[Header(Horizon)]
		_HorizonColor ("Horizon", Color) = (1.00, 0.70, 0.48, 1)
		_HorizonFadeStart ("Horizon Fade Start (m)", Float) = 300
		_HorizonFadeEnd ("Horizon Fade End (m)", Float) = 1000
		_SunDirection ("Sun Direction (xyz, normalized)", Vector) = (0, 1, 0, 0)
		_SunHaloColor ("Sun Halo", Color) = (1.00, 0.85, 0.65, 1)
		_SunHaloExponent ("Sun Halo Exponent", Range(1, 256)) = 12
		_SunHaloStrength ("Sun Halo Strength", Range(0, 1)) = 0.5
	}

	SubShader
	{
		Tags
		{
			"RenderType" = "Opaque"
			"Queue" = "Geometry"
			"RenderPipeline" = "UniversalPipeline"
		}

		HLSLINCLUDE
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

		CBUFFER_START(UnityPerMaterial)
			float4 _TopColor;
			float4 _ShadowColor;
			float _Scale;
			float4 _FlowA;
			float4 _FlowB;
			float _Threshold;
			float _Softness;
			float4 _HorizonColor;
			float _HorizonFadeStart;
			float _HorizonFadeEnd;
			float4 _SunDirection;
			float4 _SunHaloColor;
			float _SunHaloExponent;
			float _SunHaloStrength;
		CBUFFER_END
		ENDHLSL

		Pass
		{
			Name "Unlit"
			Tags { "LightMode" = "UniversalForward" }

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.5
			#pragma multi_compile_fog

			#include "StageNoise.hlsl"

			struct Attributes
			{
				float4 positionOS : POSITION;
			};

			struct Varyings
			{
				float4 positionHCS : SV_POSITION;
				float3 positionWS : TEXCOORD0;
			};

			// 월드 xz 무늬 좌표. 흐름 이동량은 잡음 주기로 감음
			float FlowPattern(float2 position, float2 flow, float scale)
			{
				float2 offset = StageWrapOffset(flow * _Time.y * scale);
				return StageFbm(position * scale - offset);
			}

			Varyings vert(Attributes input)
			{
				Varyings output;
				output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
				output.positionHCS = TransformWorldToHClip(output.positionWS);
				return output;
			}

			half4 frag(Varyings input) : SV_Target
			{
				float2 position = input.positionWS.xz;
				float broad = FlowPattern(position, _FlowA.xy, _Scale);
				float fine = FlowPattern(position, _FlowB.xy, _Scale * 2.3);
				float pattern = broad * 0.65 + fine * 0.35;
				float lit = smoothstep(_Threshold - _Softness, _Threshold + _Softness, pattern);
				float3 color = lerp(_ShadowColor.rgb, _TopColor.rgb, lit);

				float4 positionCS = TransformWorldToHClip(input.positionWS);
				color = MixFog(color, ComputeFogFactor(positionCS.z));

				// 먼 끝 지평선색. 카메라 원거리 절단보다 앞에서 끝냄
				float3 offsetFromCamera = input.positionWS - _WorldSpaceCameraPos;
				float horizontalDistance = length(offsetFromCamera.xz);
				float fadeEnd = min(_HorizonFadeEnd, _ProjectionParams.z * 0.9);
				float fadeStart = min(_HorizonFadeStart, fadeEnd * 0.5);
				float horizon = smoothstep(fadeStart, fadeEnd, horizontalDistance);
				float halo = StageSunHalo(normalize(offsetFromCamera), normalize(_SunDirection.xyz), _SunHaloExponent, _SunHaloStrength);
				float3 farColor = lerp(_HorizonColor.rgb, _SunHaloColor.rgb, saturate(halo));
				color = lerp(color, farColor, horizon);
				return half4(color, 1.0);
			}
			ENDHLSL
		}

		Pass
		{
			Name "DepthOnly"
			Tags { "LightMode" = "DepthOnly" }
			ZWrite On
			ColorMask R

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			struct Attributes
			{
				float4 positionOS : POSITION;
			};

			struct Varyings
			{
				float4 positionHCS : SV_POSITION;
			};

			Varyings vert(Attributes input)
			{
				Varyings output;
				output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
				return output;
			}

			half frag(Varyings input) : SV_Target
			{
				return input.positionHCS.z;
			}
			ENDHLSL
		}
	}
	Fallback Off
}
