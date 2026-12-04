using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 바닥 격자 스테이지 설계도 (들판 언덕, 사막 협곡) 와 굽기 메뉴. 지도 정본 memo/wm/design/ror2-stages-20261204
	public static class RorStageRecipesGrid
	{
		public static RorStageRecipe Meadow() => new()
		{
			Kind = RorStageKind.Plain,
			StageId = 1100,
			DungeonId = 9020,
			FolderName = "1100_Meadow",
			StageName = "Meadow",
			DisplayName = "들판 언덕 (시험)",
			DungeonName = "들판 언덕 (시험)",
			DungeonDescription = "시내가 흐르는 풀 언덕과 선돌 고원을 달리며 생존하세요.",
			StepSoftness = 4.5f,
			TierWarp = 0.18f,
			ControlSize = 1024,
			// 채도 낮춘 풀과 그늘 풀 얼룩, 이끼 낀 회갈색 이판암. 둘레 산은 가장 가파른 곳만 바위라 풀 산으로 읽힘
			WallLight = new Color(0.74f, 0.72f, 0.62f),
			WallDark = new Color(0.48f, 0.46f, 0.38f),
			GrassLight = new Color(0.56f, 0.68f, 0.37f),
			GrassDark = new Color(0.33f, 0.47f, 0.25f),
			Surface = new RorSurfaceRecipe
			{
				WallStyle = RorWallStyle.Shale,
				WallAccent = new Color(0.42f, 0.53f, 0.29f),
				WallTile = 7f,
				WallSteep = new Vector2(0.72f, 0.48f),
				WallNoise = 0.18f,
				GrassShade = new Color(0.36f, 0.48f, 0.28f),
				GrassPatch = 0.65f,
				RockSlope = new Vector2(0.9f, 1.8f),
				RockSlopeStep = 2.5f,
				ShadeTint = new Color(1.45f, 1.45f, 1.40f),
			},
			Tiers = new[]
			{
				new RorTier { Name = "Stream meadow", Center = new Vector2(0f, 0f), Bias = 22f, Height = 0f },
				new RorTier { Name = "Standing stone plateau", Center = new Vector2(14f, 46f), Bias = 13f, Height = 6f },
				new RorTier { Name = "West downs", Center = new Vector2(-44f, 38f), Bias = 10f, Height = 6f },
				new RorTier { Name = "North ridge", Center = new Vector2(16f, 82f), Bias = 12f, Height = 13f },
			},
			Ramps = new[]
			{
				new RorRamp { Name = "Meadow to plateau", Width = 10f, Path = new[] { new Vector2(10f, 12f), new Vector2(26f, 24f), new Vector2(20f, 42f) } },
				new RorRamp { Name = "Stream to west downs", Width = 10f, Path = new[] { new Vector2(-14f, 9f), new Vector2(-30f, 20f), new Vector2(-42f, 32f) } },
				new RorRamp { Name = "Plateau to ridge", Width = 9f, Path = new[] { new Vector2(16f, 54f), new Vector2(-2f, 62f), new Vector2(-6f, 74f), new Vector2(10f, 80f) } },
				new RorRamp { Name = "West downs to ridge", Width = 9f, Path = new[] { new Vector2(-46f, 44f), new Vector2(-40f, 62f), new Vector2(-24f, 76f), new Vector2(0f, 84f) } },
			},
			SpawnPoints = new[]
			{
				new Vector2(-20f, -10f), new Vector2(22f, -12f), new Vector2(-36f, 4f), new Vector2(36f, 8f),
				new Vector2(14f, 46f), new Vector2(28f, 40f), new Vector2(-44f, 38f), new Vector2(-52f, 28f),
				new Vector2(16f, 82f), new Vector2(24f, 82f), new Vector2(4f, 88f), new Vector2(28f, 76f),
			},
			// 시내 바닥 5, 고원과 서쪽 둔덕 5, 북쪽 능선 2와 텔레포터. 능선은 생성 자리와 경사로 끝이 많아 좁음
			Interactables = new[]
			{
				new RorInteractableRecipe { Name = "Ridge teleporter", Kind = RorInteractableKind.Teleporter, Position = new Vector2(34f, 82f) },
				new RorInteractableRecipe { Name = "Entry scanner", Kind = RorInteractableKind.Scanner, Position = new Vector2(12f, -10f) },
				new RorInteractableRecipe { Name = "East stream bend chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(50f, 4f) },
				new RorInteractableRecipe { Name = "West stream boulder chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(-26f, -2f) },
				new RorInteractableRecipe { Name = "Plateau ramp foot luck", Kind = RorInteractableKind.LuckShrine, Position = new Vector2(24f, 2f) },
				new RorInteractableRecipe { Name = "Meadow fork spring", Kind = RorInteractableKind.HealSpring, Position = new Vector2(-6f, 20f) },
				new RorInteractableRecipe { Name = "Stone ring large chest", Kind = RorInteractableKind.LargeChest, Position = new Vector2(36f, 52f) },
				new RorInteractableRecipe { Name = "Plateau west blood shrine", Kind = RorInteractableKind.BloodShrine, Position = new Vector2(2f, 46f) },
				new RorInteractableRecipe { Name = "West downs challenge", Kind = RorInteractableKind.Challenge, Position = new Vector2(-34f, 46f) },
				new RorInteractableRecipe { Name = "Milestone chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(40f, 36f) },
				new RorInteractableRecipe { Name = "West downs dead end chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(-30f, 56f) },
				new RorInteractableRecipe { Name = "Ridge south hold zone", Kind = RorInteractableKind.HoldZone, Position = new Vector2(14f, 70f) },
				new RorInteractableRecipe { Name = "Ridge large chest", Kind = RorInteractableKind.LargeChest, Position = new Vector2(-4f, 90f) },
			},
			Ground = new RorGround
			{
				Center = new Vector2(8f, 38f),
				PlayRadii = new Vector2(72f, 62f),
				RimWidth = 28f,
				RimHeight = 24f,
				RimNoise = 3f,
				RimRock = 0.3f,
				RollAmplitude = 1.2f,
				StrataStrength = 0.3f,
				StrataSpacing = 1.5f,
				Seed = 7,
				Channels = new[]
				{
					new RorChannel
					{
						Name = "Stream",
						FloorHalfWidth = 8f,
						WallWidth = 10f,
						Path = new[] { new Vector2(-90f, -4f), new Vector2(-48f, 6f), new Vector2(-16f, -3f), new Vector2(14f, 3f), new Vector2(46f, -7f), new Vector2(100f, 2f) },
					},
				},
				FarRingPeak = 70f,
			},
			// 맑은 오후 따뜻한 빛. 해 고도 48도. 팔레트 정본 설계 문서 스테이지 2
			Atmosphere = new RorAtmosphereRecipe
			{
				ZenithColor = new Color32(0x4E, 0x9B, 0xE8, 0xFF),
				HorizonColor = new Color32(0xCF, 0xE8, 0xF5, 0xFF),
				SunDiscColor = new Color32(0xFF, 0xF6, 0xE0, 0xFF),
				SunRadius = 1.5f,
				SunEdge = 0.4f,
				SunHaloColor = new Color32(0xFF, 0xF6, 0xE0, 0xFF),
				SunHaloExponent = 24f,
				SunHaloStrength = 0.35f,
				HorizonExponent = 2.5f,
				CloudColor = Color.white,
				CloudCoverage = 0.5f,
				CloudHeight = 0.05f,
				CloudScale = 4f,
				CloudSpeed = 0.03f,
				SunPitch = 48f,
				SunYaw = 150f,
				SunColor = new Color32(0xFF, 0xF1, 0xCF, 0xFF),
				SunIntensity = 1.5f,
				SunShadowStrength = 0.5f,
				AmbientSky = new Color32(0x9C, 0xC8, 0xF2, 0xFF),
				AmbientEquator = new Color32(0xE8, 0xEE, 0xDC, 0xFF),
				AmbientGround = new Color32(0x8A, 0xA6, 0x6A, 0xFF),
				FogColor = new Color32(0xD9, 0xEC, 0xF2, 0xFF),
				FogStart = 160f,
				FogEnd = 420f,
				Particles = new[]
				{
					new RorParticleLayer
					{
						Name = "Pollen",
						Color = new Color32(0xFF, 0xE7, 0xA8, 0xE6),
						ColorAlternate = new Color32(0xFF, 0xFF, 0xFF, 0xB3),
						Size = new Vector2(0.05f, 0.1f),
						Lifetime = new Vector2(6f, 10f),
						MaxParticles = 500,
						HeightBand = new Vector2(0.3f, 6f),
						FollowSize = 50f,
						Velocity = new Vector3(0.8f, 0.1f, 0.3f),
						Wander = 0.4f,
					},
					new RorParticleLayer
					{
						Name = "Fireflies",
						Color = new Color32(0xFF, 0xF0, 0xA0, 0xFF),
						ColorAlternate = new Color32(0xE8, 0xFF, 0x9A, 0xFF),
						Size = new Vector2(0.1f, 0.18f),
						Lifetime = new Vector2(5f, 9f),
						MaxParticles = 120,
						HeightBand = new Vector2(0.3f, 2.5f),
						FollowSize = 45f,
						Velocity = new Vector3(0f, 0.1f, 0f),
						Wander = 0.7f,
						Additive = true,
						Flicker = true,
					},
				},
			},
			// 고원 선돌 고리와 안쪽 낮은 돌 고리, 서쪽 둔덕 큰 돌 아치, 외딴 큰 나무 셋, 돌탑 둘
			// 고유 소품: 경사로 옆 울타리 줄, 여러 덩이 덤불 무리, 노랑과 흰 꽃 무리. 뜬 소품은 없음 (뜬 섬 스테이지 전용)
			Props = new RorPropRecipe
			{
				Seed = 1100,
				StoneColor = new Color(0.85f, 0.82f, 0.75f),
				AccentColor = new Color(0.98f, 0.83f, 0.28f),
				WoodColor = new Color(0.45f, 0.33f, 0.22f),
				PlantColor = new Color(0.42f, 0.70f, 0.32f),
				DryColor = new Color(0.82f, 0.76f, 0.38f),
				Landmarks = new[]
				{
					new RorLandmark { Name = "Standing stone west", Shape = RorPropShape.Pillar, Position = new Vector2(-2f, 50f), Size = new Vector3(4f, 13f, 3f), Tilt = 3f, Yaw = 10f, SearchRadius = 6f, Seed = 1 },
					new RorLandmark { Name = "Standing stone southwest", Shape = RorPropShape.Pillar, Position = new Vector2(-1f, 40f), Size = new Vector3(4.5f, 16f, 3.2f), Yaw = 70f, SearchRadius = 6f, Seed = 2 },
					new RorLandmark { Name = "Standing stone south", Shape = RorPropShape.Pillar, Position = new Vector2(6f, 33f), Size = new Vector3(3.6f, 12f, 3f), Tilt = 6f, Yaw = 130f, SearchRadius = 6f, Seed = 3 },
					new RorLandmark { Name = "Standing stone east", Shape = RorPropShape.Pillar, Position = new Vector2(27f, 48f), Size = new Vector3(4.2f, 15f, 3.2f), Yaw = 200f, SearchRadius = 6f, Seed = 4 },
					new RorLandmark { Name = "Standing stone north", Shape = RorPropShape.Pillar, Position = new Vector2(24f, 58f), Size = new Vector3(5f, 18f, 3.6f), Tilt = 2f, Yaw = 250f, SearchRadius = 6f, Seed = 5 },
					new RorLandmark { Name = "Downs stone arch", Shape = RorPropShape.Arch, Position = new Vector2(-56f, 52f), Size = new Vector3(26f, 18f, 3.4f), Yaw = -90f, SearchRadius = 6f, Seed = 6 },
					new RorLandmark { Name = "Lone big tree", Shape = RorPropShape.Tree, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Plant, Position = new Vector2(6f, -22f), Size = new Vector3(16f, 18f, 16f), SearchRadius = 12f, Seed = 7 },
					new RorLandmark { Name = "Lone tree east", Shape = RorPropShape.Tree, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Plant, Position = new Vector2(62f, 52f), Size = new Vector3(12f, 14f, 12f), SearchRadius = 10f, Seed = 10 },
					new RorLandmark { Name = "Lone tree west", Shape = RorPropShape.Tree, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Plant, Position = new Vector2(-56f, 30f), Size = new Vector3(13f, 15f, 13f), SearchRadius = 12f, Seed = 11 },
					new RorLandmark { Name = "Plateau cairn", Shape = RorPropShape.Cairn, Position = new Vector2(40f, 30f), Size = new Vector3(3.5f, 7f, 3.5f), Seed = 8 },
					new RorLandmark { Name = "Downs cairn", Shape = RorPropShape.Cairn, Position = new Vector2(-60f, 24f), Size = new Vector3(3f, 6f, 3f), Seed = 9 },
				},
				Cover = new[]
				{
					new RorCoverGroup { Name = "Stream west rocks", Tier = 0, Center = new Vector2(-30f, -14f), Radius = 12f, Count = 4 },
					new RorCoverGroup { Name = "Stream east stones", Shape = RorPropShape.Pillar, Tier = 0, Center = new Vector2(34f, -14f), Radius = 12f, Count = 3, WidthRange = new Vector2(1.2f, 1.8f) },
					new RorCoverGroup { Name = "Stream south rocks", Tier = 0, Center = new Vector2(-6f, -20f), Radius = 8f, Count = 3 },
					new RorCoverGroup { Name = "Plateau rocks", Tier = 1, Center = new Vector2(14f, 48f), Radius = 12f, Count = 4 },
					new RorCoverGroup { Name = "Plateau east stones", Shape = RorPropShape.Pillar, Tier = 1, Center = new Vector2(40f, 48f), Radius = 10f, Count = 3, WidthRange = new Vector2(1.2f, 1.8f) },
					new RorCoverGroup { Name = "Downs rocks", Tier = 2, Center = new Vector2(-46f, 46f), Radius = 12f, Count = 4 },
					new RorCoverGroup { Name = "Ridge walls", Shape = RorPropShape.WallChunk, Tier = 3, Center = new Vector2(14f, 88f), Radius = 12f, Count = 3, WidthRange = new Vector2(2.6f, 4f) },
					new RorCoverGroup { Name = "Ridge rocks", Tier = 3, Center = new Vector2(30f, 90f), Radius = 8f, Count = 3 },
				},
				Clusters = new[]
				{
					new RorPropCluster { Name = "Inner stone circle", Shape = RorPropShape.Pillar, Tint = RorPropTint.Stone, Pattern = RorClusterPattern.Circle, Points = new[] { new Vector2(12f, 46f) }, Radius = 8f, Count = 9, FaceAlong = true, HeightRange = new Vector2(0.9f, 1.4f), WidthRange = new Vector2(0.8f, 1.1f), DepthRatio = 0.7f, MaxRelief = 0.8f },
					new RorPropCluster { Name = "Plateau ramp fence", Shape = RorPropShape.Fence, Tint = RorPropTint.Wood, Pattern = RorClusterPattern.Line, RampIndex = 0, Spacing = 3.2f, SideOffset = 1.2f, FaceAlong = true, Count = 12, HeightRange = new Vector2(1.1f, 1.3f), WidthRange = new Vector2(3f, 3f), DepthRatio = 0.1f, MaxSlope = 0.5f },
					new RorPropCluster { Name = "Downs ramp fence", Shape = RorPropShape.Fence, Tint = RorPropTint.Wood, Pattern = RorClusterPattern.Line, RampIndex = 1, Spacing = 3.2f, SideOffset = 1.2f, FaceAlong = true, Count = 10, HeightRange = new Vector2(1.1f, 1.3f), WidthRange = new Vector2(3f, 3f), DepthRatio = 0.1f, MaxSlope = 0.5f },
					new RorPropCluster { Name = "Bush clumps", Shape = RorPropShape.Bush, Tint = RorPropTint.Plant, Points = new[] { new Vector2(55f, 40f), new Vector2(48f, 58f), new Vector2(-24f, -18f), new Vector2(-40f, 50f) }, Radius = 4f, Count = 3, HeightRange = new Vector2(2f, 3f), WidthRange = new Vector2(3f, 4.5f), DepthRatio = 0.9f, MaxRelief = 1.5f, AlignToGround = 0.3f },
					new RorPropCluster { Name = "Yellow flowers", Shape = RorPropShape.FlowerPatch, Tint = RorPropTint.Plant, SecondTint = RorPropTint.Accent, Points = new[] { new Vector2(-10f, -16f), new Vector2(30f, -18f), new Vector2(40f, 62f), new Vector2(-50f, 44f) }, Radius = 4f, Count = 6, HeightRange = new Vector2(0.4f, 0.6f), WidthRange = new Vector2(1f, 1.6f), Collide = false, MaxSlope = 0.5f, AlignToGround = 0.5f, Gap = 0.1f },
					new RorPropCluster { Name = "White flowers", Shape = RorPropShape.FlowerPatch, Tint = RorPropTint.Plant, SecondTint = RorPropTint.Bloom, Points = new[] { new Vector2(-34f, -20f), new Vector2(18f, -18f), new Vector2(56f, 28f), new Vector2(-14f, 62f) }, Radius = 4f, Count = 6, HeightRange = new Vector2(0.4f, 0.6f), WidthRange = new Vector2(1f, 1.6f), Collide = false, MaxSlope = 0.5f, AlignToGround = 0.5f, Gap = 0.1f },
				},
				Decor = new[]
				{
					new RorDecorScatter { Name = "Grass", Count = 80, HeightRange = new Vector2(0.3f, 0.55f), ClumpCount = 12, ClumpRadius = 8f },
					new RorDecorScatter { Name = "Dry grass", Tint = RorPropTint.Dry, Count = 30, HeightRange = new Vector2(0.3f, 0.5f), ClumpCount = 6, ClumpRadius = 6f },
					new RorDecorScatter { Name = "Pebbles", Shape = RorPropShape.Boulder, Tint = RorPropTint.Stone, Count = 20, HeightRange = new Vector2(0.25f, 0.45f), WidthRange = new Vector2(0.7f, 1.2f), MaxSlope = 0.6f, ClumpCount = 6, ClumpRadius = 5f, AlignToGround = 0.7f },
				},
			},
		};

		public static RorStageRecipe Canyon() => new()
		{
			Kind = RorStageKind.Canyon,
			StageId = 1101,
			DungeonId = 9021,
			FolderName = "1101_Canyon",
			StageName = "Canyon",
			DisplayName = "사막 협곡 (시험)",
			DungeonName = "사막 협곡 (시험)",
			DungeonDescription = "굽이치는 사암 협곡과 지층 단구를 오르내리며 생존하세요.",
			StepSoftness = 3f,
			TierWarp = 0.15f,
			ControlSize = 1024,
			// 붉은 사암 수평 지층 띠. 큰 타일과 월드 높이 띠로 반복을 가림, 바위 층 윗면도 같은 사암색
			WallLight = new Color(0.88f, 0.60f, 0.40f),
			WallDark = new Color(0.54f, 0.29f, 0.19f),
			GrassLight = new Color(0.78f, 0.71f, 0.38f),
			GrassDark = new Color(0.55f, 0.47f, 0.25f),
			Surface = new RorSurfaceRecipe
			{
				WallStyle = RorWallStyle.Banded,
				WallAccent = new Color(0.94f, 0.80f, 0.60f),
				WallTile = 15f,
				WallBand = 0.8f,
				GrassShade = new Color(0.58f, 0.47f, 0.28f),
				GrassPatch = 0.3f,
				RockSlopeStep = 2f,
			},
			Tiers = new[]
			{
				new RorTier { Name = "Canyon floor", Center = new Vector2(0f, 0f), Bias = 14f, Height = 0f },
				new RorTier { Name = "East bench", Center = new Vector2(40f, 30f), Bias = 16f, Height = 7f },
				new RorTier { Name = "West bench", Center = new Vector2(-38f, 40f), Bias = 12f, Height = 7f },
				new RorTier { Name = "North mesa top", Center = new Vector2(0f, 84f), Bias = 14f, Height = 15f },
				new RorTier { Name = "East high shelf", Center = new Vector2(58f, 64f), Bias = 6f, Height = 15f },
			},
			Ramps = new[]
			{
				new RorRamp { Name = "Floor to east bench", Width = 9f, Path = new[] { new Vector2(10f, -10f), new Vector2(26f, -4f), new Vector2(38f, 12f) } },
				new RorRamp { Name = "Floor to west bench", Width = 9f, Path = new[] { new Vector2(-8f, 12f), new Vector2(-26f, 20f), new Vector2(-40f, 32f) } },
				new RorRamp { Name = "West bench to mesa", Width = 8f, Path = new[] { new Vector2(-40f, 48f), new Vector2(-34f, 66f), new Vector2(-16f, 78f) } },
				new RorRamp { Name = "East bench to shelf", Width = 8f, Path = new[] { new Vector2(44f, 32f), new Vector2(62f, 40f), new Vector2(66f, 52f), new Vector2(58f, 62f) } },
			},
			SpawnPoints = new[]
			{
				new Vector2(-8f, -6f), new Vector2(12f, 8f), new Vector2(-8f, 26f), new Vector2(6f, 50f),
				new Vector2(40f, 30f), new Vector2(30f, 20f), new Vector2(-38f, 40f), new Vector2(-46f, 34f),
				new Vector2(0f, 84f), new Vector2(-10f, 82f), new Vector2(54f, 62f), new Vector2(8f, 86f),
			},
			// 협곡 바닥 5, 동서 단구 4, 북쪽 메사 위 2와 텔레포터. 동쪽 높은 선반은 둘레 벽에 붙어 비움
			Interactables = new[]
			{
				new RorInteractableRecipe { Name = "Mesa top teleporter", Kind = RorInteractableKind.Teleporter, Position = new Vector2(-8f, 72f) },
				new RorInteractableRecipe { Name = "Entry scanner", Kind = RorInteractableKind.Scanner, Position = new Vector2(-16f, -4f) },
				new RorInteractableRecipe { Name = "East floor shard chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(18f, 6f) },
				new RorInteractableRecipe { Name = "South butte chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(-22f, 4f) },
				new RorInteractableRecipe { Name = "Canyon bend luck", Kind = RorInteractableKind.LuckShrine, Position = new Vector2(-6f, 36f) },
				new RorInteractableRecipe { Name = "Canyon cup spring", Kind = RorInteractableKind.HealSpring, Position = new Vector2(14f, 57f) },
				new RorInteractableRecipe { Name = "East bench large chest", Kind = RorInteractableKind.LargeChest, Position = new Vector2(30f, 34f) },
				new RorInteractableRecipe { Name = "East bench blood shrine", Kind = RorInteractableKind.BloodShrine, Position = new Vector2(40f, 44f) },
				new RorInteractableRecipe { Name = "West bench challenge", Kind = RorInteractableKind.Challenge, Position = new Vector2(-26f, 46f) },
				new RorInteractableRecipe { Name = "West bench edge chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(-50f, 40f) },
				new RorInteractableRecipe { Name = "Mesa east hold zone", Kind = RorInteractableKind.HoldZone, Position = new Vector2(16f, 80f) },
				new RorInteractableRecipe { Name = "Mesa north large chest", Kind = RorInteractableKind.LargeChest, Position = new Vector2(-4f, 90f) },
			},
			Ground = new RorGround
			{
				Center = new Vector2(8f, 40f),
				PlayRadii = new Vector2(68f, 58f),
				RimWidth = 22f,
				RimHeight = 34f,
				RimNoise = 4f,
				RimRock = 0.8f,
				RollAmplitude = 0.7f,
				RollWavelength = 40f,
				DetailAmplitude = 0.25f,
				DetailWavelength = 10f,
				WarpAmplitude = 12f,
				WarpWavelength = 60f,
				StrataStrength = 0.85f,
				StrataSpacing = 1.75f,
				StrataSharpness = 0.55f,
				Seed = 11,
				Channels = new[]
				{
					new RorChannel
					{
						Name = "Canyon",
						FloorHalfWidth = 9f,
						WallWidth = 6f,
						Path = new[] { new Vector2(-6f, -60f), new Vector2(0f, 0f), new Vector2(-10f, 28f), new Vector2(4f, 52f), new Vector2(28f, 64f), new Vector2(44f, 86f), new Vector2(40f, 130f) },
					},
				},
				Mesas = new[]
				{
					new RorMesa { Name = "South butte", Center = new Vector2(-42f, 2f), Radii = new Vector2(11f, 8f), Height = 24f, Seed = 1 },
					new RorMesa { Name = "East butte", Center = new Vector2(62f, 14f), Radii = new Vector2(9f, 7f), Height = 22f, Seed = 2 },
					new RorMesa { Name = "North spire", Center = new Vector2(30f, 96f), Radii = new Vector2(6f, 5f), Height = 26f, Seed = 3 },
				},
				FarRingBase = 14f,
				FarRingPeak = 80f,
				FarRingTerrace = 9f,
				FarRingTerraceSharpness = 0.7f,
			},
			// 먼지 낀 붉은 오후. 해 고도 32도. 설계 문서 스테이지 3 팔레트에서 지평선, 안개, 해를 붉은 쪽으로 한 단계, 천정은 먼지 낀 회청
			Atmosphere = new RorAtmosphereRecipe
			{
				ZenithColor = new Color32(0x94, 0xA8, 0xB6, 0xFF),
				HorizonColor = new Color32(0xFF, 0xD2, 0xA6, 0xFF),
				SunDiscColor = new Color32(0xFF, 0xE8, 0xC8, 0xFF),
				SunRadius = 1.8f,
				SunEdge = 0.6f,
				SunHaloColor = new Color32(0xFF, 0xE2, 0xBC, 0xFF),
				SunHaloExponent = 8f,
				SunHaloStrength = 0.5f,
				HorizonExponent = 2.2f,
				CloudColor = new Color32(0xFF, 0xE6, 0xCC, 0xFF),
				CloudCoverage = 0.25f,
				CloudHeight = 0.08f,
				CloudScale = 5f,
				CloudSpeed = 0.04f,
				SunPitch = 32f,
				SunYaw = 240f,
				SunColor = new Color32(0xFF, 0xD6, 0xA6, 0xFF),
				SunIntensity = 1.45f,
				SunShadowStrength = 0.55f,
				AmbientSky = new Color32(0xA9, 0xD0, 0xE8, 0xFF),
				AmbientEquator = new Color32(0xF2, 0xC9, 0x9A, 0xFF),
				AmbientGround = new Color32(0xB0, 0x7A, 0x55, 0xFF),
				FogColor = new Color32(0xED, 0xBE, 0x94, 0xFF),
				FogStart = 50f,
				FogEnd = 240f,
				Particles = new[]
				{
					new RorParticleLayer
					{
						Name = "Dust",
						Color = new Color32(0xE8, 0xC8, 0x90, 0x73),
						ColorAlternate = new Color32(0xD9, 0xA8, 0x78, 0x4D),
						Size = new Vector2(0.25f, 0.6f),
						Lifetime = new Vector2(5f, 9f),
						MaxParticles = 450,
						HeightBand = new Vector2(0.3f, 8f),
						FollowSize = 55f,
						Velocity = new Vector3(2.2f, 0.05f, 0.6f),
						Wander = 0.6f,
					},
					new RorParticleLayer
					{
						Name = "Embers",
						Color = new Color32(0xFF, 0xB3, 0x47, 0xFF),
						ColorAlternate = new Color32(0xFF, 0x7A, 0x3A, 0xFF),
						Size = new Vector2(0.05f, 0.1f),
						Lifetime = new Vector2(3f, 6f),
						MaxParticles = 90,
						HeightBand = new Vector2(0.3f, 5f),
						FollowSize = 45f,
						Velocity = new Vector3(0.6f, 0.8f, 0.2f),
						Wander = 1f,
						Additive = true,
						Flicker = true,
					},
				},
			},
			// 협곡을 건너는 자연 아치, 바닥에 묻힌 거대 뼈대, 둘레 벽 위 사암 첨탑 다섯, 마른 나무
			// 고유 소품: 붉은 흙빛 항아리 (크기 편차 1.2배 안), 사람 키보다 큰 선인장 무리, 경사로 옆과 아치 발치 마른 덤불
			Props = new RorPropRecipe
			{
				Seed = 1101,
				StoneColor = new Color(0.91f, 0.72f, 0.48f),
				AccentColor = new Color(0.68f, 0.36f, 0.24f),
				WoodColor = new Color(0.96f, 0.91f, 0.85f),
				PlantColor = new Color(0.42f, 0.60f, 0.33f),
				DryColor = new Color(0.78f, 0.71f, 0.38f),
				Landmarks = new[]
				{
					new RorLandmark { Name = "Canyon natural arch", Shape = RorPropShape.Arch, Position = new Vector2(-3f, 40f), Size = new Vector3(38f, 20f, 5f), SearchRadius = 4f, Seed = 1 },
					new RorLandmark { Name = "Giant ribcage", Shape = RorPropShape.Ribcage, Tint = RorPropTint.Wood, Position = new Vector2(36f, 75f), Size = new Vector3(26f, 12f, 14f), Yaw = -54f, SearchRadius = 5f, Seed = 2 },
					new RorLandmark { Name = "Sandstone spire west", Shape = RorPropShape.Spire, Position = new Vector2(-55f, 60f), Size = new Vector3(8f, 30f, 8f), Seed = 3 },
					new RorLandmark { Name = "Sandstone spire east", Shape = RorPropShape.Spire, Position = new Vector2(74f, 30f), Size = new Vector3(7f, 26f, 7f), Tilt = 3f, Seed = 4 },
					new RorLandmark { Name = "Sandstone spire northwest", Shape = RorPropShape.Spire, Position = new Vector2(-30f, 92f), Size = new Vector3(8f, 34f, 8f), Seed = 5 },
					new RorLandmark { Name = "Sandstone spire north", Shape = RorPropShape.Spire, Position = new Vector2(55f, 96f), Size = new Vector3(9f, 36f, 9f), Seed = 6 },
					new RorLandmark { Name = "Sandstone spire south", Shape = RorPropShape.Spire, Position = new Vector2(-52f, -14f), Size = new Vector3(6f, 22f, 6f), Tilt = 4f, Yaw = 90f, Seed = 7 },
					new RorLandmark { Name = "Bench dead tree", Shape = RorPropShape.DeadTree, Tint = RorPropTint.Wood, Position = new Vector2(-52f, 50f), Size = new Vector3(7f, 9f, 7f), Seed = 9 },
				},
				Cover = new[]
				{
					new RorCoverGroup { Name = "Floor south rocks", Tier = 0, Center = new Vector2(2f, -14f), Radius = 5f, Count = 2 },
					new RorCoverGroup { Name = "Floor arch jars", Shape = RorPropShape.Jar, Tint = RorPropTint.Accent, Tier = 0, Center = new Vector2(-2f, 40f), Radius = 8f, Count = 3, HeightRange = new Vector2(2.2f, 2.6f), WidthRange = new Vector2(1.6f, 1.9f) },
					new RorCoverGroup { Name = "Floor bend rocks", Tier = 0, Center = new Vector2(18f, 59f), Radius = 8f, Count = 3 },
					new RorCoverGroup { Name = "East bench rocks", Tier = 1, Center = new Vector2(46f, 22f), Radius = 12f, Count = 4 },
					new RorCoverGroup { Name = "West bench jars", Shape = RorPropShape.Jar, Tint = RorPropTint.Accent, Tier = 2, Center = new Vector2(-44f, 46f), Radius = 10f, Count = 3, HeightRange = new Vector2(2.2f, 2.6f), WidthRange = new Vector2(1.6f, 1.9f) },
					new RorCoverGroup { Name = "West bench rocks", Tier = 2, Center = new Vector2(-50f, 40f), Radius = 8f, Count = 2 },
					new RorCoverGroup { Name = "Mesa walls", Shape = RorPropShape.WallChunk, Tier = 3, Center = new Vector2(-6f, 92f), Radius = 10f, Count = 3, WidthRange = new Vector2(2.6f, 4f) },
					new RorCoverGroup { Name = "Mesa rocks", Tier = 3, Center = new Vector2(10f, 78f), Radius = 8f, Count = 2 },
					new RorCoverGroup { Name = "Shelf rocks", Tier = 4, Center = new Vector2(60f, 68f), Radius = 6f, Count = 2 },
				},
				Clusters = new[]
				{
					new RorPropCluster { Name = "Cactus groves", Shape = RorPropShape.Cactus, Tint = RorPropTint.Plant, Points = new[] { new Vector2(12f, -24f), new Vector2(52f, 40f), new Vector2(-48f, 58f), new Vector2(12f, 92f), new Vector2(24f, 50f) }, Radius = 3.5f, Count = 3, HeightRange = new Vector2(2.8f, 4.2f), WidthRange = new Vector2(1.2f, 1.8f), MaxSlope = 0.35f },
					new RorPropCluster { Name = "East ramp dry bushes", Shape = RorPropShape.DryBush, Tint = RorPropTint.Dry, Pattern = RorClusterPattern.Line, RampIndex = 0, Spacing = 5f, BothSides = true, Count = 10, HeightRange = new Vector2(0.7f, 1.1f), WidthRange = new Vector2(1.2f, 1.8f), Collide = false, MaxSlope = 0.6f, AlignToGround = 0.4f },
					new RorPropCluster { Name = "Mesa ramp dry bushes", Shape = RorPropShape.DryBush, Tint = RorPropTint.Dry, Pattern = RorClusterPattern.Line, RampIndex = 2, Spacing = 5f, BothSides = true, Count = 8, HeightRange = new Vector2(0.7f, 1.1f), WidthRange = new Vector2(1.2f, 1.8f), Collide = false, MaxSlope = 0.6f, AlignToGround = 0.4f },
					new RorPropCluster { Name = "Arch foot dry bushes", Shape = RorPropShape.DryBush, Tint = RorPropTint.Dry, Points = new[] { new Vector2(-22f, 42f), new Vector2(17f, 38f) }, Radius = 3f, Count = 4, HeightRange = new Vector2(0.7f, 1.1f), WidthRange = new Vector2(1.2f, 1.8f), Collide = false, MaxSlope = 0.6f, AlignToGround = 0.4f },
				},
				Decor = new[]
				{
					new RorDecorScatter { Name = "Dry grass", Tint = RorPropTint.Dry, Count = 70, HeightRange = new Vector2(0.3f, 0.6f), ClumpCount = 12, ClumpRadius = 7f },
					new RorDecorScatter { Name = "Pebbles", Shape = RorPropShape.Boulder, Tint = RorPropTint.Stone, Count = 30, HeightRange = new Vector2(0.25f, 0.5f), WidthRange = new Vector2(0.7f, 1.3f), MaxSlope = 0.6f, ClumpCount = 8, ClumpRadius = 5f, AlignToGround = 0.7f },
					new RorDecorScatter { Name = "Small dead trees", Shape = RorPropShape.DeadTree, Tint = RorPropTint.Wood, Count = 8, HeightRange = new Vector2(1.6f, 2.6f), WidthRange = new Vector2(1.2f, 1.8f), MaxSlope = 0.35f, ClumpCount = 4, ClumpRadius = 6f },
				},
			},
		};

		[MenuItem("WM/Dungeon/Bake Meadow Stage")]
		public static void BakeMeadow() => RorStageBaker.Bake(Meadow());

		[MenuItem("WM/Dungeon/Bake Canyon Stage")]
		public static void BakeCanyon() => RorStageBaker.Bake(Canyon());
	}
}
