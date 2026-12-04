using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 스테이지 분위기 설계도. 하늘, 해, 안개, 환경광, 구름바다, 떠도는 입자. 굽기가 StageAtmosphere 와 입자로 옮김
	[Serializable]
	public sealed class RorAtmosphereRecipe
	{
		[Header("Sky")]
		public Color ZenithColor = new(0.43f, 0.53f, 0.79f);
		public Color HorizonColor = new(1f, 0.70f, 0.48f);
		public Color SunDiscColor = new(1f, 0.88f, 0.70f);
		[Range(0f, 10f), Tooltip("해 원반 반지름 (도). 실제 해는 0.27도, 게임 하늘은 1에서 2")] public float SunRadius = 1.5f;
		[Range(0f, 10f), Tooltip("원반 경계가 하늘로 번지는 폭 (도)")] public float SunEdge = 0.5f;
		public Color SunHaloColor = new(1f, 0.85f, 0.65f);
		[Range(1f, 256f), Tooltip("후광 감쇠. 클수록 좁음. 12 는 20도에서 절반")] public float SunHaloExponent = 12f;
		[Range(0f, 1f), Tooltip("후광 중심 세기")] public float SunHaloStrength = 0.5f;
		[Range(0.5f, 8f), Tooltip("클수록 지평선 색 띠가 얇음")] public float HorizonExponent = 2.5f;
		public Color CloudColor = Color.white;
		[Range(0f, 1f)] public float CloudCoverage = 0.4f;
		[Range(0f, 0.8f), Tooltip("구름이 시작되는 높이 (지평선 0)")] public float CloudHeight = 0.05f;
		[Range(0.5f, 20f)] public float CloudScale = 4f;
		[Range(0f, 0.5f)] public float CloudSpeed = 0.03f;

		[Header("Sun")]
		[Tooltip("해 고도 (도)")] public float SunPitch = 30f;
		[Tooltip("빛이 향하는 방위 (도). 해는 반대쪽 하늘에 보임")] public float SunYaw = 180f;
		public Color SunColor = Color.white;
		public float SunIntensity = 1.3f;
		[Range(0f, 1f)] public float SunShadowStrength = 0.55f;

		[Header("Ambient and fog")]
		public Color AmbientSky = new(0.6f, 0.7f, 0.85f);
		public Color AmbientEquator = new(0.9f, 0.8f, 0.7f);
		public Color AmbientGround = new(0.6f, 0.5f, 0.45f);
		public Color FogColor = new(0.9f, 0.85f, 0.8f);
		[Tooltip("선형 안개 시작 (m)")] public float FogStart = 60f;
		[Tooltip("선형 안개 끝 (m)")] public float FogEnd = 260f;
		[Tooltip("메인 카메라 먼 클립 (m). 0 이면 카메라 값 유지. 원경 띠와 구조물이 들어와야 함")] public float CameraFarClip;

		public RorCloudSea CloudSea = new();
		public RorParticleLayer[] Particles = Array.Empty<RorParticleLayer>();
	}

	// 섬 아래 넓은 구름 평면. 두 겹 흐름 무늬, 거리 안개와 섞이고 먼 끝은 하늘 지평선색
	[Serializable]
	public sealed class RorCloudSea
	{
		public bool Enabled;
		[Tooltip("구름 윗면 높이 (m)")] public float Height = -30f;
		[Tooltip("평면 한 변 (m)")] public float Size = 3000f;
		[Tooltip("지평선색으로 바래기 시작하는 수평 거리 (m)")] public float HorizonFadeStart = 300f;
		[Tooltip("완전히 지평선색인 수평 거리 (m). 평면 반 변보다 짧아야 끝 직선이 안 보임")] public float HorizonFadeEnd = 1000f;
		public Color TopColor = new(0.98f, 0.83f, 0.72f);
		public Color ShadowColor = new(0.77f, 0.60f, 0.66f);
		[Tooltip("무늬 촘촘함 (1/m)")] public float Scale = 0.012f;
		[Tooltip("첫 겹 흐름 (m/s)")] public Vector2 FlowA = new(0.4f, 0.1f);
		[Tooltip("둘째 겹 흐름 (m/s)")] public Vector2 FlowB = new(0.9f, -0.2f);
		[Range(0f, 1f), Tooltip("밝은 면이 시작되는 무늬 값")] public float Threshold = 0.45f;
		[Range(0.01f, 0.5f)] public float Softness = 0.2f;
	}

	// 떠도는 입자 한 겹. 카메라를 따라가는 상자 또는 스테이지 전체 고정 상자에서 남
	[Serializable]
	public sealed class RorParticleLayer
	{
		public string Name = "particles";
		public Color Color = Color.white;
		public Color ColorAlternate = Color.white;
		[Tooltip("크기 최소와 최대 (m)")] public Vector2 Size = new(0.08f, 0.16f);
		[Tooltip("수명 최소와 최대 (초)")] public Vector2 Lifetime = new(6f, 10f);
		public int MaxParticles = 400;
		[Tooltip("땅 높이 0 기준 띠 아래와 위 (m)")] public Vector2 HeightBand = new(0.5f, 4f);
		[Tooltip("띠 위 끝에 가장 높은 단 높이를 더함")] public bool AboveTiers = true;
		[Tooltip("카메라 둘레 상자를 따라감. 끄면 스테이지 전체 상자")] public bool FollowCamera = true;
		[Tooltip("따라가는 상자 한 변 (m)")] public float FollowSize = 50f;
		[Tooltip("고정 상자를 지형 밖으로 넓히는 폭 (m)")] public float Margin;
		[Tooltip("바람과 상승 (m/s)")] public Vector3 Velocity;
		[Tooltip("흔들림 세기")] public float Wander = 0.3f;
		[Tooltip("가산 혼합 (빛나는 입자)")] public bool Additive;
		[Tooltip("수명 동안 깜박임")] public bool Flicker;
	}
}
