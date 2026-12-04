using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WitchMendokusai.EditorTools;
using Object = UnityEngine.Object;

namespace WitchMendokusai.Tests
{
	// 스테이지 상호작용 물체 배치 계약. 땅 위, 금지 구역 밖, 텔레포터 1개, 예산 안. 장면 없이 높이 함수로
	public class RorInteractablesTest
	{
		private const float HEIGHT_TOLERANCE = 0.0001f;
		private const float TELEPORTER_MIN_DISTANCE = 50f;
		private const string ASSET_FOLDER = "Assets/_WitchMendokusai/Domain/Dungeon/MapObject/Resources/MapObjects/";

		private static readonly string[] ALL_STAGES = { "Roost", "Meadow", "Canyon" };

		private static RorStageRecipe Recipe(string stageName) => stageName switch
		{
			"Roost" => RorStageRecipes.Roost(),
			"Meadow" => RorStageRecipesGrid.Meadow(),
			"Canyon" => RorStageRecipesGrid.Canyon(),
			_ => throw new ArgumentException("Unknown stage " + stageName),
		};

		private static List<RorInteractableSpot> Resolve(string stageName, out IRorStageField field)
		{
			field = RorStageField.Create(Recipe(stageName));
			return RorInteractables.Resolve(field, field.Recipe);
		}

		private static Vector2 Flat(Vector3 position) => new(position.x, position.z);

		[Test]
		public void Spots_stand_on_walkable_ground([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorInteractableSpot> spots = Resolve(stageName, out IRorStageField field);
			foreach (RorInteractableSpot spot in spots)
			{
				Vector2 point = Flat(spot.Position);
				Assert.That(RorInteractables.IsWalkable(field, point, out float height), Is.True, $"{stageName} {spot.Name} {point} 밟는 땅 아님");
				Assert.That(spot.Position.y, Is.EqualTo(height).Within(HEIGHT_TOLERANCE), $"{stageName} {spot.Name} 높이가 땅과 다름");
				Assert.That(field.Slope(point, 1f), Is.LessThanOrEqualTo(RorInteractables.MAX_SLOPE), $"{stageName} {spot.Name} 기울기");
				Assert.That(spot.Shift, Is.LessThanOrEqualTo(RorInteractables.SNAP_RADIUS), $"{stageName} {spot.Name} 설계도 자리에서 너무 멂");
			}
		}

		[Test]
		public void Spots_avoid_entry_spawn_points_and_ramps([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorInteractableSpot> spots = Resolve(stageName, out IRorStageField field);
			foreach (RorInteractableSpot spot in spots)
			{
				Vector2 point = Flat(spot.Position);
				Assert.That(point.magnitude, Is.GreaterThanOrEqualTo(RorInteractables.ENTRY_CLEAR_RADIUS), $"{stageName} {spot.Name} 진입 자리 안");
				foreach (Vector2 spawn in field.Recipe.SpawnPoints)
					Assert.That(Vector2.Distance(point, spawn), Is.GreaterThanOrEqualTo(RorInteractables.SPAWN_CLEARANCE), $"{stageName} {spot.Name} 생성 자리 {spawn} 와 겹침");
				Assert.That(field.RampWeight(point, out float _, out float _), Is.LessThanOrEqualTo(RorInteractables.RAMP_MAX_WEIGHT), $"{stageName} {spot.Name} 경사로 위");
			}
			for (int i = 0; i < spots.Count; i++)
			{
				for (int j = i + 1; j < spots.Count; j++)
					Assert.That(Vector2.Distance(Flat(spots[i].Position), Flat(spots[j].Position)), Is.GreaterThanOrEqualTo(RorInteractables.SPACING), $"{stageName} {spots[i].Name} 와 {spots[j].Name} 붙음");
			}
		}

		[Test]
		public void One_teleporter_on_top_tier_and_count_in_budget([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorInteractableSpot> spots = Resolve(stageName, out IRorStageField field);
			List<RorInteractableSpot> teleporters = spots.FindAll(spot => spot.Kind == RorInteractableKind.Teleporter);
			Assert.That(teleporters.Count, Is.EqualTo(1), $"{stageName} 텔레포터 수");
			float top = RorInteractables.TopTierHeight(field.Recipe);
			Assert.That(teleporters[0].Position.y, Is.EqualTo(top).Within(RorInteractables.TIER_TOLERANCE), $"{stageName} 텔레포터가 가장 위 단 아님");
			Assert.That(Flat(teleporters[0].Position).magnitude, Is.GreaterThanOrEqualTo(TELEPORTER_MIN_DISTANCE), $"{stageName} 텔레포터가 진입 가까이");
			int others = spots.Count - teleporters.Count;
			Assert.That(others, Is.InRange(RorInteractables.MIN_COUNT, RorInteractables.MAX_COUNT), $"{stageName} 상자와 성소 수");
		}

		[Test]
		public void Spots_spread_over_every_height_band([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			List<RorInteractableSpot> spots = Resolve(stageName, out IRorStageField field);
			float top = RorInteractables.TopTierHeight(field.Recipe);
			int low = 0;
			int middle = 0;
			int high = 0;
			foreach (RorInteractableSpot spot in spots)
			{
				if (spot.Kind == RorInteractableKind.Teleporter)
					continue;
				if (spot.Position.y < top / 3f)
					low++;
				else if (spot.Position.y < top * 2f / 3f)
					middle++;
				else
					high++;
			}
			Assert.That(low, Is.GreaterThan(0), $"{stageName} 아래 단 없음");
			Assert.That(middle, Is.GreaterThan(0), $"{stageName} 중간 단 없음");
			Assert.That(high, Is.GreaterThan(0), $"{stageName} 위 단 없음");
		}

		[Test]
		public void Every_kind_maps_to_existing_map_object_asset()
		{
			foreach (RorInteractableKind kind in Enum.GetValues(typeof(RorInteractableKind)))
			{
				string path = ASSET_FOLDER + RorInteractables.AssetName(kind) + ".asset";
				Assert.That(AssetDatabase.LoadAssetAtPath<MapObjectData>(path), Is.Not.Null, $"{kind} 자산 {path} 없음");
			}
		}

		[Test]
		public void Place_adds_one_anchor_per_spot_under_root([ValueSource(nameof(ALL_STAGES))] string stageName)
		{
			IRorStageField field = RorStageField.Create(Recipe(stageName));
			GameObject root = new("Stage_" + stageName);
			try
			{
				RorInteractables.Place(root.transform, field, field.Recipe);
				Transform parent = root.transform.Find(RorInteractables.ROOT_NAME);
				Assert.That(parent, Is.Not.Null);
				Assert.That(parent.childCount, Is.EqualTo(field.Recipe.Interactables.Length));
				int teleporters = 0;
				foreach (Transform anchor in parent)
				{
					if (anchor.name == RorInteractables.AssetName(RorInteractableKind.Teleporter))
						teleporters++;
				}
				Assert.That(teleporters, Is.EqualTo(1));
			}
			finally
			{
				Object.DestroyImmediate(root);
			}
		}
	}
}
