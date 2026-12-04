using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WitchMendokusai.EditorTools;
using Object = UnityEngine.Object;

namespace WitchMendokusai.Tests
{
	// 소품 배치와 절차 메시 계약. 장면과 자산 없이 순수 계산
	public class RorPropLayoutTest
	{
		private const int MIN_LANDMARKS = 6;
		private const int MIN_COVER_PER_TIER = 2;
		private const float MIN_COVER_HEIGHT = 1.5f;
		private const float MAX_COVER_HEIGHT = 3f;
		private const float HEIGHT_TOLERANCE = 0.001f;
		private const float CLEAR_TOLERANCE = 0.001f;
		private const float SIZE_TOLERANCE = 0.01f;
		private const int RIM_SAMPLES = 12;
		private const float MIN_BURY = 0.15f;

		private static readonly string[] ALL_STAGES = { "Roost", "Meadow", "Canyon" };
		private static readonly RorPropShape[] ALL_SHAPES = (RorPropShape[])Enum.GetValues(typeof(RorPropShape));

		private static RorStageRecipe Recipe(string stageName) => stageName switch
		{
			"Roost" => RorStageRecipes.Roost(),
			"Meadow" => RorStageRecipesGrid.Meadow(),
			"Canyon" => RorStageRecipesGrid.Canyon(),
			_ => throw new ArgumentException("Unknown stage " + stageName),
		};

		private static List<RorPropPlacement> Layout(string stageName, out IRorStageField field)
		{
			field = RorStageField.Create(Recipe(stageName));
			return RorPropLayout.Layout(field);
		}

