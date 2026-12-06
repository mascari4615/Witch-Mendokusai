using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 스테이지 설계도 모음과 굽기 메뉴. 설계도 수치가 곧 스테이지의 지도
	public static class RorStageRecipes
	{
		private static readonly Vector2 ROOST_CENTER = new(22f, 40f);
		// 엄폐 바위 무리 자리 계산용: 진입에서 바닥 가운데까지 거리
		private static readonly float RoostRingRadius = ROOST_CENTER.magnitude;

		private static Vector2 RoostPolar(float radius, float degrees)
		{
			float radians = degrees * Mathf.Deg2Rad;
			return ROOST_CENTER + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
		}

		public static RorStageRecipe Roost() => new()
		{
			StageId = 1099,
			DungeonId = 9019,
			FolderName = "1099_Roost",
			StageName = "Roost",
			DisplayName = "노을 능선 (시험)",
			DungeonName = "노을 능선 (시험)",
			DungeonDescription = "구름바다 위에 뜬 세 단의 섬을 달리며 생존하세요.",
			// 노을빛 지형: 라벤더 핑크 수평 지층 띠 (옅은 대비), 따뜻한 연두 풀, 보랏빛 그늘
			WallLight = new Color(0.64f, 0.52f, 0.62f),
			WallDark = new Color(0.46f, 0.36f, 0.50f),
			GrassLight = new Color(0.66f, 0.78f, 0.36f),
			GrassDark = new Color(0.38f, 0.54f, 0.26f),
			Surface = new RorSurfaceRecipe
			{
				WallStyle = RorWallStyle.Blocks,
				WallAccent = new Color(0.30f, 0.24f, 0.36f),
				WallTile = 12f,
				WallBand = 0f,
				WallNoise = 0.25f,
				GrassShade = new Color(0.40f, 0.35f, 0.45f),
				GrassPatch = 0.35f,
				ShadeTint = new Color(1.40f, 1.22f, 1.30f),
			},
			// 열린 바닥 위에 높낮이가 얹힌 구조 (사용자 정정 2026-12-06, RoR2 는 미궁이 아니라 열린 땅의 높낮이)
			// 단 셋: 넓은 바닥 0, 북동 높은 터 8, 서쪽 낮은 터 5. 능선은 틈을 둔 바위 특징, 비탈은 폭 넓게
			StepSoftness = 1.6f,
			Segments = 720,
			Main = new RorLandmass
			{
				Name = "Roost landmass",
				Center = ROOST_CENTER,
				Radii = new Vector2(120f, 120f),
				OutlineWarp = 0.15f,
				Keel = 38f,
				Lip = 3.6f,
				Undulation = 3f,
				Seed = 3,
			},
			Tiers = new[]
			{
				new RorTier { Name = "Open floor", Center = new Vector2(22f, 30f), Bias = 22f, Height = 0f },
				new RorTier { Name = "High terrace", Center = new Vector2(84f, 98f), Bias = 8f, Height = 8f },
				new RorTier { Name = "West shelf", Center = new Vector2(-48f, 62f), Bias = 6f, Height = 5f },
				new RorTier { Name = "East floor", Center = new Vector2(112f, 6f), Bias = 12f, Height = 0f },
			},
			Features = new[]
			{
				new RorFeature { Name = "Ridge west", Center = new Vector2(14f, 104f), Radii = new Vector2(17f, 6f), Angle = 12f, Height = 6f, Edge = 0.35f, TopNoise = 0.8f, OutlineWarp = 0.3f, Rock = 0.85f, Seed = 21 },
				new RorFeature { Name = "Ridge mid", Center = new Vector2(38f, 92f), Radii = new Vector2(13f, 6f), Angle = 15f, Height = 6f, Edge = 0.35f, TopNoise = 0.8f, OutlineWarp = 0.3f, Rock = 0.85f, Seed = 22 },
				new RorFeature { Name = "Floor mound south", Center = new Vector2(30f, 4f), Radii = new Vector2(18f, 13f), Angle = 15f, Height = 3f, Edge = 1f, TopNoise = 0.5f, OutlineWarp = 0.35f, Seed = 23 },
				new RorFeature { Name = "Floor swell east", Center = new Vector2(66f, 30f), Radii = new Vector2(20f, 12f), Angle = 35f, Height = 3.5f, Edge = 1f, TopNoise = 0.5f, OutlineWarp = 0.35f, Seed = 24 },
				new RorFeature { Name = "Floor mound west", Center = new Vector2(-12f, 18f), Radii = new Vector2(20f, 13f), Angle = 25f, Height = 4.5f, Edge = 1f, TopNoise = 0.6f, OutlineWarp = 0.35f, Seed = 28 },
				new RorFeature { Name = "Floor mound center", Center = new Vector2(48f, 62f), Radii = new Vector2(15f, 11f), Angle = -30f, Height = 4f, Edge = 1f, TopNoise = 0.6f, OutlineWarp = 0.35f, Seed = 29 },
				new RorFeature { Name = "Floor mound east", Center = new Vector2(92f, 30f), Radii = new Vector2(18f, 12f), Angle = 10f, Height = 5f, Edge = 1f, TopNoise = 0.6f, OutlineWarp = 0.35f, Seed = 30 },
				new RorFeature { Name = "Floor mound north", Center = new Vector2(4f, 84f), Radii = new Vector2(14f, 10f), Angle = 40f, Height = 4f, Edge = 1f, TopNoise = 0.6f, OutlineWarp = 0.35f, Seed = 31 },
				new RorFeature { Name = "Floor hollow", Center = new Vector2(10f, 50f), Radii = new Vector2(16f, 11f), Angle = 20f, Height = -2.5f, Edge = 1f, TopNoise = 0.3f, Seed = 25 },
				new RorFeature { Name = "Rock dome far west", Center = new Vector2(-84f, 40f), Radii = new Vector2(20f, 16f), Angle = 20f, Height = 14f, Edge = 0.4f, TopNoise = 1.2f, OutlineWarp = 0.3f, Rock = 0.9f, Seed = 26 },
				new RorFeature { Name = "Rock dome south east", Center = new Vector2(96f, -8f), Radii = new Vector2(22f, 14f), Angle = -20f, Height = 12f, Edge = 0.4f, TopNoise = 1.2f, OutlineWarp = 0.3f, Rock = 0.9f, Seed = 27 },
			},
			Ramps = new[]
			{
				new RorRamp { Name = "Floor to high terrace", Width = 20f, Path = new[] { new Vector2(46f, 48f), new Vector2(60f, 66f), new Vector2(72f, 82f) } },
				new RorRamp { Name = "Floor to west shelf", Width = 16f, Path = new[] { new Vector2(-6f, 44f), new Vector2(-28f, 56f), new Vector2(-46f, 62f) } },
			},
			FlatPads = new[] { new Vector3(98f, 106f, 10f) },
			Satellites = new[]
			{
				new RorLandmass { Name = "Roost west chunk", Center = new Vector2(-146f, 40f), Radii = new Vector2(16f, 13f), Keel = 14f, Lip = 2f, Undulation = 0.8f, Seed = 11 },
				new RorLandmass { Name = "Roost east chunk", Center = new Vector2(176f, 14f), Radii = new Vector2(18f, 14f), Keel = 16f, Lip = 2f, Undulation = 0.8f, Seed = 12 },
				new RorLandmass { Name = "Roost far chunk", Center = new Vector2(112f, 170f), Radii = new Vector2(14f, 12f), Keel = 12f, Lip = 2f, Undulation = 0.8f, Seed = 13 },
			},
			SatelliteHeights = new[] { 6f, 15f, 30f },
			SpawnPoints = new[]
			{
				new Vector2(0f, 22f), new Vector2(40f, 16f), new Vector2(58f, 44f), new Vector2(14f, 66f),
				new Vector2(-18f, 30f), new Vector2(36f, 52f), new Vector2(72f, 14f), new Vector2(26f, 86f),
				new Vector2(82f, 100f), new Vector2(100f, 82f), new Vector2(92f, 112f), new Vector2(-44f, 66f),
			},
			// 상자와 성소는 터 가장자리, 능선 틈, 낮은 터 끝에. 텔레포터는 높은 터
			Interactables = new[]
			{
				new RorInteractableRecipe { Name = "High terrace teleporter", Kind = RorInteractableKind.Teleporter, Position = new Vector2(98f, 106f) },
				new RorInteractableRecipe { Name = "Entry scanner", Kind = RorInteractableKind.Scanner, Position = new Vector2(14f, 14f) },
				new RorInteractableRecipe { Name = "Floor south chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(34f, -2f) },
				new RorInteractableRecipe { Name = "Ridge gap chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(30f, 100f) },
				new RorInteractableRecipe { Name = "West shelf end chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(-58f, 74f) },
				new RorInteractableRecipe { Name = "High terrace edge chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(104f, 108f) },
				new RorInteractableRecipe { Name = "Floor luck shrine", Kind = RorInteractableKind.LuckShrine, Position = new Vector2(42f, 28f) },
				new RorInteractableRecipe { Name = "Floor heal spring", Kind = RorInteractableKind.HealSpring, Position = new Vector2(20f, 62f) },
				new RorInteractableRecipe { Name = "West shelf large chest", Kind = RorInteractableKind.LargeChest, Position = new Vector2(-50f, 52f) },
				new RorInteractableRecipe { Name = "High terrace large chest", Kind = RorInteractableKind.LargeChest, Position = new Vector2(104f, 84f) },
				new RorInteractableRecipe { Name = "High terrace blood shrine", Kind = RorInteractableKind.BloodShrine, Position = new Vector2(76f, 108f) },
				new RorInteractableRecipe { Name = "Floor challenge", Kind = RorInteractableKind.Challenge, Position = new Vector2(52f, 8f) },
				new RorInteractableRecipe { Name = "Floor east hold zone", Kind = RorInteractableKind.HoldZone, Position = new Vector2(76f, 40f) },
			},
			// 구름바다 위 짙은 노을. 해는 북북동 낮게 (고도 14도) 앞에서 역광. 팔레트 정본 설계 문서 스테이지 1, 천정은 보라 갈림을 줄인 한 단계 밝은 청
			Atmosphere = new RorAtmosphereRecipe
			{
				ZenithColor = new Color32(0x7B, 0x97, 0xD0, 0xFF),
				HorizonColor = new Color32(0xFF, 0xB2, 0x7A, 0xFF),
				SunDiscColor = new Color32(0xFF, 0xE4, 0xB8, 0xFF),
				SunRadius = 5f,
				SunEdge = 1.6f,
				SunHaloColor = new Color32(0xFF, 0xCF, 0x9E, 0xFF),
				SunHaloExponent = 5f,
				SunHaloStrength = 0.8f,
				HorizonExponent = 2f,
				CloudColor = new Color32(0xF7, 0xB9, 0xA0, 0xFF),
				CloudCoverage = 0.45f,
				CloudHeight = 0.02f,
				CloudScale = 3f,
				CloudSpeed = 0.02f,
				SunPitch = 14f,
				SunYaw = 200f,
				SunColor = new Color32(0xFF, 0xD9, 0xA0, 0xFF),
				SunIntensity = 1.35f,
				SunShadowStrength = 0.55f,
				AmbientSky = new Color32(0x8F, 0xA2, 0xD8, 0xFF),
				AmbientEquator = new Color32(0xF2, 0xB4, 0x93, 0xFF),
				AmbientGround = new Color32(0xB4, 0x8A, 0x9C, 0xFF),
				FogColor = new Color32(0xF6, 0xC3, 0xA0, 0xFF),
				FogStart = 60f,
				FogEnd = 260f,
				CameraFarClip = 1000f,
				CloudSea = new RorCloudSea
				{
					Enabled = true,
					Height = -30f,
					Size = 3000f,
					HorizonFadeStart = 300f,
					HorizonFadeEnd = 1000f,
					TopColor = new Color32(0xFB, 0xD6, 0xBC, 0xFF),
					ShadowColor = new Color32(0xC4, 0x9A, 0xA8, 0xFF),
					Scale = 0.012f,
					FlowA = new Vector2(0.4f, 0.1f),
					FlowB = new Vector2(0.9f, -0.2f),
					Threshold = 0.45f,
					Softness = 0.2f,
				},
				Particles = new[]
				{
					new RorParticleLayer
					{
						Name = "CloudWisps",
						Color = new Color32(0xFF, 0xE1, 0xCC, 0x59),
						ColorAlternate = new Color32(0xF2, 0xB8, 0xA8, 0x40),
						Size = new Vector2(10f, 22f),
						Lifetime = new Vector2(14f, 22f),
						MaxParticles = 260,
						HeightBand = new Vector2(-34f, -8f),
						AboveTiers = false,
						FollowCamera = false,
						Margin = 40f,
						Velocity = new Vector3(0.6f, 0.05f, 0.2f),
						Wander = 0.3f,
					},
					new RorParticleLayer
					{
						Name = "Fireflies",
						Color = new Color32(0xFF, 0xD2, 0x7A, 0xFF),
						ColorAlternate = new Color32(0xFF, 0xB4, 0x5A, 0xFF),
						Size = new Vector2(0.12f, 0.22f),
						Lifetime = new Vector2(5f, 9f),
						MaxParticles = 300,
						HeightBand = new Vector2(0.5f, 4f),
						FollowSize = 50f,
						Velocity = new Vector3(0f, 0.15f, 0f),
						Wander = 0.8f,
						Additive = true,
						Flicker = true,
					},
				},
			},
			// 위 단 무너진 신전 기둥 열과 종탑, 중간 단 깨진 아치와 바위 탑, 하늘의 고리와 부유 바위, 아래 단 단풍 거목
			// 고유 소품: 섬 끝에서 허공으로 끊긴 판자 다리, 섬 끝에 매달린 뿌리 덩이, 경사로 옆과 텔레포터 둘레 깃발
			// 노을 풀밭: 따뜻한 연두 잎에 끝이 노을빛, 분홍과 크림 꽃 군집
			Grass = new RorGrassRecipe
			{
				Seed = 5,
				ClumpsPerSquareMeter = 2.6f,
				BladeHeight = new Vector2(0.5f, 1.1f),
				BladeWidth = 0.09f,
				ClumpRadius = 0.35f,
				PatchThreshold = 0.15f,
				SparseShare = 0.35f,
				FlowerThreshold = 0.45f,
				FlowersPerClump = 1f,
				FlowerDiameter = 0.26f,
				FlowerHeight = new Vector2(0.45f, 0.8f),
				RootColor = new Color(0.35f, 0.45f, 0.25f),
				TipColor = new Color(0.90f, 0.90f, 0.50f),
				EntryThinRadius = 5f,
				FlowerColors = new[]
				{
					new Color(0.98f, 0.62f, 0.72f),
					new Color(1.00f, 0.93f, 0.78f),
					new Color(0.80f, 0.68f, 0.96f),
				},
			},
			// 원경: 층층이 바랜 보랏빛 능선 세 겹, 계단식 절벽, 바위 아치와 기둥, 부서진 돌 고리 (콘셉트 B + D)
			Backdrop = new RorBackdropRecipe
			{
				Center = ROOST_CENTER,
					Ridges = new[]
					{
						new RorBackdropRidge { Name = "Terraced cliffs", Distance = 240f, Arc = new Vector2(20f, 160f), Height = new Vector2(70f, 130f), TerraceSteps = 6, Haze = 0.40f, RockLight = new Color(0.58f, 0.46f, 0.58f), RockDark = new Color(0.38f, 0.30f, 0.42f), NoiseDegrees = 14f, Lean = 0.25f, Seed = 3 },
					},
					Props = new[]
					{
						new RorBackdropProp { Name = "Near arch", Shape = RorPropShape.Arch, Polar = new Vector2(98f, 175f), Size = new Vector3(150f, 110f, 30f), BaseHeight = -45f, Haze = 0.5f, Tint = new Color(0.78f, 0.58f, 0.60f), Damage = 0.2f, Seed = 75 },
						new RorBackdropProp { Name = "Great arch", Shape = RorPropShape.Arch, Polar = new Vector2(100f, 540f), Size = new Vector3(400f, 300f, 46f), BaseHeight = -70f, Haze = 0.84f, Tint = new Color(0.86f, 0.66f, 0.66f), Damage = 0.2f, Seed = 21 },
						new RorBackdropProp { Name = "Back arch", Shape = RorPropShape.Arch, Polar = new Vector2(265f, 520f), Size = new Vector3(300f, 230f, 40f), BaseHeight = -60f, Haze = 0.7f, Tint = new Color(0.86f, 0.66f, 0.66f), Damage = 0.3f, Seed = 51 },
						new RorBackdropProp { Name = "Sun ring", Shape = RorPropShape.Ring, Polar = new Vector2(75f, 640f), Size = new Vector3(280f, 280f, 24f), BaseHeight = 90f, Haze = 0.6f, Tint = new Color(0.92f, 0.82f, 0.78f), Damage = 0.35f, Seed = 24 },
						new RorBackdropProp { Name = "Ring pillar a", Shape = RorPropShape.Pillar, Polar = new Vector2(70f, 625f), Size = new Vector3(22f, 240f, 22f), BaseHeight = -20f, Haze = 0.6f, Tint = new Color(0.92f, 0.82f, 0.78f), Damage = 0.3f, Seed = 25 },
						new RorBackdropProp { Name = "Ring pillar b", Shape = RorPropShape.Pillar, Polar = new Vector2(80f, 635f), Size = new Vector3(20f, 300f, 20f), BaseHeight = -20f, Haze = 0.6f, Tint = new Color(0.92f, 0.82f, 0.78f), Damage = 0.15f, Seed = 26 },
						new RorBackdropProp { Name = "Ring pillar c", Shape = RorPropShape.Pillar, Polar = new Vector2(88f, 610f), Size = new Vector3(20f, 190f, 20f), BaseHeight = -20f, Haze = 0.58f, Tint = new Color(0.92f, 0.82f, 0.78f), Damage = 0.6f, Seed = 27 },
					},
					Masses = new[]
						{
							new RorBackdropMass { Name = "Near masses", Distance = new Vector2(290f, 30f), Arc = new Vector2(90f, 360f), Count = 7, Height = new Vector2(70f, 140f), Width = new Vector2(28f, 55f), BaseHeight = -60f, Haze = 0.18f, RockLight = new Color(0.50f, 0.38f, 0.56f), RockDark = new Color(0.30f, 0.22f, 0.38f), Sides = 8, Rows = 8, Roughness = 0.2f, Taper = 0.28f, Bulge = 0.12f, StrataContrast = 0.22f, Seed = 81 },
							new RorBackdropMass { Name = "Mid masses", Distance = new Vector2(450f, 60f), Arc = new Vector2(90f, 360f), Count = 12, Height = new Vector2(110f, 210f), Width = new Vector2(40f, 80f), BaseHeight = -80f, Haze = 0.38f, RockLight = new Color(0.60f, 0.48f, 0.64f), RockDark = new Color(0.38f, 0.29f, 0.46f), Sides = 8, Rows = 8, Roughness = 0.2f, Taper = 0.28f, Bulge = 0.12f, StrataContrast = 0.22f, Seed = 82 },
							new RorBackdropMass { Name = "Far masses", Distance = new Vector2(680f, 90f), Arc = new Vector2(90f, 360f), Count = 18, Height = new Vector2(160f, 300f), Width = new Vector2(55f, 110f), BaseHeight = -100f, Haze = 0.58f, RockLight = new Color(0.68f, 0.56f, 0.70f), RockDark = new Color(0.48f, 0.38f, 0.56f), Sides = 8, Rows = 8, Roughness = 0.2f, Taper = 0.28f, Bulge = 0.12f, StrataContrast = 0.22f, Seed = 83 },
						},
						Falls = new[]
					{
						new RorBackdropFall { Name = "Cliff waterfall", Polar = new Vector2(82f, 236f), Width = new Vector2(26f, 52f), Heights = new Vector2(92f, -30f), Haze = 0.5f, TopColor = new Color(0.98f, 0.88f, 0.84f), BottomColor = new Color(0.98f, 0.80f, 0.74f), Seed = 41 },
					},
			},
			Props = new RorPropRecipe
			{
				Seed = 1099,
				LandmarkSink = 2.2f,
				StoneColor = new Color(0.90f, 0.84f, 0.75f),
				AccentColor = new Color(0.89f, 0.34f, 0.25f),
				WoodColor = new Color(0.48f, 0.35f, 0.28f),
				PlantColor = new Color(0.61f, 0.72f, 0.35f),
				DryColor = new Color(0.82f, 0.76f, 0.38f),
				Landmarks = new[]
				{
					new RorLandmark { Name = "Plaza broken arch", Shape = RorPropShape.Arch, Position = ROOST_CENTER, Size = new Vector3(22f, 17f, 2.6f), Yaw = 60f, Damage = 0.5f, SearchRadius = 6f, Seed = 6 },
					new RorLandmark { Name = "Ridge gap arch", Shape = RorPropShape.Arch, Position = new Vector2(26f, 98f), Size = new Vector3(20f, 14f, 3f), Yaw = 100f, Damage = 0.3f, SearchRadius = 14f, Seed = 41 },
					new RorLandmark { Name = "Big boulder a", Shape = RorPropShape.Outcrop, Position = new Vector2(10f, 28f), Size = new Vector3(15f, 11f, 13f), SearchRadius = 20f, Seed = 42, Tilt = 8f },
					new RorLandmark { Name = "Big boulder b", Shape = RorPropShape.Outcrop, Position = new Vector2(64f, 32f), Size = new Vector3(18f, 13f, 15f), SearchRadius = 20f, Seed = 43, Tilt = -10f },
					new RorLandmark { Name = "Big boulder c", Shape = RorPropShape.Outcrop, Position = new Vector2(34f, 72f), Size = new Vector3(13f, 10f, 13f), SearchRadius = 20f, Seed = 44, Tilt = 6f },
					new RorLandmark { Name = "Big boulder d", Shape = RorPropShape.Outcrop, Position = new Vector2(-6f, 58f), Size = new Vector3(16f, 12f, 15f), SearchRadius = 20f, Seed = 45, Tilt = -8f },
					new RorLandmark { Name = "Big boulder e", Shape = RorPropShape.Outcrop, Position = new Vector2(100f, 62f), Size = new Vector3(18f, 13f, 16f), SearchRadius = 20f, Seed = 46, Tilt = 10f },
					new RorLandmark { Name = "Big boulder f", Shape = RorPropShape.Outcrop, Position = new Vector2(62f, 12f), Size = new Vector3(13f, 9f, 13f), SearchRadius = 20f, Seed = 47, Tilt = -6f },
					new RorLandmark { Name = "Big boulder g", Shape = RorPropShape.Outcrop, Position = new Vector2(96f, 112f), Size = new Vector3(15f, 11f, 13f), SearchRadius = 20f, Seed = 48, Tilt = 8f },
					new RorLandmark { Name = "Big boulder h", Shape = RorPropShape.Outcrop, Position = new Vector2(-52f, 50f), Size = new Vector3(16f, 12f, 15f), SearchRadius = 20f, Seed = 49, Tilt = -10f },
					new RorLandmark { Name = "Stone ledge a", Shape = RorPropShape.WallChunk, Position = new Vector2(-34f, 14f), Size = new Vector3(22f, 2.4f, 5f), Yaw = 20f, SearchRadius = 28f, Seed = 60 },
					new RorLandmark { Name = "Stone ledge b", Shape = RorPropShape.WallChunk, Position = new Vector2(60f, 92f), Size = new Vector3(20f, 2.2f, 5f), Yaw = 75f, SearchRadius = 28f, Seed = 61 },
					new RorLandmark { Name = "Stone ledge c", Shape = RorPropShape.WallChunk, Position = new Vector2(80f, 70f), Size = new Vector3(24f, 2.6f, 5f), Yaw = 160f, SearchRadius = 28f, Seed = 62 },
					new RorLandmark { Name = "Stone ledge d", Shape = RorPropShape.WallChunk, Position = new Vector2(-20f, 40f), Size = new Vector3(18f, 2.2f, 5f), Yaw = 40f, SearchRadius = 28f, Seed = 63 },
					new RorLandmark { Name = "Stone ledge e", Shape = RorPropShape.WallChunk, Position = new Vector2(-14f, 96f), Size = new Vector3(20f, 2.4f, 5f), Yaw = 110f, SearchRadius = 28f, Seed = 64 },
					new RorLandmark { Name = "Stone ledge f", Shape = RorPropShape.WallChunk, Position = new Vector2(46f, 10f), Size = new Vector3(18f, 2.0f, 5f), Yaw = 10f, SearchRadius = 28f, Seed = 65 },
					new RorLandmark { Name = "Rim pillar a", Shape = RorPropShape.Pillar, Position = RoostPolar(108f, 100f), Size = new Vector3(2.4f, 12f, 2.4f), Tilt = 3f, Yaw = 20f, Seed = 1 },
					new RorLandmark { Name = "Rim pillar b", Shape = RorPropShape.Pillar, Position = RoostPolar(106f, 90f), Size = new Vector3(2.4f, 14f, 2.4f), Seed = 2 },
					new RorLandmark { Name = "Rim pillar c", Shape = RorPropShape.Pillar, Position = RoostPolar(108f, 80f), Size = new Vector3(2.4f, 8f, 2.4f), Damage = 0.8f, Seed = 3 },
					new RorLandmark { Name = "Leaning bell tower", Shape = RorPropShape.Pillar, Position = RoostPolar(104f, 260f), Size = new Vector3(8f, 28f, 8f), Tilt = 5f, Yaw = 140f, Damage = 0.3f, Seed = 5 },
					new RorLandmark { Name = "Rock tower east", Shape = RorPropShape.Spire, Position = RoostPolar(100f, 10f), Size = new Vector3(9f, 32f, 9f), Tilt = 2f, Seed = 7 },
					new RorLandmark { Name = "Rock tower west", Shape = RorPropShape.Spire, Position = RoostPolar(100f, 185f), Size = new Vector3(9f, 26f, 9f), Tilt = -3f, Seed = 18 },
					new RorLandmark { Name = "Sky stone ring", Shape = RorPropShape.Ring, Position = new Vector2(-70f, 90f), Size = new Vector3(26f, 26f, 2.4f), Yaw = 35f, Lift = 12f, Seed = 8 },
					new RorLandmark { Name = "Floating rock west", Shape = RorPropShape.FloatingRock, Position = new Vector2(-130f, -30f), Size = new Vector3(12f, 14f, 11f), Lift = 18f, Seed = 9 },
					new RorLandmark { Name = "Floating rock east", Shape = RorPropShape.FloatingRock, Position = new Vector2(180f, 90f), Size = new Vector3(10f, 12f, 10f), Lift = 26f, Seed = 10 },
					new RorLandmark { Name = "Floating rock north", Shape = RorPropShape.FloatingRock, Position = new Vector2(40f, 180f), Size = new Vector3(14f, 16f, 13f), Lift = 40f, Seed = 11 },
					new RorLandmark { Name = "Plaza red maple", Shape = RorPropShape.Tree, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Accent, Position = RoostPolar(11f, 200f), Size = new Vector3(16f, 20f, 16f), SearchRadius = 14f, Seed = 12 },
					new RorLandmark { Name = "West chunk pillar", Shape = RorPropShape.Pillar, Position = new Vector2(-146f, 40f), Size = new Vector3(2f, 7f, 2f), Damage = 0.5f, SearchRadius = 5f, Seed = 13 },
					new RorLandmark { Name = "West broken bridge", Shape = RorPropShape.BrokenBridge, Tint = RorPropTint.Wood, Anchor = RorPropAnchor.Overhang, Position = new Vector2(-78f, 40f), Size = new Vector3(14f, 3f, 3.2f), Yaw = 180f, SearchRadius = 30f, Seed = 14 },
					new RorLandmark { Name = "South broken bridge", Shape = RorPropShape.BrokenBridge, Tint = RorPropTint.Wood, Anchor = RorPropAnchor.Overhang, Position = new Vector2(22f, -75f), Size = new Vector3(12f, 3f, 3f), Yaw = 90f, SearchRadius = 30f, Seed = 15 },
					new RorLandmark { Name = "Hanging roots southwest", Shape = RorPropShape.RootClump, Tint = RorPropTint.Wood, Anchor = RorPropAnchor.Hang, Position = new Vector2(-50f, -40f), Size = new Vector3(6f, 9f, 5f), Yaw = 225f, SearchRadius = 30f, Seed = 16 },
					new RorLandmark { Name = "Hanging roots east", Shape = RorPropShape.RootClump, Tint = RorPropTint.Wood, Anchor = RorPropAnchor.Hang, Position = new Vector2(135f, 60f), Size = new Vector3(6f, 10f, 5f), SearchRadius = 30f, Seed = 17 },
				},
				Cover = new[]
				{
					new RorCoverGroup { Name = "Plaza rocks", Tier = 0, Center = ROOST_CENTER, Radius = 14f, Count = 4 },
					new RorCoverGroup { Name = "Ring east rocks", Tier = 0, Center = RoostPolar(RoostRingRadius, 30f), Radius = 8f, Count = 3 },
					new RorCoverGroup { Name = "Ring south walls", Shape = RorPropShape.WallChunk, Tier = 0, Center = RoostPolar(RoostRingRadius, 270f), Radius = 8f, Count = 3, WidthRange = new Vector2(2.6f, 4f) },
					new RorCoverGroup { Name = "High north rocks", Tier = 1, Center = new Vector2(88f, 104f), Radius = 8f, Count = 3 },
					new RorCoverGroup { Name = "High south rocks", Tier = 1, Center = new Vector2(100f, 88f), Radius = 8f, Count = 3 },
					new RorCoverGroup { Name = "High pillar stumps", Shape = RorPropShape.Pillar, Tier = 1, Center = new Vector2(76f, 96f), Radius = 8f, Count = 3, WidthRange = new Vector2(1.4f, 2f) },
				},
				Clusters = new[]
				{
					new RorPropCluster { Name = "Teleporter banners", Shape = RorPropShape.Banner, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Accent, Pattern = RorClusterPattern.Circle, Points = new[] { new Vector2(98f, 106f) }, Radius = 5.5f, Count = 6, FaceAlong = true, HeightRange = new Vector2(5f, 5.5f), WidthRange = new Vector2(1.5f, 1.7f), MaxSlope = 0.6f, MaxRelief = 2f },
				},
				Decor = new[]
				{
					new RorDecorScatter { Name = "Grass", Count = 90, ClumpCount = 14, ClumpRadius = 7f },
					new RorDecorScatter { Name = "Pebbles", Shape = RorPropShape.Boulder, Tint = RorPropTint.Stone, Count = 30, HeightRange = new Vector2(0.25f, 0.5f), WidthRange = new Vector2(0.7f, 1.3f), MaxSlope = 0.6f, ClumpCount = 8, ClumpRadius = 5f, AlignToGround = 0.7f },
				},
			},
		};

		[MenuItem("WM/Dungeon/Bake Roost Stage")]
		public static void BakeRoost() => RorStageBaker.Bake(Roost());
	}
}
