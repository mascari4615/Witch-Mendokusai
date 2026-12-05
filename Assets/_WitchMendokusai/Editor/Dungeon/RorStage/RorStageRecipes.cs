using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 스테이지 설계도 모음과 굽기 메뉴. 설계도 수치가 곧 스테이지의 지도
	public static class RorStageRecipes
	{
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
				WallStyle = RorWallStyle.Banded,
				WallAccent = new Color(0.30f, 0.24f, 0.36f),
				WallTile = 12f,
				WallBand = 0.2f,
				GrassShade = new Color(0.40f, 0.35f, 0.45f),
				GrassPatch = 0.35f,
				ShadeTint = new Color(1.40f, 1.22f, 1.30f),
			},
			Main = new RorLandmass
			{
				Name = "Roost landmass",
				Center = new Vector2(30f, 50f),
				Radii = new Vector2(120f, 105f),
				OutlineWarp = 0.22f,
				Keel = 38f,
				Lip = 3.6f,
				Undulation = 1.0f,
				Seed = 3,
			},
			Tiers = new[]
			{
				new RorTier { Name = "Lower meadow", Center = new Vector2(0f, 0f), Bias = 14f, Height = 0f },
				new RorTier { Name = "Middle terraces", Center = new Vector2(66f, 58f), Bias = 12f, Height = 11f },
				new RorTier { Name = "Upper ruin crown", Center = new Vector2(20f, 112f), Bias = 8f, Height = 24f },
			},
			Ramps = new[]
			{
				new RorRamp { Name = "Lower to middle", Width = 8f, Path = new[] { new Vector2(24f, 10f), new Vector2(44f, 32f), new Vector2(58f, 48f) } },
				new RorRamp { Name = "Middle to upper", Width = 8f, Path = new[] { new Vector2(70f, 66f), new Vector2(60f, 84f), new Vector2(44f, 90f), new Vector2(34f, 104f), new Vector2(22f, 112f) } },
				new RorRamp { Name = "Lower to upper", Width = 9f, Path = new[] { new Vector2(-22f, 22f), new Vector2(-30f, 60f), new Vector2(-14f, 98f), new Vector2(8f, 110f) } },
			},
			Satellites = new[]
			{
				new RorLandmass { Name = "Roost west chunk", Center = new Vector2(-112f, 40f), Radii = new Vector2(16f, 13f), Keel = 14f, Lip = 2f, Undulation = 0.8f, Seed = 11 },
				new RorLandmass { Name = "Roost east chunk", Center = new Vector2(150f, 20f), Radii = new Vector2(18f, 14f), Keel = 16f, Lip = 2f, Undulation = 0.8f, Seed = 12 },
				new RorLandmass { Name = "Roost far chunk", Center = new Vector2(100f, 135f), Radii = new Vector2(14f, 12f), Keel = 12f, Lip = 2f, Undulation = 0.8f, Seed = 13 },
			},
			SatelliteHeights = new[] { 6f, 15f, 30f },
			SpawnPoints = new[]
			{
				new Vector2(-20f, 10f), new Vector2(10f, -25f), new Vector2(30f, -5f), new Vector2(-35f, -20f),
				new Vector2(60f, 40f), new Vector2(80f, 70f), new Vector2(45f, 60f), new Vector2(75f, 30f),
				new Vector2(10f, 110f), new Vector2(30f, 125f), new Vector2(-5f, 95f), new Vector2(40f, 100f),
			},
			// 아래 단 5, 중간 단 4, 위 단 3과 텔레포터. 갈림길 끝과 가장자리 막다른 곳에 섞음
			Interactables = new[]
			{
				new RorInteractableRecipe { Name = "Upper crown teleporter", Kind = RorInteractableKind.Teleporter, Position = new Vector2(8f, 122f) },
				new RorInteractableRecipe { Name = "Entry scanner", Kind = RorInteractableKind.Scanner, Position = new Vector2(-14f, -10f) },
				new RorInteractableRecipe { Name = "West meadow edge chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(-30f, 5f) },
				new RorInteractableRecipe { Name = "South rim chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(25f, -22f) },
				new RorInteractableRecipe { Name = "Lower ramp foot luck", Kind = RorInteractableKind.LuckShrine, Position = new Vector2(14f, 18f) },
				new RorInteractableRecipe { Name = "Lower fork spring", Kind = RorInteractableKind.HealSpring, Position = new Vector2(-4f, 30f) },
				new RorInteractableRecipe { Name = "Middle terrace large chest", Kind = RorInteractableKind.LargeChest, Position = new Vector2(95f, 55f) },
				new RorInteractableRecipe { Name = "East terrace dead end chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(108f, 72f) },
				new RorInteractableRecipe { Name = "Middle north blood shrine", Kind = RorInteractableKind.BloodShrine, Position = new Vector2(95f, 85f) },
				new RorInteractableRecipe { Name = "Middle flat challenge", Kind = RorInteractableKind.Challenge, Position = new Vector2(90f, 30f) },
				new RorInteractableRecipe { Name = "Crown west hold zone", Kind = RorInteractableKind.HoldZone, Position = new Vector2(-30f, 105f) },
				new RorInteractableRecipe { Name = "Crown east large chest", Kind = RorInteractableKind.LargeChest, Position = new Vector2(38f, 122f) },
				new RorInteractableRecipe { Name = "Crown hidden chest", Kind = RorInteractableKind.SmallChest, Position = new Vector2(-15f, 118f) },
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
				Center = new Vector2(30f, 50f),
					Ridges = new[]
					{
						new RorBackdropRidge { Name = "Terraced cliffs", Distance = 240f, Arc = new Vector2(20f, 160f), Height = new Vector2(70f, 130f), TerraceSteps = 6, Haze = 0.40f, RockLight = new Color(0.58f, 0.46f, 0.58f), RockDark = new Color(0.38f, 0.30f, 0.42f), NoiseDegrees = 14f, Lean = 0.25f, Seed = 3 },
						new RorBackdropRidge { Name = "Near ridge", Distance = 330f, Height = new Vector2(80f, 150f), Haze = 0.58f, RockLight = new Color(0.62f, 0.50f, 0.62f), RockDark = new Color(0.42f, 0.34f, 0.46f), NoiseDegrees = 11f, Seed = 5 },
						new RorBackdropRidge { Name = "Mid ridge", Distance = 500f, Height = new Vector2(170f, 280f), Haze = 0.78f, NoiseDegrees = 8f, RockLight = new Color(0.72f, 0.60f, 0.70f), RockDark = new Color(0.52f, 0.42f, 0.54f), Seed = 7 },
						new RorBackdropRidge { Name = "Far ridge", Distance = 720f, Height = new Vector2(270f, 400f), Haze = 0.92f, NoiseDegrees = 6f, RockLight = new Color(0.80f, 0.68f, 0.74f), RockDark = new Color(0.62f, 0.50f, 0.60f), Seed = 9 },
					},
					Props = new[]
					{
						new RorBackdropProp { Name = "Great arch", Shape = RorPropShape.Arch, Polar = new Vector2(100f, 540f), Size = new Vector3(400f, 300f, 46f), BaseHeight = -70f, Haze = 0.84f, Tint = new Color(0.86f, 0.66f, 0.66f), Damage = 0.2f, Seed = 21 },
						new RorBackdropProp { Name = "Stack west", Shape = RorPropShape.Spire, Polar = new Vector2(135f, 380f), Size = new Vector3(60f, 210f, 60f), BaseHeight = -50f, Haze = 0.76f, Tint = new Color(0.84f, 0.64f, 0.66f), Seed = 22 },
						new RorBackdropProp { Name = "Stack east", Shape = RorPropShape.Spire, Polar = new Vector2(62f, 420f), Size = new Vector3(70f, 250f, 70f), BaseHeight = -50f, Haze = 0.80f, Tint = new Color(0.84f, 0.64f, 0.68f), Seed = 23 },
						new RorBackdropProp { Name = "Sun ring", Shape = RorPropShape.Ring, Polar = new Vector2(75f, 640f), Size = new Vector3(280f, 280f, 24f), BaseHeight = 90f, Haze = 0.6f, Tint = new Color(0.92f, 0.82f, 0.78f), Damage = 0.35f, Seed = 24 },
						new RorBackdropProp { Name = "Ring pillar a", Shape = RorPropShape.Pillar, Polar = new Vector2(70f, 625f), Size = new Vector3(22f, 240f, 22f), BaseHeight = -20f, Haze = 0.6f, Tint = new Color(0.92f, 0.82f, 0.78f), Damage = 0.3f, Seed = 25 },
						new RorBackdropProp { Name = "Ring pillar b", Shape = RorPropShape.Pillar, Polar = new Vector2(80f, 635f), Size = new Vector3(20f, 300f, 20f), BaseHeight = -20f, Haze = 0.6f, Tint = new Color(0.92f, 0.82f, 0.78f), Damage = 0.15f, Seed = 26 },
						new RorBackdropProp { Name = "Ring pillar c", Shape = RorPropShape.Pillar, Polar = new Vector2(88f, 610f), Size = new Vector3(20f, 190f, 20f), BaseHeight = -20f, Haze = 0.58f, Tint = new Color(0.92f, 0.82f, 0.78f), Damage = 0.6f, Seed = 27 },
						new RorBackdropProp { Name = "Far pine 1", Shape = RorPropShape.Spire, Polar = new Vector2(38f, 280f), Size = new Vector3(25f, 141f, 25f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 101 },
						new RorBackdropProp { Name = "Far pine 2", Shape = RorPropShape.Spire, Polar = new Vector2(41f, 398f), Size = new Vector3(32f, 179f, 32f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 102 },
						new RorBackdropProp { Name = "Far pine 3", Shape = RorPropShape.Spire, Polar = new Vector2(50f, 315f), Size = new Vector3(29f, 160f, 29f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 103 },
						new RorBackdropProp { Name = "Far pine 4", Shape = RorPropShape.Spire, Polar = new Vector2(49f, 422f), Size = new Vector3(31f, 170f, 31f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 104 },
						new RorBackdropProp { Name = "Far pine 5", Shape = RorPropShape.Spire, Polar = new Vector2(52f, 280f), Size = new Vector3(24f, 131f, 24f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 105 },
						new RorBackdropProp { Name = "Far pine 6", Shape = RorPropShape.Spire, Polar = new Vector2(60f, 436f), Size = new Vector3(37f, 206f, 37f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 106 },
						new RorBackdropProp { Name = "Far pine 7", Shape = RorPropShape.Spire, Polar = new Vector2(63f, 285f), Size = new Vector3(24f, 136f, 24f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 107 },
						new RorBackdropProp { Name = "Far pine 8", Shape = RorPropShape.Spire, Polar = new Vector2(65f, 432f), Size = new Vector3(38f, 209f, 38f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 108 },
						new RorBackdropProp { Name = "Far pine 9", Shape = RorPropShape.Spire, Polar = new Vector2(70f, 279f), Size = new Vector3(27f, 152f, 27f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 109 },
						new RorBackdropProp { Name = "Far pine 10", Shape = RorPropShape.Spire, Polar = new Vector2(73f, 420f), Size = new Vector3(30f, 164f, 30f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 110 },
						new RorBackdropProp { Name = "Far pine 11", Shape = RorPropShape.Spire, Polar = new Vector2(75f, 279f), Size = new Vector3(30f, 169f, 30f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 111 },
						new RorBackdropProp { Name = "Far pine 12", Shape = RorPropShape.Spire, Polar = new Vector2(81f, 422f), Size = new Vector3(31f, 172f, 31f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 112 },
						new RorBackdropProp { Name = "Far pine 13", Shape = RorPropShape.Spire, Polar = new Vector2(84f, 304f), Size = new Vector3(30f, 166f, 30f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 113 },
						new RorBackdropProp { Name = "Far pine 14", Shape = RorPropShape.Spire, Polar = new Vector2(88f, 420f), Size = new Vector3(32f, 180f, 32f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 114 },
						new RorBackdropProp { Name = "Far pine 15", Shape = RorPropShape.Spire, Polar = new Vector2(90f, 297f), Size = new Vector3(23f, 128f, 23f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 115 },
						new RorBackdropProp { Name = "Far pine 16", Shape = RorPropShape.Spire, Polar = new Vector2(91f, 436f), Size = new Vector3(28f, 155f, 28f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 116 },
						new RorBackdropProp { Name = "Far pine 17", Shape = RorPropShape.Spire, Polar = new Vector2(93f, 306f), Size = new Vector3(24f, 135f, 24f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 117 },
						new RorBackdropProp { Name = "Far pine 18", Shape = RorPropShape.Spire, Polar = new Vector2(100f, 419f), Size = new Vector3(32f, 175f, 32f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 118 },
						new RorBackdropProp { Name = "Far pine 19", Shape = RorPropShape.Spire, Polar = new Vector2(106f, 285f), Size = new Vector3(26f, 142f, 26f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 119 },
						new RorBackdropProp { Name = "Far pine 20", Shape = RorPropShape.Spire, Polar = new Vector2(105f, 427f), Size = new Vector3(31f, 170f, 31f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 120 },
						new RorBackdropProp { Name = "Far pine 21", Shape = RorPropShape.Spire, Polar = new Vector2(109f, 312f), Size = new Vector3(25f, 137f, 25f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 121 },
						new RorBackdropProp { Name = "Far pine 22", Shape = RorPropShape.Spire, Polar = new Vector2(114f, 440f), Size = new Vector3(29f, 159f, 29f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 122 },
						new RorBackdropProp { Name = "Far pine 23", Shape = RorPropShape.Spire, Polar = new Vector2(114f, 286f), Size = new Vector3(29f, 160f, 29f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 123 },
						new RorBackdropProp { Name = "Far pine 24", Shape = RorPropShape.Spire, Polar = new Vector2(121f, 407f), Size = new Vector3(31f, 174f, 31f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 124 },
						new RorBackdropProp { Name = "Far pine 25", Shape = RorPropShape.Spire, Polar = new Vector2(122f, 298f), Size = new Vector3(22f, 122f, 22f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 125 },
						new RorBackdropProp { Name = "Far pine 26", Shape = RorPropShape.Spire, Polar = new Vector2(129f, 440f), Size = new Vector3(39f, 215f, 39f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 126 },
						new RorBackdropProp { Name = "Far pine 27", Shape = RorPropShape.Spire, Polar = new Vector2(132f, 323f), Size = new Vector3(22f, 121f, 22f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 127 },
						new RorBackdropProp { Name = "Far pine 28", Shape = RorPropShape.Spire, Polar = new Vector2(133f, 443f), Size = new Vector3(37f, 204f, 37f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 128 },
						new RorBackdropProp { Name = "Far pine 29", Shape = RorPropShape.Spire, Polar = new Vector2(137f, 322f), Size = new Vector3(28f, 153f, 28f), BaseHeight = 10f, Haze = 0.55f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 129 },
						new RorBackdropProp { Name = "Far pine 30", Shape = RorPropShape.Spire, Polar = new Vector2(143f, 410f), Size = new Vector3(30f, 165f, 30f), BaseHeight = 10f, Haze = 0.72f, Tint = new Color(0.50f, 0.30f, 0.32f), Seed = 130 },
					},
			},
			Props = new RorPropRecipe
			{
				Seed = 1099,
				StoneColor = new Color(0.90f, 0.84f, 0.75f),
				AccentColor = new Color(0.89f, 0.34f, 0.25f),
				WoodColor = new Color(0.48f, 0.35f, 0.28f),
				PlantColor = new Color(0.61f, 0.72f, 0.35f),
				DryColor = new Color(0.82f, 0.76f, 0.38f),
				Landmarks = new[]
				{
					new RorLandmark { Name = "Temple pillar west", Shape = RorPropShape.Pillar, Position = new Vector2(-6f, 136f), Size = new Vector3(2.4f, 12f, 2.4f), Tilt = 3f, Yaw = 20f, Seed = 1 },
					new RorLandmark { Name = "Temple pillar inner west", Shape = RorPropShape.Pillar, Position = new Vector2(8f, 140f), Size = new Vector3(2.4f, 14f, 2.4f), Seed = 2 },
					new RorLandmark { Name = "Temple pillar inner east", Shape = RorPropShape.Pillar, Position = new Vector2(22f, 141f), Size = new Vector3(2.4f, 8f, 2.4f), Damage = 0.8f, Seed = 3 },
					new RorLandmark { Name = "Temple pillar east", Shape = RorPropShape.Pillar, Position = new Vector2(36f, 138f), Size = new Vector3(2.4f, 13f, 2.4f), Tilt = 4f, Yaw = 200f, Seed = 4 },
					new RorLandmark { Name = "Leaning bell tower", Shape = RorPropShape.Pillar, Position = new Vector2(-20f, 130f), Size = new Vector3(8f, 28f, 8f), Tilt = 5f, Yaw = 140f, Damage = 0.3f, Seed = 5 },
					new RorLandmark { Name = "Broken cathedral arch", Shape = RorPropShape.Arch, Position = new Vector2(88f, 52f), Size = new Vector3(22f, 17f, 2.6f), Yaw = 60f, Damage = 0.35f, SearchRadius = 6f, Seed = 6 },
					new RorLandmark { Name = "Rock tower", Shape = RorPropShape.Spire, Position = new Vector2(120f, 90f), Size = new Vector3(9f, 32f, 9f), Tilt = 2f, Seed = 7 },
					new RorLandmark { Name = "Sky stone ring", Shape = RorPropShape.Ring, Position = new Vector2(-50f, 80f), Size = new Vector3(26f, 26f, 2.4f), Yaw = 35f, Lift = 12f, Seed = 8 },
					new RorLandmark { Name = "Floating rock west", Shape = RorPropShape.FloatingRock, Position = new Vector2(-100f, -20f), Size = new Vector3(12f, 14f, 11f), Lift = 18f, Seed = 9 },
					new RorLandmark { Name = "Floating rock east", Shape = RorPropShape.FloatingRock, Position = new Vector2(160f, 90f), Size = new Vector3(10f, 12f, 10f), Lift = 26f, Seed = 10 },
					new RorLandmark { Name = "Floating rock north", Shape = RorPropShape.FloatingRock, Position = new Vector2(60f, 170f), Size = new Vector3(14f, 16f, 13f), Lift = 40f, Seed = 11 },
					new RorLandmark { Name = "Red maple", Shape = RorPropShape.Tree, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Accent, Position = new Vector2(-40f, 10f), Size = new Vector3(16f, 20f, 16f), SearchRadius = 14f, Seed = 12 },
					new RorLandmark { Name = "West chunk pillar", Shape = RorPropShape.Pillar, Position = new Vector2(-112f, 40f), Size = new Vector3(2f, 7f, 2f), Damage = 0.5f, SearchRadius = 5f, Seed = 13 },
					new RorLandmark { Name = "West broken bridge", Shape = RorPropShape.BrokenBridge, Tint = RorPropTint.Wood, Anchor = RorPropAnchor.Overhang, Position = new Vector2(-84f, 40f), Size = new Vector3(14f, 3f, 3.2f), Yaw = 180f, SearchRadius = 30f, Seed = 14 },
					new RorLandmark { Name = "South broken bridge", Shape = RorPropShape.BrokenBridge, Tint = RorPropTint.Wood, Anchor = RorPropAnchor.Overhang, Position = new Vector2(24f, -50f), Size = new Vector3(12f, 3f, 3f), Yaw = 90f, SearchRadius = 30f, Seed = 15 },
					new RorLandmark { Name = "Hanging roots southwest", Shape = RorPropShape.RootClump, Tint = RorPropTint.Wood, Anchor = RorPropAnchor.Hang, Position = new Vector2(-60f, -30f), Size = new Vector3(6f, 9f, 5f), Yaw = 225f, SearchRadius = 30f, Seed = 16 },
					new RorLandmark { Name = "Hanging roots east", Shape = RorPropShape.RootClump, Tint = RorPropTint.Wood, Anchor = RorPropAnchor.Hang, Position = new Vector2(135f, 70f), Size = new Vector3(6f, 10f, 5f), SearchRadius = 30f, Seed = 17 },
				},
				Cover = new[]
				{
					new RorCoverGroup { Name = "Lower west rocks", Tier = 0, Center = new Vector2(-32f, -2f), Radius = 12f, Count = 4 },
					new RorCoverGroup { Name = "Lower south walls", Shape = RorPropShape.WallChunk, Tier = 0, Center = new Vector2(14f, -36f), Radius = 10f, Count = 3, WidthRange = new Vector2(2.6f, 4f) },
					new RorCoverGroup { Name = "Lower southwest rocks", Tier = 0, Center = new Vector2(-12f, -38f), Radius = 10f, Count = 3 },
					new RorCoverGroup { Name = "Middle pillar stumps", Shape = RorPropShape.Pillar, Tier = 1, Center = new Vector2(96f, 74f), Radius = 12f, Count = 4, WidthRange = new Vector2(1.4f, 2f) },
					new RorCoverGroup { Name = "Middle east rocks", Tier = 1, Center = new Vector2(100f, 38f), Radius = 12f, Count = 4 },
					new RorCoverGroup { Name = "Middle south walls", Shape = RorPropShape.WallChunk, Tier = 1, Center = new Vector2(52f, 20f), Radius = 8f, Count = 3, WidthRange = new Vector2(2.6f, 4f) },
					new RorCoverGroup { Name = "Crown walls", Shape = RorPropShape.WallChunk, Tier = 2, Center = new Vector2(0f, 124f), Radius = 10f, Count = 3, WidthRange = new Vector2(2.6f, 4f) },
					new RorCoverGroup { Name = "Crown east rocks", Tier = 2, Center = new Vector2(44f, 116f), Radius = 10f, Count = 3 },
				},
				Clusters = new[]
				{
					new RorPropCluster { Name = "Lower ramp banners", Shape = RorPropShape.Banner, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Accent, Pattern = RorClusterPattern.Line, RampIndex = 0, Spacing = 9f, BothSides = true, FaceAlong = true, Count = 8, HeightRange = new Vector2(4f, 5f), WidthRange = new Vector2(1.3f, 1.6f), MaxSlope = 0.6f, MaxRelief = 2f },
					new RorPropCluster { Name = "Crown ramp banners", Shape = RorPropShape.Banner, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Accent, Pattern = RorClusterPattern.Line, RampIndex = 1, Spacing = 10f, BothSides = true, FaceAlong = true, Count = 8, HeightRange = new Vector2(4f, 5f), WidthRange = new Vector2(1.3f, 1.6f), MaxSlope = 0.6f, MaxRelief = 2f },
					new RorPropCluster { Name = "Teleporter banners", Shape = RorPropShape.Banner, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Accent, Pattern = RorClusterPattern.Circle, Points = new[] { new Vector2(8f, 122f) }, Radius = 9f, Count = 6, FaceAlong = true, HeightRange = new Vector2(5f, 5.5f), WidthRange = new Vector2(1.5f, 1.7f), MaxSlope = 0.6f, MaxRelief = 2f },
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
