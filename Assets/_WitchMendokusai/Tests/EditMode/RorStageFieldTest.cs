using System;
using NUnit.Framework;
using UnityEngine;
using WitchMendokusai.EditorTools;

namespace WitchMendokusai.Tests
{
	// 스테이지 설계도의 높이 함수 계약. 장면 없이 순수 계산
	public class RorStageFieldTest
	{
		private const float ENTRY_TOLERANCE = 0.0001f;
		private const float TIER_TOLERANCE = 1.5f;
		private const float RAMP_MAX_DEGREES = 24f;
		private const float RAMP_SAMPLE_STEP = 0.5f;
		private const float ENTRY_FLAT_TOLERANCE = 0.05f;
		private const float RIM_MARGIN = 2f;
		private const int RIM_ANGLES = 120;
		private const int ENTRY_ANGLES = 24;

		private static readonly string[] ALL_STAGES = { "Roost", "Meadow", "Canyon" };
		private static readonly string[] GRID_STAGES = { "Meadow", "Canyon" };

		private static RorStageRecipe Recipe(string stageName) => stageName switch
		{
			"Roost" => RorStageRecipes.Roost(),
			"Meadow" => RorStageRecipesGrid.Meadow(),
			"Canyon" => RorStageRecipesGrid.Canyon(),
			_ => throw new ArgumentException("Unknown stage " + stageName),
		};

		private static float Surface(IRorStageField field, Vector2 point)
		{
			Assert.That(field.TrySurface(point, out float height, out float _), Is.True, $"{field.Recipe.StageName}: {point} 에 땅 없음");
			return height;
		}

		[Test]
		public void Entry_is_at_height_zero([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			IRorStageField field = RorStageField.Create(Recipe(stageName));
			Assert.That(Surface(field, Vector2.zero), Is.EqualTo(0f).Within(ENTRY_TOLERANCE));
		}

		[Test]
		public void Grid_entry_is_flat_within_radius([ValueSource(nameof(GRID_STAGES))] string stageName)
		{
			RorGridField field = new(Recipe(stageName));
			float radius = field.Ground.EntryFlatRadius;
			for (float distance = 1f; distance < radius; distance += 1f)
			{
				for (int i = 0; i < ENTRY_ANGLES; i++)
				{
					float angle = Mathf.PI * 2f * i / ENTRY_ANGLES;
					Vector2 point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
					Assert.That(Surface(field, point), Is.EqualTo(0f).Within(ENTRY_FLAT_TOLERANCE), $"{stageName} {point}");
				}
			}
		}

		[Test]
		public void Tier_centers_stand_at_tier_height([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			RorStageRecipe recipe = Recipe(stageName);
			IRorStageField field = RorStageField.Create(recipe);
			foreach (RorTier tier in recipe.Tiers)
				Assert.That(Surface(field, tier.Center), Is.EqualTo(tier.Height).Within(TIER_TOLERANCE), $"{stageName} {tier.Name}");
		}

		[Test]
		public void Spawn_points_lie_on_the_surface([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			RorStageRecipe recipe = Recipe(stageName);
			IRorStageField field = RorStageField.Create(recipe);
			foreach (Vector2 point in recipe.SpawnPoints)
			{
				float height = Surface(field, point);
				Assert.That(float.IsNaN(height) || float.IsInfinity(height), Is.False, $"{stageName} {point}");
				if (field is RorGridField grid)
					Assert.That(grid.RimFactor(point), Is.EqualTo(0f), $"{stageName} {point} 가 둘레 벽 위");
			}
		}

		[Test]
		public void Ramp_grade_stays_walkable([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			RorStageRecipe recipe = Recipe(stageName);
			IRorStageField field = RorStageField.Create(recipe);
			foreach (RorRamp ramp in recipe.Ramps)
			{
				float steepest = 0f;
				float previous = Surface(field, ramp.Path[0]);
				for (int j = 1; j < ramp.Path.Length; j++)
				{
					Vector2 from = ramp.Path[j - 1];
					Vector2 to = ramp.Path[j];
					int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / RAMP_SAMPLE_STEP);
					float stepLength = Vector2.Distance(from, to) / steps;
					for (int k = 1; k <= steps; k++)
					{
						float height = Surface(field, Vector2.Lerp(from, to, k / (float)steps));
						steepest = Mathf.Max(steepest, Mathf.Abs(height - previous) / stepLength);
						previous = height;
					}
				}
				float degrees = Mathf.Atan(steepest) * Mathf.Rad2Deg;
				Assert.That(degrees, Is.LessThan(RAMP_MAX_DEGREES), $"{stageName} {ramp.Name}");
			}
		}

		// 격자 끝은 같은 방향의 놀이 구역 어느 곳보다 높아 잘린 끝이 안 보임
		[Test]
		public void Grid_border_rises_above_play_area([ValueSource(nameof(GRID_STAGES))] string stageName)
		{
			RorGridField field = new(Recipe(stageName));
			RorGround ground = field.Ground;
			float half = ground.Size * 0.5f;
			for (int i = 0; i < RIM_ANGLES; i++)
			{
				float angle = Mathf.PI * 2f * i / RIM_ANGLES;
				Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
				float reach = half / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
				float highestPlay = float.NegativeInfinity;
				for (float distance = 0f; distance < reach; distance += 1f)
				{
					Vector2 point = ground.Center + direction * distance;
					if (field.RimFactor(point) <= 0f)
						highestPlay = Mathf.Max(highestPlay, field.Height(point));
				}
				Vector2 border = ground.Center + direction * reach;
				Assert.That(field.Height(border), Is.GreaterThan(highestPlay + RIM_MARGIN), $"{stageName} 각도 {i}");
			}
		}
	}
}
