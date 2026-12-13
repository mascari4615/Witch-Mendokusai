Shader "WM/FxGlowParticle"
{
	// 입자용 빛 (HDR 프리멀티플라이 합성). 0 부드러운 후광, 1 마름모, 2 백열 중심선 궤적, 3 서브컬쳐 4각 별섬광+사선 베기 임팩트
	Properties
	{
		[Enum(Glow, 0, Diamond, 1, Ribbon, 2, AnimeStarburst, 3)] _Shape ("Shape", Float) = 1
		_Falloff ("Falloff power", Range(0.3, 6)) = 1.6
		_Intensity ("Intensity", Range(0, 6)) = 2
	}
	SubShader
	{
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass
		{
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend One OneMinusSrcAlpha
			ZWrite Off
			Cull Off
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			CBUFFER_START(UnityPerMaterial)
				float _Shape;
				float _Falloff;
				float _Intensity;
			CBUFFER_END
			struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
			struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
			Varyings Vert(Attributes input)
			{
				Varyings output;
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				output.color = input.color;
				output.uv = input.uv * 2.0 - 1.0;
				return output;
			}
			float4 Frag(Varyings input) : SV_Target
			{
				if (_Shape > 2.5)
				{
					// 서브컬쳐풍 4각 크로스 별섬광 + 사선 타격 슬래시 + 백열 핵
					float2 p = input.uv;
					float r = length(p);
					float ax = abs(p.x);
					float ay = abs(p.y);
					float life = saturate(input.color.a);

					// 날카로운 주 4각 광선 (수명 줄수록 더 얇고 날카롭게 수축)
					float pinch = lerp(0.035, 0.085, life);
					float crossStar = saturate((pinch / (ax * ay + pinch * 0.85)) * saturate(1.0 - r * 0.98));
					float mainRayX = exp(-ay * (18.0 + (1.0 - life) * 16.0)) * saturate(1.0 - ax);
					float mainRayY = exp(-ax * (18.0 + (1.0 - life) * 16.0)) * saturate(1.0 - ay);

					// 45도 사선 타격 슬래시 선 + 보조 스파이크
					float2 diag = float2(p.x + p.y, p.x - p.y) * 0.70710678;
					float slashCut = exp(-abs(diag.y) * 26.0) * saturate(1.0 - abs(diag.x) * 1.05);
					float subDiag = exp(-abs(diag.x) * 24.0) * saturate(1.0 - abs(diag.y) * 1.45) * 0.55;

					float core = exp(-r * r * 18.0);
					float softAura = pow(saturate(1.0 - r), 2.8) * 0.35;
					float energy = saturate(max(max(mainRayX, mainRayY), max(slashCut, subDiag)) * 0.95 + crossStar * 0.45 + core + softAura);
					float alpha = energy * life;
					float3 hdrColor = lerp(input.color.rgb * _Intensity, float3(2.1, 2.05, 1.95), saturate(core * 0.9 + slashCut * 0.45));
					return float4(hdrColor * alpha, alpha);
				}
				if (_Shape > 1.5)
				{
					// 궤적 리본: 외곽 플라즈마 + 중앙 백열 코어 필라멘트
					float dy = abs(input.uv.y);
					float outer = pow(saturate(1.0 - dy), _Falloff);
					float coreLine = pow(saturate(1.0 - dy), _Falloff * 3.2);
					float alpha = outer * input.color.a;
					float3 rgb = lerp(input.color.rgb * _Intensity, float3(1.9, 1.9, 1.85), coreLine * 0.65);
					return float4(rgb * alpha, alpha);
				}
				float distance = _Shape < 0.5 ? length(input.uv) : (abs(input.uv.x) + abs(input.uv.y));
				float shape = pow(saturate(1.0 - distance), _Falloff);
				float alpha = shape * input.color.a;
				return float4(input.color.rgb * alpha * _Intensity, alpha);
			}
			ENDHLSL
		}
	}
}
