using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 절벽 벽 질감 무늬. 벽은 육각 회전 없이 옆 투영이라 수평 무늬가 살아남
	public enum RorWallStyle
	{
		Blocks = 0,
		Slab = 1,
		Banded = 2,
		Shale = 3,
	}

	// 지형 재질 수치. 색 넷 (WallLight, WallDark, GrassLight, GrassDark) 은 RorStageRecipe 에 있고 나머지 겉모습은 여기
	// 굽기 RorTextures, RorControlMap, RorStageBaker 가 읽고 셰이더 WM/RorTerrain 에 넘김
	[Serializable]
	public sealed class RorSurfaceRecipe
	{
		[Header("Wall")]
		public RorWallStyle WallStyle = RorWallStyle.Blocks;
		[Tooltip("벽 무늬 강조색. Slab 은 틈, Banded 는 옅은 띠, Shale 은 이끼")] public Color WallAccent = new(0.30f, 0.26f, 0.24f);
		[Tooltip("벽 질감 한 장이 덮는 길이 (m)")] public float WallTile = 6f;
		[Tooltip("벽이 시작되는 법선 y 와 다 덮는 법선 y. 작을수록 더 가파른 면에만 벽")] public Vector2 WallSteep = new(0.82f, 0.62f);
		[Range(0f, 0.4f), Tooltip("벽 경계를 큰 얼룩으로 흔드는 세기. 고른 지층 줄을 깨뜨림")] public float WallNoise;
		[Range(0f, 1f), Tooltip("월드 높이를 따라 벽 밝기가 바뀌는 굵은 띠 세기. 질감 반복을 가림")] public float WallBand;

		[Header("Grass")]
		[Tooltip("흙 섞인 풀 층 (L1) 의 그늘색. 풀 얼룩의 어두운 단계")] public Color GrassShade = new(0.24f, 0.34f, 0.16f);
		[Range(0f, 1f), Tooltip("풀 위 큰 명도 얼룩 두 단계의 세기")] public float GrassPatch = 0.3f;

		[Header("Rock layer")]
		[Tooltip("제어 질감 바위 층이 시작되는 기울기와 다 덮는 기울기")] public Vector2 RockSlope = new(0.38f, 0.85f);
		[Tooltip("기울기를 재는 간격 (m). 지층 턱 간격보다 크면 턱마다 바위 줄이 생기지 않음")] public float RockSlopeStep = 0.9f;

		[Header("Light")]
		[Tooltip("그늘 (하늘빛) 에 곱하는 색. 노을 스테이지의 보랏빛 그늘")] public Color ShadeTint = Color.white;
	}
}
