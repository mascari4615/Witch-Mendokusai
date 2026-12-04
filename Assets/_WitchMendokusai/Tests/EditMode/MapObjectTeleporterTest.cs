using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WitchMendokusai.Tests
{
	// 텔레포터 (MO_Teleporter, SpawnBoss 효과, MOB_Teleporter 예산). 정본 memo wm/design/map-objects-20261119
	public class MapObjectTeleporterTest
	{
		private const string TELEPORTER_PATH = "Assets/_WitchMendokusai/Domain/Dungeon/MapObject/Resources/MapObjects/MO_Teleporter.asset";
		private const string HOLD_ZONE_PATH = "Assets/_WitchMendokusai/Domain/Dungeon/MapObject/Resources/MapObjects/MO_HoldZone.asset";
		private const string TELEPORTER_BUDGET_PATH = "Assets/_WitchMendokusai/Domain/Dungeon/MapObject/MOB_Teleporter.asset";
		private const string SLIME_FOREST_BUDGET_PATH = "Assets/_WitchMendokusai/Domain/Dungeon/MapObject/MOB_SlimeForest.asset";
		private const string NORMAL_MONSTER_PATH = "Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/Dummy/MOB_11_Dummy.asset";
		private const float STEP_SECONDS = 0.5f;
		private readonly List<Object> created = new();

		private sealed class FakeSiteHost : IMapObjectHost
		{
			public bool TryActivate(MapObjectSite site) => true;
			public bool CanAfford(MapObjectSite site) => true;
			public string DescribeCost(MapObjectSite site) => string.Empty;
			public int PromptStamp(MapObjectSite site) => 0;
		}

		private sealed class FakeBossHost : IMapObjectBossHost
		{
			public readonly List<Monster> SpawnedBosses = new();
			public readonly List<Vector3> SpawnPositions = new();
			public readonly List<Vector3> Chests = new();
			public Action<Vector3> OnKilled;

			public void SpawnBoss(Monster boss, Vector3 position, Action<Vector3> onKilled)
			{
				SpawnedBosses.Add(boss);
				SpawnPositions.Add(position);
				OnKilled = onKilled;
			}

			public void SpawnChest(Vector3 position) => Chests.Add(position);
		}

		[TearDown]
		public void TearDown()
		{
			foreach (Object instance in created)
				Object.DestroyImmediate(instance);
			created.Clear();
		}

		private static MapObjectData LoadTeleporter() => AssetDatabase.LoadAssetAtPath<MapObjectData>(TELEPORTER_PATH);

		private static MapObjectEffect BossEffectOf(MapObjectData data) => data.Effects.Single(effect => effect.Type == MapObjectEffectType.SpawnBoss);

		private MapObjectSite MakeHoldingSite(MapObjectData data)
		{
			GameObject owner = new("TeleporterSite");
			created.Add(owner);
			MapObjectSite site = owner.AddComponent<MapObjectSite>();
			site.Init(data, new FakeSiteHost(), data.MarkerRadius);
			site.OnInteract();
			Assert.IsTrue(site.IsHolding, "상호작용으로 머무름 시작");
			return site;
		}

		private static string Signature(IEnumerable<MapObjectPlan> plans) => string.Join(",", plans.Select(plan => $"{plan.Data.name}@{plan.SpawnTime:0.###}"));

		[Test]
		public void Effect_enum_values_are_unchanged()
		{
			// 자산 직렬화 값. 기존 값을 바꾸면 효과가 다른 종류로 읽힘
			Assert.AreEqual(0, (int)MapObjectEffectType.SpawnElite);
			Assert.AreEqual(1, (int)MapObjectEffectType.SpawnChest);
			Assert.AreEqual(2, (int)MapObjectEffectType.Heal);
			Assert.AreEqual(3, (int)MapObjectEffectType.RevealMapObjects);
			Assert.AreEqual(4, (int)MapObjectEffectType.Rescue);
			Assert.AreEqual(5, (int)MapObjectEffectType.SpawnBoss);
			Assert.IsTrue(MapObjectRules.IsEffectSupported(MapObjectEffectType.SpawnBoss));
		}

		[Test]
		public void Teleporter_is_a_wider_longer_hold_with_a_boss_completion()
		{
			MapObjectData teleporter = LoadTeleporter();
			MapObjectData holdZone = AssetDatabase.LoadAssetAtPath<MapObjectData>(HOLD_ZONE_PATH);

			Assert.IsTrue(teleporter.HasHold);
			Assert.Greater(teleporter.MarkerRadius, holdZone.MarkerRadius);
			Assert.Greater(teleporter.HoldSeconds, holdZone.HoldSeconds);
			MapObjectEffect boss = BossEffectOf(teleporter);
			Assert.AreEqual(MapObjectEffectTiming.OnHoldComplete, boss.Timing);
			Assert.IsNotNull(boss.Monster);
			Assert.AreEqual(MonsterType.Boss, boss.Monster.Type);
		}

		[Test]
		public void Teleporter_completes_only_after_full_charge_inside_radius()
		{
			MapObjectData teleporter = LoadTeleporter();
			MapObjectSite site = MakeHoldingSite(teleporter);
			Vector3 inside = new(teleporter.MarkerRadius * 0.9f, 0f, 0f);
			Vector3 outside = new(teleporter.MarkerRadius * 1.1f, 0f, 0f);
			int fullSteps = Mathf.RoundToInt(teleporter.HoldSeconds / STEP_SECONDS);
			Assert.AreEqual(teleporter.HoldSeconds, fullSteps * STEP_SECONDS, 0.0001f, "시험 틱이 충전 시간을 나눔");

			for (int i = 0; i < fullSteps - 1; i++)
				Assert.AreEqual(MapObjectHoldResult.Running, site.TickHold(STEP_SECONDS, inside), $"{i}번째 틱");
			// 원 밖에서는 아무리 오래 있어도 완료 안 됨
			for (int i = 0; i < fullSteps * 2; i++)
				Assert.AreEqual(MapObjectHoldResult.Running, site.TickHold(STEP_SECONDS, outside), $"밖 {i}번째 틱");
			Assert.Less(site.HoldProgress, teleporter.HoldSeconds);

			// 텔레포터는 밖에서 멈춤 (감소는 아래 규칙 시험). 남은 한 틱으로 완료
			Assert.AreEqual(MapObjectHoldOutside.Pause, teleporter.HoldOutside);
			Assert.AreEqual(MapObjectHoldResult.Completed, site.TickHold(STEP_SECONDS, inside), "마지막 한 틱으로 충전 완료");
			Assert.AreEqual(teleporter.HoldSeconds, site.HoldProgress, 0.0001f);
		}

		[Test]
		public void Teleporter_outside_progress_follows_hold_rule()
		{
			MapObjectData teleporter = LoadTeleporter();
			MapObjectSite site = MakeHoldingSite(teleporter);
			Vector3 inside = Vector3.zero;
			Vector3 outside = new(teleporter.MarkerRadius * 2f, 0f, 0f);
			for (int i = 0; i < 20; i++)
				site.TickHold(STEP_SECONDS, inside);
			float before = site.HoldProgress;
			Assert.AreEqual(20 * STEP_SECONDS, before, 0.0001f);

			site.TickHold(1f, outside);

			float expected = teleporter.HoldOutside == MapObjectHoldOutside.Pause ? before : Mathf.Max(0f, before - teleporter.HoldDecayPerSecond);
			Assert.AreEqual(expected, site.HoldProgress, 0.0001f, $"밖 규칙 {teleporter.HoldOutside}");
			// 순수 함수 StepHold 대조, 멈춤과 감소
			float paused = before;
			float decayed = before;
			float age = 0f;
			MapObjectRules.StepHold(ref paused, ref age, 1f, false, teleporter.HoldSeconds, MapObjectHoldOutside.Pause, teleporter.HoldDecayPerSecond, teleporter.HoldTimeLimit);
			MapObjectRules.StepHold(ref decayed, ref age, 1f, false, teleporter.HoldSeconds, MapObjectHoldOutside.Decay, teleporter.HoldDecayPerSecond, teleporter.HoldTimeLimit);
			Assert.AreEqual(before, paused, 0.0001f);
			Assert.AreEqual(Mathf.Max(0f, before - teleporter.HoldDecayPerSecond), decayed, 0.0001f);
		}

		[Test]
		public void Spawn_boss_invokes_boss_path_exactly_once_and_chest_on_kill()
		{
			MapObjectEffect effect = BossEffectOf(LoadTeleporter());
			FakeBossHost host = new();
			Vector3 sitePosition = new(3f, 0f, 4f);

			MapObjectBossEffect.Apply(effect, sitePosition, host);

			Assert.AreEqual(1, host.SpawnedBosses.Count, "보스 하나");
			Assert.AreSame(effect.Monster, host.SpawnedBosses[0]);
			Assert.AreEqual(sitePosition, host.SpawnPositions[0]);
			Assert.IsEmpty(host.Chests, "처치 전 상자 없음");

			Vector3 killedPosition = new(10f, 0f, -2f);
			host.OnKilled(killedPosition);

			Assert.AreEqual(effect.Count, host.Chests.Count);
			Assert.IsTrue(host.Chests.All(chest => chest == killedPosition), "쓰러진 자리에 상자");
			Assert.AreEqual(1, host.SpawnedBosses.Count, "처치가 보스를 다시 부르지 않음");
		}

		[Test]
		public void Spawn_boss_rejects_other_effect_kinds()
		{
			MapObjectEffect chest = new(MapObjectEffectType.SpawnChest, null, true, 1);
			Assert.Throws<InvalidOperationException>(() => MapObjectBossEffect.Apply(chest, Vector3.zero, new FakeBossHost()));
		}

		[Test]
		public void Validation_catches_missing_or_non_boss_reference()
		{
			MapObjectData shipped = LoadTeleporter();
			List<string> shippedErrors = new();
			shipped.Validate(shippedErrors);
			CollectionAssert.IsEmpty(shippedErrors);

			MapObjectData missing = Object.Instantiate(shipped);
			missing.name = "MissingBoss";
			created.Add(missing);
			SerializedObject serialized = new(missing);
			serialized.FindProperty("<Effects>k__BackingField").GetArrayElementAtIndex(0).FindPropertyRelative("<Monster>k__BackingField").objectReferenceValue = null;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			List<string> missingErrors = new();
			missing.Validate(missingErrors);
			Assert.IsTrue(missingErrors.Any(error => error.Contains("보스 효과에") && error.Contains(nameof(MapObjectEffect.Monster))), string.Join("\n", missingErrors));

			Monster normal = AssetDatabase.LoadAssetAtPath<Monster>(NORMAL_MONSTER_PATH);
			Assert.AreEqual(MonsterType.Normal, normal.Type);
			serialized.FindProperty("<Effects>k__BackingField").GetArrayElementAtIndex(0).FindPropertyRelative("<Monster>k__BackingField").objectReferenceValue = normal;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			List<string> normalErrors = new();
			missing.Validate(normalErrors);
			Assert.IsTrue(normalErrors.Any(error => error.Contains("보스 효과 대상")), string.Join("\n", normalErrors));
		}

		[Test]
		public void Teleporter_budget_places_one_far_teleporter_and_keeps_slime_forest_plan()
		{
			MapObjectBudget teleporterBudget = AssetDatabase.LoadAssetAtPath<MapObjectBudget>(TELEPORTER_BUDGET_PATH);
			MapObjectBudget slimeForest = AssetDatabase.LoadAssetAtPath<MapObjectBudget>(SLIME_FOREST_BUDGET_PATH);
			MapObjectData teleporter = LoadTeleporter();
			List<string> errors = new();
			teleporterBudget.Validate(errors);
			CollectionAssert.IsEmpty(errors);
			Assert.IsTrue(MapObjectPlanner.IsStartFixed(teleporter), "판 시작 필수");
			foreach (MapObjectData other in slimeForest.Candidates)
				Assert.Greater(teleporter.PlayerDistance.x, other.PlayerDistance.y, $"{other.name} 보다 멀리");

			foreach (MapObjectPacing pacing in new[] { MapObjectPacing.None, MapObjectSettings.Load().Pacing })
			{
				for (int seed = 0; seed < 40; seed++)
				{
					List<MapObjectPlan> plans = MapObjectPlanner.Plan(teleporterBudget, seed, pacing, out _);
					List<MapObjectPlan> teleporters = plans.Where(plan => plan.Data == teleporter).ToList();
					Assert.AreEqual(1, teleporters.Count, $"시드 {seed} 텔레포터 하나");
					Assert.AreEqual(0f, teleporters[0].SpawnTime, $"시드 {seed} 판 시작");
					// 텔레포터는 가격 0, 가중치 0, 굴림 소비 없음. 나머지는 슬라임숲 예산과 같은 계획
					Assert.AreEqual(Signature(MapObjectPlanner.Plan(slimeForest, seed, pacing, out _)), Signature(plans.Where(plan => plan.Data != teleporter)), $"시드 {seed}");
				}
			}
		}
	}
}
