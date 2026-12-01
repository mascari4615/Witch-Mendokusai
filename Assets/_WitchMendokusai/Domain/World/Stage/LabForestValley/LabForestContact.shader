Shader "WM/Preview/Lab Forest Contact"
{
	SubShader
	{
		Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
		Pass
		{
			ZWrite Off
			Cull Off
			Blend SrcAlpha OneMinusSrcAlpha
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
			struct Output
			{
				float4 positionCS : SV_POSITION;
				half4 color : COLOR;
			};
			Output Vert(float3 p : POSITION, half4 color : COLOR)
			{
				Output output;
				output.positionCS = TransformObjectToHClip(p);
				output.color = half4(SRGBToLinear(color.rgb), color.a);
				return output;
			}
			half4 Frag(Output input) : SV_Target { return input.color; }
			ENDHLSL
		}
	}
}
