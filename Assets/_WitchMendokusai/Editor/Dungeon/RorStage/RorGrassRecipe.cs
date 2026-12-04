using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 바닥 피복 풀 덤불과 꽃 군집, 굽기 RorGrass 가 칸 (chunk) 마다 메시 하나로 합침
	// ClumpsPerSquareMeter 가 0 이면 굽지 않음. 모든 수치는 여기서 정하고 코드에 두지 않음
	[Serializable]
	public sealed class RorGrassRecipe
	{
		public int Seed = 1;
		[Tooltip("1 제곱미터당 덤불 수. 0 이면 풀을 굽지 않음")] public float ClumpsPerSquareMeter;
		[Tooltip("한 덤불의 잎 수")] public Vector2Int BladesPerClump = new(5, 9);
		[Tooltip("덤불 반지름 (m)")] public float ClumpRadius = 0.28f;
		[Tooltip("잎 높이 범위 (m)")] public Vector2 BladeHeight = new(0.35f, 0.8f);
		[Tooltip("잎 아래 폭 (m)")] public float BladeWidth = 0.07f;
		[Tooltip("끝이 휘는 거리 / 높이")] public float BladeBend = 0.35f;
		[Tooltip("잎 중간 높이 (잎 높이 대비). 중간 폭은 아래 폭의 MidWidthRatio")] public float MidHeightRatio = 0.55f;
		public float MidWidthRatio = 0.7f;
		[Tooltip("칸 한 변 (m). 칸마다 메시 하나")] public float ChunkSize = 30f;
		[Tooltip("허용 기울기 (높이 / 거리)")] public float MaxSlope = 0.55f;
		[Tooltip("기울기를 재는 간격 (m)")] public float SlopeStep = 1.5f;
		[Tooltip("바위 비율이 이보다 크면 풀을 안 심음")] public float MaxRock = 0.45f;
		[Tooltip("풀을 땅보다 묻는 깊이 (m)")] public float Sink = 0.05f;
		[Tooltip("경사로 가장자리에서 풀이 비는 폭 (m)")] public float RampClearWidth = 0.5f;
		[Tooltip("진입 둘레에서 풀 밀도가 줄기 시작하는 반지름 (m). 0 이면 줄이지 않음")] public float EntryThinRadius;
		[Tooltip("덤불 밀집 얼룩 잡음 크기 (m). 클수록 얼룩이 큼")] public float PatchScale = 9f;
		[Range(0f, 1f), Tooltip("얼룩 잡음이 이 값보다 낮으면 풀을 비움")] public float PatchThreshold = 0.28f;
		[Range(0f, 1f), Tooltip("빈 곳에도 남는 성긴 풀 비율")] public float SparseShare = 0.12f;
		[Tooltip("잎 방향 퍼짐 (도). 0 이면 곧게 섬")] public float LeanDegrees = 14f;
		public Color RootColor = new(0.26f, 0.38f, 0.16f);
		public Color TipColor = new(0.72f, 0.82f, 0.38f);
		[Range(0f, 1f), Tooltip("덤불마다 색을 흔드는 정도")] public float ColorJitter = 0.18f;
		[Tooltip("꽃 군집 잡음 크기 (m)")] public float FlowerPatchScale = 14f;
		[Range(0f, 1f), Tooltip("꽃 잡음이 이 값보다 높은 곳에만 꽃")] public float FlowerThreshold = 0.62f;
		[Tooltip("꽃 군집에서 풀 덤불 하나당 꽃 수 확률 (1 보다 크면 여러 송이)")] public float FlowersPerClump = 0.6f;
		[Tooltip("꽃대 높이 범위 (m)")] public Vector2 FlowerHeight = new(0.4f, 0.7f);
		[Tooltip("꽃잎 지름 (m)")] public float FlowerDiameter = 0.2f;
		[Tooltip("꽃잎 수")] public int PetalCount = 6;
		public Color[] FlowerColors = Array.Empty<Color>();
		[Tooltip("칸당 꼭짓점 상한. 넘으면 덤불을 멈춤")] public int MaxVerticesPerChunk = 400000;
	}
}
