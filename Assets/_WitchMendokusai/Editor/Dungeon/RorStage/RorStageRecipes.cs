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
			// 구름바다 위 짙은 노을. 해는 북북동 낮게 (고도 14도) 앞에서 역광. 팔레트 정본 설계 문서 스테이지 1
			Atmosphere = new RorAtmosphereRecipe
			{
				ZenithColor = new Color32(0x6F, 0x86, 0xC9, 0xFF),
				HorizonColor = new Color32(0xFF, 0xB2, 0x7A, 0xFF),
				SunDiscColor = new Color32(0xFF, 0xE4, 0xB8, 0xFF),
				SunSize = 0.07f,
				SunSoftness = 0.1f,
				HorizonExponent = 3.2f,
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
				CloudSea = new RorCloudSea
				{
					Enabled = true,
					Height = -30f,
					Size = 3000f,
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
		};

		[MenuItem("WM/Dungeon/Bake Roost Stage")]
		public static void BakeRoost() => RorStageBaker.Bake(Roost());
	}
}
