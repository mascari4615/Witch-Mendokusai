// 구름바다 평면: 월드 xz 두 겹 흐름 무늬 + 거리 안개. 부유섬 스테이지 섬 아래 (RorAtmosphere 가 굽기)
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
		CBUFFER_END
		ENDHLSL

		Pass
		{
			Name "Unlit"
			Tags { "LightMode" = "UniversalForward" }

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_fog

			struct Attributes
			{
				float4 positionOS : POSITION;
			};

			struct Varyings
			{
				float4 positionHCS : SV_POSITION;
				float3 positionWS : TEXCOORD0;
				float fogFactor : TEXCOORD1;
			};

			float hash21(float2 p)
			{
				p = frac(p * float2(123.34, 456.21));
				p += dot(p, p + 45.32);
				return frac(p.x * p.y);
			}

			float valueNoise(float2 p)
			{
				float2 i = floor(p);
				float2 f = frac(p);
				f = f * f * (3.0 - 2.0 * f);
				float a = hash21(i);
				float b = hash21(i + float2(1, 0));
				float c = hash21(i + float2(0, 1));
				float d = hash21(i + float2(1, 1));
				return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
			}

			float fbm(float2 p)
			{
				float n = valueNoise(p) * 0.5;
				n += valueNoise(p * 2.03) * 0.25;
				n += valueNoise(p * 4.01) * 0.125;
				n += valueNoise(p * 8.07) * 0.0625;
				return n / 0.9375;
			}

			Varyings vert(Attributes input)
			{
				Varyings output;
				output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
				output.positionHCS = TransformWorldToHClip(output.positionWS);
				output.fogFactor = ComputeFogFactor(output.positionHCS.z);
				return output;
			}

			half4 frag(Varyings input) : SV_Target
			{
				float2 position = input.positionWS.xz;
				float broad = fbm((position - _FlowA.xy * _Time.y) * _Scale);
				float fine = fbm((position - _FlowB.xy * _Time.y) * _Scale * 2.3);
				float pattern = broad * 0.65 + fine * 0.35;
				float lit = smoothstep(_Threshold - _Softness, _Threshold + _Softness, pattern);
				float3 color = lerp(_ShadowColor.rgb, _TopColor.rgb, lit);
				color = MixFog(color, input.fogFactor);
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
