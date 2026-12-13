Shader "WM/SurvivalFeelParticle"
{
	Properties
	{
		[Toggle] _Ring ("Ring shape", Float) = 0
		_RingWidth ("Ring width", Range(0.02, 0.5)) = 0.16
	}
	SubShader
	{
		Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass
		{
			// 서브컬쳐풍 에너지 충격파(방사 톱니 + 백열 중심선 + 수명 분해)와 날카로운 유성 스파크 바늘
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend One OneMinusSrcAlpha
			ZTest LEqual
			ZWrite Off
			Cull Off
			Offset -1, -1
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			CBUFFER_START(UnityPerMaterial)
				float _Ring;
				float _RingWidth;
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
				float life = saturate(input.color.a);
				if (_Ring > 0.5)
				{
					float radius = length(input.uv);
					float angle = atan2(input.uv.y, input.uv.x);
					// 다중 고조파로 애니풍 충격파 톱니와 에너지 아크 형성
					float waveA = sin(angle * 7.0 + 0.6);
					float waveB = sin(angle * 13.0 - 1.4);
					float waveC = sin(angle * 23.0 + 2.2);
					float spike = waveA * 0.45 + waveB * 0.35 + waveC * 0.2;
					float outerR = 0.92 + spike * 0.065;
					float width = max(0.035, _RingWidth * (0.45 + 0.85 * life));
					float innerR = outerR - width * (0.75 + 0.35 * saturate(spike * 0.5 + 0.5));

					float outerEdge = smoothstep(outerR + 0.045, outerR - 0.015, radius);
					float innerEdge = smoothstep(innerR - 0.03, innerR + 0.025, radius);
					float ringBody = outerEdge * innerEdge;

					// 수명 후반에 아크 조각으로 갈라지며 소멸
					float arcNoise = saturate(0.5 + 0.5 * (waveA * 0.6 + waveB * 0.4));
					float dissolve = smoothstep(1.0 - life * 1.35, 1.0 - life * 1.35 + 0.25, arcNoise);
					float coreLine = smoothstep(outerR - width * 0.42, outerR - width * 0.14, radius) * outerEdge;
					float softHalo = exp(-abs(radius - outerR) * 14.0) * 0.42 * life;

					float alpha = saturate((ringBody * dissolve + softHalo) * life);
					float3 hdrColor = lerp(input.color.rgb * 1.55, float3(1.9, 1.85, 1.75), saturate(coreLine * 0.85));
					return float4(hdrColor * alpha, alpha);
				}
				else
				{
					// 비대칭 테이퍼 유성 스파크 바늘 (앞쪽 날카로운 핵, 뒤쪽 가느다란 꼬리)
					float x = input.uv.x;
					float y = abs(input.uv.y);
					float taper = x > 0.0 ? saturate(1.0 - x) : pow(saturate(1.0 + x), 1.65);
					float halfThickness = max(0.001, taper * (0.24 + 0.18 * life));
					float needle = smoothstep(halfThickness + 0.06, halfThickness * 0.35, y);
					float headGlow = exp(-((x - 0.28) * (x - 0.28) * 9.0 + y * y * 24.0));
					float coreLine = smoothstep(halfThickness * 0.55 + 0.02, 0.0, y) * smoothstep(-0.85, 0.35, x);

					float mask = saturate(needle * smoothstep(-1.0, -0.55, x) * smoothstep(1.0, 0.65, x) + headGlow * 0.65);
					float alpha = mask * life;
					float3 hdrColor = lerp(input.color.rgb * 1.6, float3(2.0, 1.95, 1.85), saturate(coreLine * 0.75 + headGlow * 0.55));
					return float4(hdrColor * alpha, alpha);
				}
			}
			ENDHLSL
		}
	}
}
