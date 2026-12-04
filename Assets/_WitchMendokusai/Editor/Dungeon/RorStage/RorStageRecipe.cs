using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 지형 굽기 도구가 읽는 순수 자료, 게임에는 안 들어감
	// 지역 좌표 원점은 플레이어 진입 자리, 첫 단 윗면 높이 0

	// 하늘에 뜬 땅 한 덩이의 윤곽. 윗면은 단 (RorTier) 이 정하고 밑면은 키 모양으로 매달림
	[Serializable]
	public sealed class RorLandmass
	{
		public string Name = "landmass";
		public Vector2 Center;
		public Vector2 Radii = new(30f, 30f);
		[Range(0f, 0.6f), Tooltip("윤곽이 일그러지는 정도. 0 이면 타원")] public float OutlineWarp = 0.2f;
		[Tooltip("가운데 밑 깊이 (m)")] public float Keel = 30f;
		[Tooltip("가장자리 수직 절벽 높이 (m)")] public float Lip = 3.4f;
		[Tooltip("윗면 굴곡 진폭 (m)")] public float Undulation = 1.0f;
		[Tooltip("밑면 지층 계단 경계가 흔들리는 잡음 배율")] public float TerraceNoiseScale = 0.045f;
		public int Seed;
	}

	// 같은 덩이 안의 한 단. 가장 가까운 단의 높이로 서고, 단 사이는 절벽
	[Serializable]
	public sealed class RorTier
	{
		public string Name = "tier";
		public Vector2 Center;
		[Tooltip("클수록 이 단의 면적이 넓어짐 (m)")] public float Bias;
		public float Height;
	}

	// 단 사이를 오르는 돌 경사. Path 는 xz 꺾은선, 처음과 끝은 각 단 안쪽
	[Serializable]
	public sealed class RorRamp
	{
		public string Name = "ramp";
		public Vector2[] Path = Array.Empty<Vector2>();
		public float Width = 8f;
	}

	[Serializable]
	public sealed class RorStageRecipe
	{
		public int StageId;
		public int DungeonId;
		public string FolderName = string.Empty;
		public string StageName = string.Empty;
		public string DisplayName = string.Empty;
		public string DungeonName = string.Empty;
		public string DungeonDescription = string.Empty;
		public RorLandmass Main = new();
		public RorTier[] Tiers = Array.Empty<RorTier>();
		public RorRamp[] Ramps = Array.Empty<RorRamp>();
		[Tooltip("단 사이 절벽이 서는 폭의 절반 (m). 작을수록 가파름")] public float StepSoftness = 1.8f;
		[Tooltip("단 경계가 일그러지는 정도")] public float TierWarp = 0.28f;
		[Tooltip("진입 둘레 윗면 굴곡이 서서히 켜지는 반지름 (m)")] public float EntryFlatRadius = 12f;
		[Tooltip("상호작용 물체 자리 찾기에서 한 고리의 각도 칸 수")] public int InteractableSnapAngles = 16;
		[Tooltip("상호작용 물체 발판 둘레 점검 각도 칸 수")] public int InteractableFootprintAngles = 8;
		public RorLandmass[] Satellites = Array.Empty<RorLandmass>();
		public float[] SatelliteHeights = Array.Empty<float>();
		[Tooltip("원형 격자 고리 수")] public int Rings = 150;
		[Tooltip("원형 격자 각도 칸 수")] public int Segments = 360;
		[Tooltip("제어 질감 한 변 (px)")] public int ControlSize = 512;
		public Vector2[] SpawnPoints = Array.Empty<Vector2>();
		public Color WallLight = new(0.78f, 0.55f, 0.38f);
		public Color WallDark = new(0.34f, 0.22f, 0.20f);
		public Color GrassLight = new(0.62f, 0.66f, 0.30f);
		public Color GrassDark = new(0.26f, 0.38f, 0.16f);
		[Tooltip("벽 무늬, 풀 얼룩, 바위 층 기울기, 그늘색. 굽기 RorTextures, RorControlMap")] public RorSurfaceRecipe Surface = new();
		[Tooltip("Floating 은 위 덩이 수치, 나머지는 Ground 수치로 굽기")] public RorStageKind Kind = RorStageKind.Floating;
		public RorGround Ground = new();
		public RorAtmosphereRecipe Atmosphere = new();
		[Tooltip("랜드마크, 단마다 엄폐물, 장식. 굽기 RorProps")] public RorPropRecipe Props = new();
		[Tooltip("바닥 피복 풀 덤불과 꽃 군집. 굽기 RorGrass")] public RorGrassRecipe Grass = new();
		[Tooltip("원경 능선 띠와 먼 대형 구조물. 굽기 RorBackdrop")] public RorBackdropRecipe Backdrop = new();
		[Tooltip("텔레포터 1개와 상자, 성소 자리. 굽기 RorInteractables")] public RorInteractableRecipe[] Interactables = Array.Empty<RorInteractableRecipe>();
	}
}
