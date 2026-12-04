using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 스테이지 지형 종류. Floating 은 부유섬 (Roost), 나머지는 바닥 격자
	public enum RorStageKind
	{
		Floating = 0,
		Plain = 1,
		Canyon = 2,
	}

	// 단을 낮은 단 높이까지 깎는 굽은 물길이나 협곡. 바닥 폭은 FloorHalfWidth 의 두 배 이상
	[Serializable]
	public sealed class RorChannel
	{
		public string Name = "channel";
		public Vector2[] Path = Array.Empty<Vector2>();
		[Tooltip("완전히 깎인 바닥 폭의 절반 (m). 가장 좁은 곳 기준")] public float FloorHalfWidth = 8f;
		[Tooltip("바닥 끝에서 위 단까지 벽이 서는 폭 (m)")] public float WallWidth = 8f;
		[Tooltip("벽 시작선이 바깥으로만 밀리는 최대 거리 (m). 바닥을 좁히지 않음")] public float EdgeWobble = 3f;
		[Tooltip("벽 시작선 일그러짐 파장 (m)")] public float EdgeWobbleWavelength = 23f;
		public float Height;
	}

	// 지층 옆면으로 솟은 사암 덩이. 윗면은 거의 평평
	[Serializable]
	public sealed class RorMesa
	{
		public string Name = "mesa";
		public Vector2 Center;
		public Vector2 Radii = new(10f, 8f);
		[Range(0f, 0.6f), Tooltip("윤곽 일그러짐")] public float OutlineWarp = 0.2f;
		public float Height = 20f;
		[Tooltip("윤곽 밖으로 옆면이 퍼지는 폭 (m)")] public float SideWidth = 5f;
		[Tooltip("윗면 굴곡 진폭 (m)")] public float TopUndulation = 0.6f;
		public int Seed;
	}

	// 바닥 격자 스테이지의 땅, 둘레 벽, 먼 산 고리 수치
	[Serializable]
	public sealed class RorGround
	{
		[Tooltip("격자와 놀이 구역의 가운데 (m)")] public Vector2 Center;
		[Tooltip("정사각 격자 한 변 (m)")] public float Size = 220f;
		[Tooltip("모서리 흔들림 잡음의 시작 어긋남")] public float NoiseOffset = 137f;
		[Tooltip("격자 칸 한 변 (m)")] public float CellSize = 1f;

		[Header("Play area and rim")]
		[Tooltip("둘레 벽이 시작되는 놀이 구역 반지름 (m)")] public Vector2 PlayRadii = new(70f, 58f);
		[Range(0f, 0.4f), Tooltip("놀이 구역 윤곽 일그러짐")] public float OutlineWarp = 0.1f;
		[Tooltip("윤곽에서 벽 꼭대기까지 오르는 폭 (m)")] public float RimWidth = 26f;
		[Tooltip("벽 꼭대기 높이 (m). 가장 높은 단보다 높아야 격자 끝이 안 보임")] public float RimHeight = 24f;
		[Tooltip("벽 꼭대기 높낮이 진폭 (m). 각도에만 따라 바뀜")] public float RimNoise = 3f;
		[Tooltip("격자 끝 안쪽에서 무조건 벽 꼭대기로 오르는 띠 (m)")] public float BorderBand = 12f;
		[Range(0f, 1f), Tooltip("벽의 바위 질감 비율")] public float RimRock = 0.4f;

		[Header("Rolling ground")]
		[Tooltip("큰 기복 진폭 (m)")] public float RollAmplitude = 1f;
		[Tooltip("큰 기복 파장 (m)")] public float RollWavelength = 44f;
		[Tooltip("잔 기복 진폭 (m)")] public float DetailAmplitude = 0.3f;
		[Tooltip("잔 기복 파장 (m)")] public float DetailWavelength = 11f;
		[Tooltip("기복 좌표를 비트는 거리 (m)")] public float WarpAmplitude = 14f;
		[Tooltip("비틀기 파장 (m)")] public float WarpWavelength = 70f;
		[Tooltip("단 경계 일그러짐 파장 (m)")] public float TierWarpWavelength = 48f;
		[Range(0f, 1f), Tooltip("경사 위 기복 비율")] public float RampNoiseScale = 0.2f;

		[Header("Entry")]
		[Tooltip("진입 자리 둘레 완전 평지 반지름 (m)")] public float EntryFlatRadius = 12f;
		[Tooltip("평지 밖에서 기복이 다 살아나는 폭 (m)")] public float EntryFadeWidth = 10f;

		[Header("Strata")]
		[Tooltip("지층 단 간격 (m)")] public float StrataSpacing = 1.75f;
		[Range(0f, 0.9f), Tooltip("지층 단 평평한 비율. 클수록 턱이 가파름")] public float StrataSharpness = 0.5f;
		[Range(0f, 1f), Tooltip("절벽과 벽에 지층을 입히는 세기. 0 이면 없음")] public float StrataStrength;

		public RorChannel[] Channels = Array.Empty<RorChannel>();
		public RorMesa[] Mesas = Array.Empty<RorMesa>();

		[Header("Far ring")]
		[Tooltip("산이 솟기 시작하는 반지름 (m). 고리 메시는 격자 한 변 절반부터 시작하고, 그 사이는 격자 가장자리 높이의 둔덕")] public float FarRingInner = 165f;
		[Tooltip("먼 산 고리 바깥 반지름 (m)")] public float FarRingOuter = 300f;
		[Tooltip("산 기슭과 고리 바깥 끝 높이 (m). 둔덕보다 낮으면 둔덕이 보임")] public float FarRingBase = 10f;
		[Tooltip("격자와 겹치는 고리 부분이 격자 아래로 숨는 깊이 (m)")] public float FarRingTuck = 0.25f;
		[Tooltip("봉우리 평균 높이 (m)")] public float FarRingPeak = 70f;
		[Range(0f, 0.8f), Tooltip("봉우리 높이 변화 비율")] public float FarRingVariation = 0.4f;
		[Range(0.05f, 0.95f), Tooltip("고리 폭 안에서 능선 자리 (0 안쪽, 1 바깥)")] public float FarRingCrest = 0.3f;
		[Tooltip("봉우리 잔 굴곡 파장 (m)")] public float FarRingDetailWavelength = 45f;
		[Range(0f, 1.5f), Tooltip("잔 굴곡이 봉우리 높이를 바꾸는 비율")] public float FarRingDetailAmount = 0.8f;
		[Tooltip("메사 단 간격 (m). 0 이면 둥근 산")] public float FarRingTerrace;
		[Range(0f, 0.9f), Tooltip("메사 단 평평한 비율")] public float FarRingTerraceSharpness = 0.7f;
		[Tooltip("고리 동심원 수")] public int FarRingRings = 40;
		[Tooltip("고리 각도 칸 수")] public int FarRingSegments = 220;

		public int Seed;
	}
}
