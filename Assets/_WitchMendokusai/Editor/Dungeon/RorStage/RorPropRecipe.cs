using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 소품 메시 꼴. RorPropMeshes 가 꼴마다 노이즈로 일그러뜨린 메시를 지음
	public enum RorPropShape
	{
		Boulder,
		Pillar,
		WallChunk,
		Spire,
		Arch,
		FloatingRock,
		Ring,
		DeadTree,
		Tree,
		Cairn,
		Cactus,
		Jar,
		Ribcage,
		GrassTuft,
	}

	// 소품 재질 칸. 스테이지마다 색만 다른 재질 하나씩
	public enum RorPropTint
	{
		Stone,
		Accent,
		Wood,
		Plant,
		Dry,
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
		[Tooltip("0 보다 크면 땅에서 띄운 밑 높이 (m). 충돌 없음")] public float Lift;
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
	}

	[Serializable]
	public sealed class RorPropRecipe
	{
		[Tooltip("배치 난수 씨앗. 같은 씨앗은 같은 배치")] public int Seed = 1;
		[Tooltip("진입 자리 둘레 비우는 반지름 (m)")] public float EntryClearRadius = 12f;
		[Tooltip("생성 자리 둘레 비우는 반지름 (m)")] public float SpawnClearRadius = 4f;
		[Tooltip("상호작용 물체 자리 둘레 비우는 반지름 (m)")] public float InteractableClearRadius = 3.5f;
		[Tooltip("엄폐물 허용 기울기 (높이 / 거리)")] public float CoverMaxSlope = 0.3f;
		[Tooltip("엄폐물 발밑 높이 차 허용 (m)")] public float CoverMaxRelief = 0.8f;
		[Tooltip("엄폐물 자리 땅이 단 높이에서 벗어나도 되는 폭 (m)")] public float TierTolerance = 2.5f;
		[Tooltip("소품 사이 최소 틈 (m)")] public float Gap = 1.2f;
		[Tooltip("공유 메시 꼴마다 변형 수")] public int Variants = 3;
		[Tooltip("스테이지당 소품 수 상한")] public int MaxObjects = 300;
		[Tooltip("랜드마크 밑을 가장 낮은 발밑보다 묻는 깊이 (m)")] public float LandmarkSink = 0.6f;
		[Tooltip("엄폐물 밑을 묻는 깊이 (m)")] public float CoverSink = 0.25f;
		[Tooltip("장식 높이 대비 묻는 비율")] public float DecorSinkRatio = 0.15f;
		public Color StoneColor = new(0.85f, 0.82f, 0.75f);
		public Color AccentColor = new(0.89f, 0.34f, 0.25f);
		public Color WoodColor = new(0.48f, 0.35f, 0.28f);
		public Color PlantColor = new(0.55f, 0.75f, 0.35f);
		public Color DryColor = new(0.82f, 0.76f, 0.38f);
		public RorLandmark[] Landmarks = Array.Empty<RorLandmark>();
		public RorCoverGroup[] Cover = Array.Empty<RorCoverGroup>();
		public RorDecorScatter[] Decor = Array.Empty<RorDecorScatter>();

		public Color TintColor(RorPropTint tint) => tint switch
		{
			RorPropTint.Stone => StoneColor,
			RorPropTint.Accent => AccentColor,
			RorPropTint.Wood => WoodColor,
			RorPropTint.Plant => PlantColor,
			RorPropTint.Dry => DryColor,
			_ => throw new ArgumentOutOfRangeException(nameof(tint), tint, null),
		};
	}
}
