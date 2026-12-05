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

	// 길 한 가닥의 점. Height 는 그 점 아래 바닥 높이
	[Serializable]
	public sealed class RorRoutePoint
	{
		public Vector2 Position;
		public float Height;

		public RorRoutePoint(Vector2 position, float height)
		{
			Position = position;
			Height = height;
		}
	}

	// 좁은 길 하나. 점 하나면 그 점이 가운데인 둥근 방 (광장, 쉼터). 둘 이상이면 꺾은선 길
	// 길 둘레만 파이고 나머지는 질량 높이로 솟아 절벽이 됨. 점마다 높이가 달라 경사 길도 같은 자료
	[Serializable]
	public sealed class RorRoute
	{
		public string Name = "route";
		public RorRoutePoint[] Points = Array.Empty<RorRoutePoint>();
		[Tooltip("길 폭 (m). 점 하나면 지름")] public float Width = 6f;
		[Tooltip("참이면 RampWeight 에 읽혀 흙길 질감이 입혀지고 소품과 설치물이 비킴")] public bool Ramp;
	}

	// 단 위에 솟거나 꺼지는 타원 지형 특징. 양수 Height 는 언덕이나 바위 능선, 음수는 웅덩이
	// 경사로 길 (RorRamp) 위에서는 약해져 길이 막히지 않음. 런타임 던전 생성기가 같은 자료를 채울 수 있게 순수 수치만 둠
	[Serializable]
	public sealed class RorFeature
	{
		public string Name = "feature";
		public Vector2 Center;
		public Vector2 Radii = new(16f, 12f);
		[Tooltip("긴 축이 +x 에서 +z 쪽으로 돌아간 각 (도)")] public float Angle;
		[Tooltip("가운데 높이 (m). 음수면 꺼짐")] public float Height = 5f;
		[Range(0.1f, 1f), Tooltip("옆면이 서는 폭 비율. 작을수록 가파른 벽, 1 이면 완만한 언덕")] public float Edge = 1f;
		[Tooltip("윗면 거친 진폭 (m)")] public float TopNoise = 0.4f;
		[Range(0f, 0.5f), Tooltip("윤곽 일그러짐")] public float OutlineWarp = 0.2f;
		[Range(0f, 1f), Tooltip("바위 질감을 입히는 세기")] public float Rock;
		public int Seed;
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
		[Tooltip("좁은 길들. 비어 있으면 단과 경사로 방식, 있으면 길만 파고 나머지는 MassHeight 로 솟음")] public RorRoute[] Routes = Array.Empty<RorRoute>();
		[Tooltip("길 밖 질량 높이 (m). 길 바닥과의 차이가 절벽 높이")] public float MassHeight = 14f;
		[Tooltip("단 위 언덕, 바위 능선, 웅덩이. 높이 함수에 더해짐")] public RorFeature[] Features = Array.Empty<RorFeature>();
		[Tooltip("단 사이 절벽이 서는 폭의 절반 (m). 작을수록 가파름")] public float StepSoftness = 1.8f;
		[Tooltip("단 경계가 일그러지는 정도")] public float TierWarp = 0.28f;
		[Tooltip("진입 둘레 윗면 굴곡이 서서히 켜지는 반지름 (m)")] public float EntryFlatRadius = 12f;
		[Tooltip("평평하게 펴는 자리. x, y 가운데와 z 반지름 (m). 안쪽은 기복과 특징이 꺼지고 바깥으로 서서히 켜짐. 텔레포터 같은 설치물 자리")] public Vector3[] FlatPads = Array.Empty<Vector3>();
		[Tooltip("상자, 성소 같은 설치물 둘레를 자동으로 평평하게 펴는 반지름 (m). 0 이면 끔")] public float InteractablePadRadius = 6f;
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
