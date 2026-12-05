using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 스테이지 설계도 모음과 굽기 메뉴. 설계도 수치가 곧 스테이지의 지도
	public static class RorStageRecipes
	{
		private static readonly Vector2 ROOST_CENTER = new(22f, 40f);
		// 진입 (0, 0) 이 낮은 고리 위에 오도록 고리 반지름은 광장 가운데에서 원점까지 거리
		private static readonly float RoostRingRadius = ROOST_CENTER.magnitude;
		private static readonly float RoostEntryAngle = Mathf.Atan2(-ROOST_CENTER.y, -ROOST_CENTER.x) * Mathf.Rad2Deg;
		private static readonly float ROOST_LEDGE_RADIUS = 78f;

		private static Vector2 RoostPolar(float radius, float degrees)
		{
			float radians = degrees * Mathf.Deg2Rad;
			return ROOST_CENTER + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
		}

		private static RorRoutePoint[] RoostArc(float radius, float fromDegrees, float toDegrees, float height, float stepDegrees)
		{
			int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(toDegrees - fromDegrees) / stepDegrees));
			RorRoutePoint[] points = new RorRoutePoint[steps + 1];
			for (int i = 0; i <= steps; i++)
				points[i] = new RorRoutePoint(RoostPolar(radius, Mathf.Lerp(fromDegrees, toDegrees, i / (float)steps)), height);
			return points;
		}

		private static RorRoutePoint[] RoostLine(float fromRadius, float fromHeight, float toRadius, float toHeight, float degrees) => new[]
		{
			new RorRoutePoint(RoostPolar(fromRadius, degrees), fromHeight),
			new RorRoutePoint(RoostPolar(toRadius, degrees), toHeight),
		};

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
			// 좁은 길 구조 (사용자 승인 2026-12-05, 길 좁게). 가운데 광장, 그 둘레 낮은 길 고리, 바깥 절벽 위 높은 길 둘, 비탈 넷으로 이음
			// 길 밖은 MassHeight 로 솟아 절벽. 낮은 바닥 0, 높은 길 8, 질량 14
			MassHeight = 14f,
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
				Undulation = 1.6f,
				Seed = 3,
			},
			Tiers = new[]
			{
				new RorTier { Name = "Low route", Center = ROOST_CENTER, Height = 0f },
				new RorTier { Name = "High route", Center = RoostPolar(ROOST_LEDGE_RADIUS, 90f), Height = 8f },
			},
			Routes = new[]
			{
				new RorRoute { Name = "Plaza", Width = 36f, Points = new[] { new RorRoutePoint(ROOST_CENTER, 0f) } },
				new RorRoute { Name = "Low ring", Points = RoostArc(RoostRingRadius, RoostEntryAngle, RoostEntryAngle + 360f, 0f, 12f) },
				new RorRoute { Name = "Spoke to entry", Points = RoostLine(0f, 0f, RoostRingRadius, 0f, RoostEntryAngle) },
				new RorRoute { Name = "Spoke north east", Points = RoostLine(0f, 0f, RoostRingRadius, 0f, RoostEntryAngle - 180f) },
				new RorRoute { Name = "High north", Points = RoostArc(ROOST_LEDGE_RADIUS, 15f, 165f, 8f, 10f) },
				new RorRoute { Name = "High south", Points = RoostArc(ROOST_LEDGE_RADIUS, 195f, 345f, 8f, 10f) },
				new RorRoute { Name = "Ramp north east", Ramp = true, Points = RoostLine(RoostRingRadius, 0f, ROOST_LEDGE_RADIUS, 8f, 15f) },
				new RorRoute { Name = "Ramp north west", Ramp = true, Points = RoostLine(RoostRingRadius, 0f, ROOST_LEDGE_RADIUS, 8f, 165f) },
				new RorRoute { Name = "Ramp south west", Ramp = true, Points = RoostLine(RoostRingRadius, 0f, ROOST_LEDGE_RADIUS, 8f, 195f) },
				new RorRoute { Name = "Ramp south east", Ramp = true, Points = RoostLine(RoostRingRadius, 0f, ROOST_LEDGE_RADIUS, 8f, 345f) },
				new RorRoute { Name = "Teleporter room", Width = 16f, Points = new[] { new RorRoutePoint(RoostPolar(ROOST_LEDGE_RADIUS, 120f), 8f) } },
			},
			FlatPads = new[] { new Vector3(RoostPolar(ROOST_LEDGE_RADIUS, 120f).x, RoostPolar(ROOST_LEDGE_RADIUS, 120f).y, 8f) },
			Satellites = new[]
			{
				new RorLandmass { Name = "Roost west chunk", Center = new Vector2(-146f, 40f), Radii = new Vector2(16f, 13f), Keel = 14f, Lip = 2f, Undulation = 0.8f, Seed = 11 },
				new RorLandmass { Name = "Roost east chunk", Center = new Vector2(176f, 14f), Radii = new Vector2(18f, 14f), Keel = 16f, Lip = 2f, Undulation = 0.8f, Seed = 12 },
				new RorLandmass { Name = "Roost far chunk", Center = new Vector2(112f, 170f), Radii = new Vector2(14f, 12f), Keel = 12f, Lip = 2f, Undulation = 0.8f, Seed = 13 },
			},
			SatelliteHeights = new[] { 6f, 15f, 30f },
			SpawnPoints = new[]
			{
				RoostPolar(RoostRingRadius, 270f), RoostPolar(RoostRingRadius, 330f), RoostPolar(RoostRingRadius, 40f), RoostPolar(RoostRingRadius, 110f),
				RoostPolar(RoostRingRadius, 180f), RoostPolar(8f, 0f), RoostPolar(10f, 120f), RoostPolar(10f, 240f),
				RoostPolar(ROOST_LEDGE_RADIUS, 90f), RoostPolar(ROOST_LEDGE_RADIUS, 135f), RoostPolar(ROOST_LEDGE_RADIUS, 240f), RoostPolar(ROOST_LEDGE_RADIUS, 300f),
			},
			// 상자와 성소는 가장자리, 높은 길 끝, 길 끝 쉼터에. 텔레포터는 높은 길 쉼터
			Interactables = new[]
			{
				new RorInteractableRecipe { Name = "High room teleporter", Kind = RorInteractableKind.Teleporter, Position = RoostPolar(ROOST_LEDGE_RADIUS, 120f) },
				new RorInteractableRecipe { Name = "Entry scanner", Kind = RorInteractableKind.Scanner, Position = RoostPolar(RoostRingRadius, RoostEntryAngle + 15f) },
				new RorInteractableRecipe { Name = "Ring south chest", Kind = RorInteractableKind.SmallChest, Position = RoostPolar(RoostRingRadius, 300f) },
				new RorInteractableRecipe { Name = "Ring north chest", Kind = RorInteractableKind.SmallChest, Position = RoostPolar(RoostRingRadius, 95f) },
				new RorInteractableRecipe { Name = "High south end chest", Kind = RorInteractableKind.SmallChest, Position = RoostPolar(ROOST_LEDGE_RADIUS, 330f) },
				new RorInteractableRecipe { Name = "High north end chest", Kind = RorInteractableKind.SmallChest, Position = RoostPolar(ROOST_LEDGE_RADIUS, 40f) },
				new RorInteractableRecipe { Name = "Spoke luck shrine", Kind = RorInteractableKind.LuckShrine, Position = RoostPolar(30f, RoostEntryAngle - 180f) },
				new RorInteractableRecipe { Name = "Plaza heal spring", Kind = RorInteractableKind.HealSpring, Position = RoostPolar(11f, 150f) },
				new RorInteractableRecipe { Name = "High south large chest", Kind = RorInteractableKind.LargeChest, Position = RoostPolar(ROOST_LEDGE_RADIUS, 270f) },
				new RorInteractableRecipe { Name = "High north large chest", Kind = RorInteractableKind.LargeChest, Position = RoostPolar(ROOST_LEDGE_RADIUS, 70f) },
				new RorInteractableRecipe { Name = "High north blood shrine", Kind = RorInteractableKind.BloodShrine, Position = RoostPolar(ROOST_LEDGE_RADIUS, 150f) },
				new RorInteractableRecipe { Name = "Plaza challenge", Kind = RorInteractableKind.Challenge, Position = RoostPolar(8f, 300f) },
				new RorInteractableRecipe { Name = "High south hold zone", Kind = RorInteractableKind.HoldZone, Position = RoostPolar(ROOST_LEDGE_RADIUS, 220f) },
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
				StoneColor = new Color(0.90f, 0.84f, 0.75f),
				AccentColor = new Color(0.89f, 0.34f, 0.25f),
				WoodColor = new Color(0.48f, 0.35f, 0.28f),
				PlantColor = new Color(0.61f, 0.72f, 0.35f),
				DryColor = new Color(0.82f, 0.76f, 0.38f),
				Landmarks = new[]
				{
					new RorLandmark { Name = "Plaza broken arch", Shape = RorPropShape.Arch, Position = ROOST_CENTER, Size = new Vector3(22f, 17f, 2.6f), Yaw = 60f, Damage = 0.5f, SearchRadius = 6f, Seed = 6 },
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
					new RorCoverGroup { Name = "High north rocks", Tier = 1, Center = RoostPolar(ROOST_LEDGE_RADIUS, 90f), Radius = 8f, Count = 3 },
					new RorCoverGroup { Name = "High south rocks", Tier = 1, Center = RoostPolar(ROOST_LEDGE_RADIUS, 270f), Radius = 8f, Count = 3 },
					new RorCoverGroup { Name = "High pillar stumps", Shape = RorPropShape.Pillar, Tier = 1, Center = RoostPolar(ROOST_LEDGE_RADIUS, 135f), Radius = 8f, Count = 3, WidthRange = new Vector2(1.4f, 2f) },
				},
				Clusters = new[]
				{
					new RorPropCluster { Name = "Teleporter banners", Shape = RorPropShape.Banner, Tint = RorPropTint.Wood, SecondTint = RorPropTint.Accent, Pattern = RorClusterPattern.Circle, Points = new[] { RoostPolar(ROOST_LEDGE_RADIUS, 120f) }, Radius = 5.5f, Count = 6, FaceAlong = true, HeightRange = new Vector2(5f, 5.5f), WidthRange = new Vector2(1.5f, 1.7f), MaxSlope = 0.6f, MaxRelief = 2f },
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
