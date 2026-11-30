using System;
using System.Collections.Generic;
using UnityEngine;
using static WitchMendokusai.SOHelper;
using static WitchMendokusai.GameDefine;
using VContainer;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	// TASK-WM-120 γ — static class → 주입 서비스. ObjectPoolManager(DI 매니저)
	// 의 static `.Instance` reach 제거 = Composition Root graph-derived. POCO
	// 서비스로 RootLifetimeScope 등록(EffectRunner 패턴), DI-거주 caller 4종이
	// [Inject]. ResourceManager 는 :ScriptableObject = SO 데이터 컨테이너
	// (SOManager/RegisterInstance 카테고리, γ 대상 매니저 아님) → SO 패턴 유지.
	public class GameLogic
	{
		private readonly ObjectPoolManager objectPoolManager;
		private readonly ResourceManager resourceManager;
		private readonly List<ExpObject> activeExpGems = new();

		[Inject]
		public GameLogic(ObjectPoolManager objectPoolManager, ResourceManager resourceManager)
		{
			this.objectPoolManager = objectPoolManager;
			this.resourceManager = resourceManager;
		}

		public static Vector3 GetRandomSpawnPosOffset(Vector3 position, float offset = LOOT_ITEM_SPAWN_POS_OFFSET_XZ)
		{
			Vector3 randomOffset = new(Random.Range(-offset, offset), LOOT_ITEM_SPAWN_POS_OFFSET_Y, Random.Range(-offset, offset));
			return position + randomOffset;
		}

		// 상한에 닿아 기존 보석에 합쳤으면 null
		public ExpObject SpawnExpOrb(Vector3 position, int rewardMultiplier = 1)
		{
			int value = resourceManager.EXPPrefab.GetComponent<ExpObject>().BaseAmount * Mathf.Max(1, rewardMultiplier);
			return SpawnExpValue(position, value);
		}

		private ExpObject SpawnExpValue(Vector3 position, int value)
		{
			SurvivalFeelConfig config = resourceManager.SurvivalFeel;
			if (activeExpGems.Count >= config.ExpGemCap)
			{
				activeExpGems[0].AddValue(value, config);
				return null;
			}
			Vector3 drop = GetRandomSpawnPosOffset(position);
			LayeredDungeonTerrain terrain = LayeredDungeonTerrain.Active;
			if (terrain != null)
			{
				if (SpawnSites.TryNearBody(drop, position, out SpawnSite site) && Mathf.Abs(site.Ground.y - position.y) <= terrain.LootFloorTolerance)
					drop = site.Ground + Vector3.up * LOOT_ITEM_SPAWN_POS_OFFSET_Y;
				else
					drop = position + Vector3.up * LOOT_ITEM_SPAWN_POS_OFFSET_Y;
			}
			GameObject exp = objectPoolManager.Spawn(resourceManager.EXPPrefab, drop);
			ExpObject expObject = exp.GetComponent<ExpObject>();
			expObject.SetValue(value, config, activeExpGems);
			exp.SetActive(true);
			return expObject;
		}

		public void SpawnEliteReward(EliteProfile profile, Vector3 position, bool guaranteedChest)
		{
			if (profile.ExpValue > 0)
				SpawnExpValue(position, profile.ExpValue);
			if (profile.DropHeal)
				objectPoolManager.Spawn(resourceManager.HealObjectPrefab.gameObject, GetRandomSpawnPosOffset(position)).SetActive(true);
			if (profile.DropMagnet)
				objectPoolManager.Spawn(resourceManager.MagnetObjectPrefab.gameObject, GetRandomSpawnPosOffset(position)).SetActive(true);
			TrySpawnEliteChest(position, guaranteedChest);
		}

		private void TrySpawnEliteChest(Vector3 position, bool guaranteedChest)
		{
			SurvivalRunRules rules = resourceManager.SurvivalRunRules;
			if (RunChoiceRules.DropsEliteChest(guaranteedChest, Random.value, rules.EliteChestChance) == false)
				return;
			SpawnChest(position);
		}

		// 바닥 상자 하나. 정예 처치와 맵 오브젝트 상자 효과
		public void SpawnChest(Vector3 position)
		{
			SurvivalRunRules rules = resourceManager.SurvivalRunRules;
			if (rules.ChestPrefab == null)
			{
				Debug.LogWarning($"{nameof(SurvivalRunRules.ChestPrefab)} 미연결, 처치 자리에서 바로 개봉");
				EventBusBridge.Publish(new ChestPickedUpEvent { Position = position });
				return;
			}
			// 부른 자리 (플레이어 몸, 쓰러진 몸) 와 같은 층의 바닥에서 전리품 들림만큼. 점프 중 공중에 안 뜸. 설 곳이 없으면 그 자리 그대로
			Vector3 chestPosition = GetRandomSpawnPosOffset(position);
			if (SpawnSites.TryNearBody(chestPosition, position, out SpawnSite site))
				chestPosition = site.Position + Vector3.up * LOOT_ITEM_SPAWN_POS_OFFSET_Y;
			objectPoolManager.Spawn(rules.ChestPrefab.gameObject, chestPosition).SetActive(true);
		}

		public void SpawnLootItem(List<DataSOWithPercentage> lootTable, Vector3 position)
		{
			Probability<ItemData> probability = new(shouldFill100Percent: true);
			foreach (DataSOWithPercentage item in lootTable)
			{
				if (item.DataSO == null)
				{
					Debug.LogError("DataSO is null");
					continue;
				}
				probability.Add(item.DataSO as ItemData, item.Percentage);
			}

			ItemData dropItem = probability.Get();

			if (dropItem == default)
			{
				return;
			}

			SpawnItem(dropItem, position);
		}

		/// <summary>바닥에 아이템 하나. 처치 드롭 표 밖에서 따로 굴린 것 (봉인된 두루마리) 도 같은 모습으로 떨어짐</summary>
		public void SpawnItem(ItemData dropItem, Vector3 position)
		{
			GameObject lootItem = objectPoolManager.Spawn(
				resourceManager.LootItemPrefab,
				GetRandomSpawnPosOffset(position)
			);
			lootItem.SetActive(true);
			lootItem.GetComponent<ItemObject>().Init(dropItem);
		}

		// 처치 바닥 아이템. 회복과 자석은 부서지는 물건 표 전용이라 여기 없음 (mc10)
		public void SpawnGameItem(Vector3 position)
		{
			SurvivalRunRules rules = resourceManager.SurvivalRunRules;
			if (rules.KillDropFreezeAndClear == false)
				return;
			Probability<GameItemObject> gameItemProbability = new(shouldFill100Percent: true);
			float luckMultiplier = rules.FloorItemLuckMultiplier(UpgradeData.Luck);
			if (resourceManager.FreezeObjectPrefab != null)
				gameItemProbability.Add(resourceManager.FreezeObjectPrefab, rules.FreezeDropPercent * luckMultiplier);
			if (resourceManager.ClearScreenObjectPrefab != null)
				gameItemProbability.Add(resourceManager.ClearScreenObjectPrefab, rules.ClearDropPercent * luckMultiplier);

			GameItemObject gameItem = gameItemProbability.Get();

			if (gameItem == null)
			{
				return;
			}

			GameObject gameItemObject = objectPoolManager.Spawn(
				gameItem.gameObject,
				GetRandomSpawnPosOffset(position)
			);
			gameItemObject.SetActive(true);
		}
	}
}
