Shader "WM/PlayerBulletCore"
{
	// 플레이어 탄 알맹이. 불투명에 가까운 단색 밝은 덩이, 가운데는 흰 핵 가장자리는 색 띠 (구면 음영 없이도 입체로 읽힘)
	// 색은 SurvivalFeelConfig.PlayerBullet.CoreColor 가 속성 블록으로 넣음
	Properties
	{
		[HDR] _BaseColor ("Core color", Color) = (1, 0.98, 0.85, 1)
		_RimColor ("Rim color", Color) = (1, 0.7, 0.15, 1)
		_RimPower ("Rim power", Range(0.5, 6)) = 2.2
	}
	SubShader
	{
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass
		{
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend One OneMinusSrcAlpha
			ZWrite Off
			Cull Back
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			CBUFFER_START(UnityPerMaterial)
				float4 _BaseColor;
				float4 _RimColor;
				float _RimPower;
			CBUFFER_END
			struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
			struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewDirWS : TEXCOORD1; };
			Varyings Vert(Attributes input)
			{
				Varyings output;
				float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
				output.positionCS = TransformWorldToHClip(positionWS);
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				output.viewDirWS = GetWorldSpaceViewDir(positionWS);
				return output;
			}
			float4 Frag(Varyings input) : SV_Target
			{
				float facing = saturate(dot(normalize(input.normalWS), normalize(input.viewDirWS)));
				float rim = pow(1.0 - facing, _RimPower);
				float3 color = lerp(_BaseColor.rgb, _RimColor.rgb, rim);
				return float4(color, 1.0);
			}
			ENDHLSL
		}
	}
}
