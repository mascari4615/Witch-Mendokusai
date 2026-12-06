using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 소품 메시 꼴. RorPropMeshes 가 꼴마다 노이즈로 일그러뜨린 메시를 지음
	public enum RorPropShape
	{
		Boulder = 0,
		Pillar = 1,
		WallChunk = 2,
		Spire = 3,
		Arch = 4,
		FloatingRock = 5,
		Ring = 6,
		DeadTree = 7,
		Tree = 8,
		Cairn = 9,
		Cactus = 10,
		Jar = 11,
		Ribcage = 12,
		GrassTuft = 13,
		Bush = 14,
		Fence = 15,
		FlowerPatch = 16,
		Banner = 17,
		BrokenBridge = 18,
		RootClump = 19,
		DryBush = 20,
		Outcrop = 21,
	}

	// 소품 재질 칸. 스테이지마다 색만 다른 재질 하나씩
	public enum RorPropTint
	{
		Stone = 0,
		Accent = 1,
		Wood = 2,
		Plant = 3,
		Dry = 4,
		Bloom = 5,
	}

	// 랜드마크가 땅에 붙는 방식. 가장자리 꼴은 지역 -x 끝이 땅, +x 끝이 허공
	public enum RorPropAnchor
	{
		Ground = 0,
		Overhang = 1,
		Hang = 2,
	}

	// 무리 소품을 흩뿌리는 꼴
	public enum RorClusterPattern
	{
		Clump = 0,
		Circle = 1,
		Line = 2,
	}

	// 키 큰 실루엣 하나. 자리와 크기를 설계도가 정하고, 막히면 둘레를 찾음
	[Serializable]
	public sealed class RorLandmark
	{
		public string Name = "landmark";
		public RorPropShape Shape = RorPropShape.Pillar;
		public RorPropTint Tint = RorPropTint.Stone;
		[Tooltip("두 번째 부분 (수관) 재질")] public RorPropTint SecondTint = RorPropTint.Plant;
		public Vector2 Position;
		[Tooltip("폭, 땅 위 높이, 깊이 (m)")] public Vector3 Size = new(4f, 12f, 4f);
		[Tooltip("세로축 회전 (도)")] public float Yaw;
		[Tooltip("기울기 (도)")] public float Tilt;
		[Tooltip("0 보다 크면 땅에서 띄운 밑 높이 (m). 충돌 없음. 뜬 섬 스테이지 전용")] public float Lift;
		[Tooltip("가장자리 꼴은 섬 끝을 찾아 허공 쪽으로 돌림")] public RorPropAnchor Anchor = RorPropAnchor.Ground;
		[Range(0f, 1f), Tooltip("무너진 정도")] public float Damage;
		[Tooltip("자리가 막히면 둘레를 찾는 반지름 (m)")] public float SearchRadius = 8f;
		public int Seed;
	}

	// 한 단 위의 엄폐물 무리. 단 높이 둘레의 평평한 곳에만 섬
	[Serializable]
	public sealed class RorCoverGroup
	{
		public string Name = "cover";
		public RorPropShape Shape = RorPropShape.Boulder;
		public RorPropTint Tint = RorPropTint.Stone;
		[Tooltip("단 번호 (Tiers 순서)")] public int Tier;
		public Vector2 Center;
		public float Radius = 12f;
		public int Count = 4;
		[Tooltip("땅 위로 보이는 높이 범위 (m)")] public Vector2 HeightRange = new(1.6f, 2.8f);
		[Tooltip("폭 범위 (m)")] public Vector2 WidthRange = new(1.8f, 3.2f);
	}

	// 놀이 구역 전체에 흩는 충돌 없는 장식
	[Serializable]
	public sealed class RorDecorScatter
	{
		public string Name = "decor";
		public RorPropShape Shape = RorPropShape.GrassTuft;
		public RorPropTint Tint = RorPropTint.Plant;
		public int Count = 60;
		public Vector2 HeightRange = new(0.3f, 0.6f);
		public Vector2 WidthRange = new(0.5f, 0.9f);
		[Tooltip("허용 기울기 (높이 / 거리)")] public float MaxSlope = 0.5f;
		[Tooltip("0 보다 크면 이 수만큼 무리 가운데를 골라 둘레에만 흩음")] public int ClumpCount;
		[Tooltip("무리 반지름 (m)")] public float ClumpRadius = 6f;
		[Range(0f, 1f), Tooltip("지면 법선에 맞추는 비율")] public float AlignToGround;
	}

	// 고유 소품 무리. 정한 자리 둘레 덩이, 고리, 길이나 경사로 옆 줄로 섬
	[Serializable]
	public sealed class RorPropCluster
	{
		public string Name = "cluster";
		public RorPropShape Shape = RorPropShape.Bush;
		public RorPropTint Tint = RorPropTint.Plant;
		[Tooltip("두 번째 부분 재질")] public RorPropTint SecondTint = RorPropTint.Plant;
		public RorClusterPattern Pattern = RorClusterPattern.Clump;
		[Tooltip("덩이와 고리는 가운데들, 줄은 꺾은선")] public Vector2[] Points = Array.Empty<Vector2>();
		[Tooltip("0 이상이면 Points 대신 이 경사로 길을 따라 줄을 세움")] public int RampIndex = -1;
		[Tooltip("덩이 반지름, 고리 반지름 (m)")] public float Radius = 4f;
		[Tooltip("덩이와 고리는 가운데마다 수, 줄은 전체 상한")] public int Count = 5;
		[Tooltip("줄 간격 (m)")] public float Spacing = 4f;
		[Tooltip("줄이 길에서 떨어지는 거리. 경사로는 경사로 폭 바깥으로 더함 (m)")] public float SideOffset = 1.5f;
		[Tooltip("줄을 길 양쪽에 세움")] public bool BothSides;
		[Tooltip("줄과 고리에서 꼴의 x 축을 길 방향에 맞춤")] public bool FaceAlong;
		[Tooltip("땅 위로 보이는 높이 범위 (m)")] public Vector2 HeightRange = new(1f, 1.6f);
		[Tooltip("폭 범위 (m)")] public Vector2 WidthRange = new(1f, 1.6f);
		[Tooltip("깊이 / 폭")] public float DepthRatio = 1f;
		[Tooltip("허용 기울기 (높이 / 거리)")] public float MaxSlope = 0.45f;
		[Tooltip("발밑 높이 차 허용 (m)")] public float MaxRelief = 1.2f;
		[Range(0f, 1f), Tooltip("지면 법선에 맞추는 비율")] public float AlignToGround;
		[Tooltip("다른 소품과 최소 틈 (m)")] public float Gap = 0.3f;
		public bool Collide = true;
	}

	[Serializable]
	public sealed class RorPropRecipe
	{
		[Tooltip("배치 난수 씨앗. 같은 씨앗은 같은 배치")] public int Seed = 1;
		[Tooltip("진입 자리 둘레 비우는 반지름 (m)")] public float EntryClearRadius = 12f;
		[Tooltip("생성 자리 둘레 비우는 반지름 (m)")] public float SpawnClearRadius = 4f;
		[Tooltip("상호작용 물체 자리 둘레 비우는 반지름 (m)")] public float InteractableClearRadius = 3.5f;
		[Tooltip("엄폐물 허용 기울기 (높이 / 거리)")] public float CoverMaxSlope = 0.3f;
		[Tooltip("소품 발판 바깥 고리 점검 반지름 배율")] public float ReliefOuterRadius = 1.15f;
		[Tooltip("엄폐물 발밑 높이 차 허용 (m)")] public float CoverMaxRelief = 0.8f;
		[Tooltip("엄폐물 자리 땅이 단 높이에서 벗어나도 되는 폭 (m)")] public float TierTolerance = 2.5f;
		[Tooltip("소품 사이 최소 틈 (m)")] public float Gap = 1.2f;
		[Tooltip("공유 메시 꼴마다 변형 수")] public int Variants = 3;
		[Tooltip("스테이지당 소품 수 상한")] public int MaxObjects = 300;
		[Tooltip("랜드마크 밑을 가장 낮은 발밑보다 묻는 깊이 (m)")] public float LandmarkSink = 0.6f;
		[Tooltip("엄폐물 밑을 묻는 깊이 (m)")] public float CoverSink = 0.25f;
		[Tooltip("장식 높이 대비 묻는 비율")] public float DecorSinkRatio = 0.15f;
		[Tooltip("장식과 무리 소품을 발자국 최저점보다 묻는 최소 깊이 (m)")] public float DecorMinSink = 0.18f;
		[Tooltip("랜드마크 발밑 높이 차 허용. 넘으면 둘레의 더 평평한 자리를 고름 (m)")] public float LandmarkMaxRelief = 2f;
		[Tooltip("나무 수관 밑 땅이 줄기 밑보다 낮아도 되는 깊이 (m)")] public float CanopyMaxDrop = 3f;
		[Tooltip("뿌리 덩이 꼭대기가 섬 끝 위 돌출 높이 (m)")] public float HangLip = 0.3f;
		public Color StoneColor = new(0.85f, 0.82f, 0.75f);
		public Color AccentColor = new(0.89f, 0.34f, 0.25f);
		public Color WoodColor = new(0.48f, 0.35f, 0.28f);
		public Color PlantColor = new(0.55f, 0.75f, 0.35f);
		public Color DryColor = new(0.82f, 0.76f, 0.38f);
		public Color BloomColor = new(0.97f, 0.96f, 0.90f);
		public RorLandmark[] Landmarks = Array.Empty<RorLandmark>();
		public RorCoverGroup[] Cover = Array.Empty<RorCoverGroup>();
		public RorPropCluster[] Clusters = Array.Empty<RorPropCluster>();
		public RorDecorScatter[] Decor = Array.Empty<RorDecorScatter>();

		public Color TintColor(RorPropTint tint) => tint switch
		{
			RorPropTint.Stone => StoneColor,
			RorPropTint.Accent => AccentColor,
			RorPropTint.Wood => WoodColor,
			RorPropTint.Plant => PlantColor,
			RorPropTint.Dry => DryColor,
			RorPropTint.Bloom => BloomColor,
			_ => throw new ArgumentOutOfRangeException(nameof(tint), tint, null),
		};
	}
}
