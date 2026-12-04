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
			WallLight = new Color(0.85f, 0.82f, 0.75f),
			WallDark = new Color(0.61f, 0.59f, 0.52f),
			GrassLight = new Color(0.55f, 0.80f, 0.36f),
			GrassDark = new Color(0.31f, 0.60f, 0.29f),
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
				new Vector2(16f, 82f), new Vector2(30f, 86f), new Vector2(4f, 88f), new Vector2(28f, 76f),
			},
			Ground = new RorGround
			{
				Center = new Vector2(8f, 36f),
				PlayRadii = new Vector2(70f, 58f),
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
			WallLight = new Color(0.91f, 0.72f, 0.48f),
			WallDark = new Color(0.56f, 0.35f, 0.23f),
			GrassLight = new Color(0.78f, 0.71f, 0.38f),
			GrassDark = new Color(0.55f, 0.47f, 0.25f),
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
				new Vector2(-14f, -8f), new Vector2(12f, 8f), new Vector2(-8f, 26f), new Vector2(6f, 50f),
				new Vector2(40f, 30f), new Vector2(30f, 20f), new Vector2(-38f, 40f), new Vector2(-46f, 34f),
				new Vector2(0f, 84f), new Vector2(-14f, 88f), new Vector2(58f, 64f), new Vector2(10f, 92f),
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
		};

		[MenuItem("WM/Dungeon/Bake Meadow Stage")]
		public static void BakeMeadow() => RorStageBaker.Bake(Meadow());

		[MenuItem("WM/Dungeon/Bake Canyon Stage")]
		public static void BakeCanyon() => RorStageBaker.Bake(Canyon());
	}
}
