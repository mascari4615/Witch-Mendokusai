// 스테이지 하늘: 천정과 지평선 그러데이션 + 작은 해 원반 + 넓은 해 후광 + 구름. RorAtmosphere 가 굽기
// - SkyboxGradient (하늘 감독 SkyDirector 용) 와 별개. 해 원반 반지름과 경계를 각도 (도) 로 받음
// - 지평선 아래는 지평선색과 후광만. 구름바다 먼 끝 (CloudSea) 이 같은 색으로 섞임
Shader "WM/StageSky"
{
	Properties
	{
		_ZenithColor ("Zenith", Color) = (0.43, 0.53, 0.79, 1)
		_HorizonColor ("Horizon", Color) = (1.00, 0.70, 0.48, 1)
		_HorizonExponent ("Horizon Exponent", Range(0.5, 8)) = 2.5
		_SunDirection ("Sun Direction (xyz, normalized)", Vector) = (0, 1, 0, 0)
		_SunDiscColor ("Sun Disc", Color) = (1.00, 0.88, 0.70, 1)
		_SunRadius ("Sun Radius (deg)", Range(0, 10)) = 1.5
		_SunEdge ("Sun Edge (deg)", Range(0, 10)) = 0.5
		_SunHaloColor ("Sun Halo", Color) = (1.00, 0.85, 0.65, 1)
		_SunHaloExponent ("Sun Halo Exponent", Range(1, 256)) = 12
		_SunHaloStrength ("Sun Halo Strength", Range(0, 1)) = 0.5

		[Header(Cloud)]
		_CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
		_CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.4
		_CloudSoftness ("Cloud Softness", Range(0.001, 0.5)) = 0.15
		_CloudHeight ("Cloud Height", Range(0, 0.8)) = 0.05
		_CloudScale ("Cloud Scale", Range(0.5, 20)) = 4
		_CloudSpeed ("Cloud Speed", Range(0, 0.5)) = 0.05
	}

	SubShader
	{
		Tags
		{
			"Queue" = "Background"
			"RenderType" = "Background"
			"PreviewType" = "Skybox"
			"RenderPipeline" = "UniversalPipeline"
		}
		Cull Off
		ZWrite Off

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.5

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "StageNoise.hlsl"

			struct Attributes
			{
				float4 positionOS : POSITION;
			};

			struct Varyings
			{
				float4 positionHCS : SV_POSITION;
				float3 viewDirection : TEXCOORD0;
			};

			CBUFFER_START(UnityPerMaterial)
				float4 _ZenithColor;
				float4 _HorizonColor;
				float _HorizonExponent;
				float4 _SunDirection;
				float4 _SunDiscColor;
				float _SunRadius;
				float _SunEdge;
				float4 _SunHaloColor;
				float _SunHaloExponent;
				float _SunHaloStrength;
				float4 _CloudColor;
				float _CloudCoverage;
				float _CloudSoftness;
				float _CloudHeight;
				float _CloudScale;
				float _CloudSpeed;
			CBUFFER_END

			Varyings vert(Attributes input)
			{
				Varyings output;
				output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
				output.viewDirection = input.positionOS.xyz;
				return output;
			}

			half4 frag(Varyings input) : SV_Target
			{
				float3 direction = normalize(input.viewDirection);
				float3 sunDirection = normalize(_SunDirection.xyz);

				// 천정과 지평선
				float horizonFactor = pow(saturate(1.0 - max(direction.y, 0.0)), _HorizonExponent);
				float3 skyColor = lerp(_ZenithColor.rgb, _HorizonColor.rgb, horizonFactor);

				// 넓은 후광
				float halo = StageSunHalo(direction, sunDirection, _SunHaloExponent, _SunHaloStrength);
				skyColor = lerp(skyColor, _SunHaloColor.rgb, saturate(halo));

				// 구름. 지평선 위 평면 투영
				float upMask = saturate((direction.y - _CloudHeight) / max(0.001, 1.0 - _CloudHeight));
				float2 cloudPosition = direction.xz / max(0.05, abs(direction.y)) * _CloudScale;
				cloudPosition.x -= StageWrapOffset(float2(_Time.y * _CloudSpeed, 0.0)).x;
				float cloudNoise = StageFbm(cloudPosition);
				float cloudThreshold = 1.0 - _CloudCoverage;
				float cloudAlpha = smoothstep(cloudThreshold, cloudThreshold + _CloudSoftness, cloudNoise) * upMask;
				skyColor = lerp(skyColor, _CloudColor.rgb, cloudAlpha * _CloudColor.a);

				// 작은 해 원반. 구름 위
				float angle = degrees(acos(clamp(dot(direction, sunDirection), -1.0, 1.0)));
				float sunMask = 1.0 - smoothstep(_SunRadius, _SunRadius + max(_SunEdge, 0.001), angle);
				skyColor = lerp(skyColor, _SunDiscColor.rgb, sunMask * _SunDiscColor.a);

				return half4(skyColor, 1.0);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