		[Test]
		public void Layout_is_deterministic([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorPropPlacement> first = Layout(stageName, out IRorStageField _);
			List<RorPropPlacement> second = Layout(stageName, out IRorStageField _);
			Assert.That(second.Count, Is.EqualTo(first.Count));
			for (int i = 0; i < first.Count; i++)
			{
				Assert.That(second[i].MeshName, Is.EqualTo(first[i].MeshName), $"{stageName} {i}");
				Assert.That(second[i].Position, Is.EqualTo(first[i].Position), $"{stageName} {first[i].Name}");
				Assert.That(second[i].Scale, Is.EqualTo(first[i].Scale), $"{stageName} {first[i].Name}");
				Assert.That(second[i].Rotation, Is.EqualTo(first[i].Rotation), $"{stageName} {first[i].Name}");
			}
		}

		[Test]
		public void Stage_has_six_landmarks_and_stays_under_budget([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorPropPlacement> placements = Layout(stageName, out IRorStageField field);
			int landmarks = placements.FindAll(placement => placement.Role == RorPropRole.Landmark).Count;
			Assert.That(landmarks, Is.GreaterThanOrEqualTo(MIN_LANDMARKS), stageName);
			Assert.That(landmarks, Is.EqualTo(field.Recipe.Props.Landmarks.Length), stageName);
			Assert.That(placements.Count, Is.LessThanOrEqualTo(field.Recipe.Props.MaxObjects), stageName);
			TestContext.WriteLine($"{stageName}: 소품 {placements.Count} 개 (랜드마크 {landmarks})");
		}

		[Test]
		public void Every_tier_has_cover([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorPropPlacement> placements = Layout(stageName, out IRorStageField field);
			RorStageRecipe recipe = field.Recipe;
			for (int i = 0; i < recipe.Tiers.Length; i++)
			{
				RorTier tier = recipe.Tiers[i];
				int count = placements.FindAll(placement => placement.Role == RorPropRole.Cover
					&& Mathf.Abs(placement.GroundHeight - tier.Height) <= recipe.Props.TierTolerance).Count;
				TestContext.WriteLine($"{stageName} {tier.Name}: 엄폐물 {count}");
				Assert.That(count, Is.GreaterThanOrEqualTo(MIN_COVER_PER_TIER), $"{stageName} {tier.Name}");
			}
		}

		[Test]
		public void Cover_stands_on_the_surface_at_cover_height([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorPropPlacement> placements = Layout(stageName, out IRorStageField field);
			foreach (RorPropPlacement placement in placements)
			{
				if (placement.Role != RorPropRole.Cover)
					continue;
				Vector2 point = new(placement.Position.x, placement.Position.z);
				Assert.That(field.TrySurface(point, out float surface, out float _), Is.True, $"{stageName} {placement.Name}");
				Assert.That(placement.GroundHeight, Is.EqualTo(surface).Within(HEIGHT_TOLERANCE), $"{stageName} {placement.Name}");
				Assert.That(placement.Position.y, Is.LessThan(surface), $"{stageName} {placement.Name} 밑이 떠 있음");
				float visible = placement.Position.y + placement.Scale.y - surface;
				Assert.That(visible, Is.EqualTo(placement.VisibleHeight).Within(HEIGHT_TOLERANCE), $"{stageName} {placement.Name}");
				Assert.That(visible, Is.InRange(MIN_COVER_HEIGHT, MAX_COVER_HEIGHT), $"{stageName} {placement.Name}");
				Assert.That(placement.Collide, Is.True, $"{stageName} {placement.Name}");
			}
		}

		[Test]
		public void Grounded_props_do_not_float([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorPropPlacement> placements = Layout(stageName, out IRorStageField field);
			foreach (RorPropPlacement placement in placements)
			{
				if (placement.Floating)
					continue;
				foreach (RorFootprint footprint in placement.Footprints)
				{
					Assert.That(field.TrySurface(footprint.Center, out float surface, out float _), Is.True, $"{stageName} {placement.Name}");
					Assert.That(placement.Position.y, Is.LessThanOrEqualTo(surface), $"{stageName} {placement.Name} 발 {footprint.Center}");
				}
			}
		}

		// 밑동이 기울어진 땅에서 떠 보이지 않게, 발자국 테두리의 가장 낮은 땅보다 더 묻힘
		[Test]
		public void Grounded_props_bury_below_their_lowest_rim([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorPropPlacement> placements = Layout(stageName, out IRorStageField field);
			foreach (RorPropPlacement placement in placements)
			{
				if (placement.Floating)
					continue;
				foreach (RorFootprint footprint in placement.Footprints)
				{
					for (int i = 0; i < RIM_SAMPLES; i++)
					{
						float angle = Mathf.PI * 2f * i / RIM_SAMPLES;
						Vector2 rim = footprint.Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * footprint.Radius;
						Assert.That(field.TrySurface(rim, out float surface, out float _), Is.True, $"{stageName} {placement.Name} 테두리 {rim}");
						Assert.That(placement.Position.y, Is.LessThanOrEqualTo(surface - MIN_BURY), $"{stageName} {placement.Name} 테두리 {rim}");
					}
				}
			}
		}

		// 뜬 고리, 뜬 바위는 뜬 섬 스테이지의 설정. 바닥 격자 스테이지에는 없음
		[Test]
		public void Floating_props_only_on_floating_stages([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorPropPlacement> placements = Layout(stageName, out IRorStageField field);
			if (field.Recipe.Kind == RorStageKind.Floating)
				return;
			foreach (RorPropPlacement placement in placements)
				Assert.That(placement.Floating, Is.False, $"{stageName} {placement.Name}");
		}

		[Test]
		public void Entry_spawn_and_interactables_stay_clear([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorPropPlacement> placements = Layout(stageName, out IRorStageField field);
			RorStageRecipe recipe = field.Recipe;
			RorPropRecipe props = recipe.Props;
			foreach (RorPropPlacement placement in placements)
			{
				if (placement.Floating)
					continue;
				foreach (RorFootprint footprint in placement.Footprints)
				{
					Assert.That(footprint.Center.magnitude, Is.GreaterThanOrEqualTo(props.EntryClearRadius + footprint.Radius - CLEAR_TOLERANCE), $"{stageName} {placement.Name}");
					foreach (Vector2 spawn in recipe.SpawnPoints)
						Assert.That(Vector2.Distance(spawn, footprint.Center), Is.GreaterThanOrEqualTo(props.SpawnClearRadius + footprint.Radius - CLEAR_TOLERANCE), $"{stageName} {placement.Name} 생성 자리 {spawn}");
					foreach (RorInteractableRecipe interactable in recipe.Interactables)
						Assert.That(Vector2.Distance(interactable.Position, footprint.Center), Is.GreaterThanOrEqualTo(props.InteractableClearRadius + footprint.Radius - CLEAR_TOLERANCE), $"{stageName} {placement.Name} {interactable.Name}");
				}
			}
		}

		[Test]
		public void Prop_mesh_fits_size_and_faces_outward([ValueSource(nameof(ALL_SHAPES))] RorPropShape shape)
		{
			Vector3 size = new(4f, 6f, 3f);
			Mesh mesh = RorPropMeshes.Build(shape, 7, size, 0.3f, "test " + shape);
			try
			{
				Assert.That(mesh.vertexCount, Is.GreaterThan(0));
				Bounds bounds = mesh.bounds;
				Assert.That(bounds.min.y, Is.EqualTo(0f).Within(SIZE_TOLERANCE), shape.ToString());
				Assert.That(bounds.size.y, Is.EqualTo(size.y).Within(SIZE_TOLERANCE), shape.ToString());
				if (shape == RorPropShape.GrassTuft)
					return;

				Vector3[] vertices = mesh.vertices;
				float outward = 0f;
				for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
				{
					int[] triangles = mesh.GetTriangles(submesh);
					for (int k = 0; k < triangles.Length; k += 3)
					{
						Vector3 first = vertices[triangles[k]];
						Vector3 second = vertices[triangles[k + 1]];
						Vector3 third = vertices[triangles[k + 2]];
						Vector3 centroid = (first + second + third) / 3f;
						outward += Vector3.Dot(Vector3.Cross(second - first, third - first), centroid - bounds.center);
					}
				}
				Assert.That(outward, Is.GreaterThan(0f), $"{shape} 면이 안쪽을 봄");
			}
			finally
			{
				Object.DestroyImmediate(mesh);
			}
		}
	}
}
