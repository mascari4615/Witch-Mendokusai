using System;

namespace WitchMendokusai
{
	// 판 시작/종료 시 캐릭터 고유 패시브, 일일 시드 챌린지 모디파이어, 피의 제단 행운 보너스 수명 관리
	public partial class DungeonManager
	{
		private bool hasAppliedRunModifiers;
		private int appliedModDamage;
		private int appliedModAttackSpeed;
		private int appliedModCritChance;
		private int appliedModMoveSpeed;
		private float traitLuckBonus;
		private int bloodAltarUses;

		private DailyChallengeSpec? pendingDailyChallenge;
		private DailyChallengeSpec? activeDailyChallenge;
		private readonly RunRelicInventory runRelics = new();
		private CardSynergyBonuses appliedRelicBonuses;

		public float TraitLuckBonus => traitLuckBonus;
		public float BloodAltarLuckBonus => BloodAltarRules.RarityLuckBonus(bloodAltarUses);
		public RunRelicInventory RunRelics => runRelics;
		public bool IsDailyChallengeActive => activeDailyChallenge.HasValue;
		public DailyChallengeSpec? ActiveDailyChallenge => activeDailyChallenge;

		public float DailySpawnRateMultiplier => activeDailyChallenge.HasValue ? activeDailyChallenge.Value.SpawnRateMultiplier : 1f;
		public float DailyNyangMultiplier => activeDailyChallenge.HasValue ? activeDailyChallenge.Value.NyangRewardMultiplier : 1f;

		public void StartDailyChallenge(Dungeon dungeon, DateTime? dateUtc = null)
		{
			if (dungeon == null || IsDungeon || isTransitioning)
				return;
			DateTime targetDate = dateUtc ?? DateTime.UtcNow;
			DailyChallengeSpec spec = DailyChallengeRules.SpecForDate(targetDate);
			pendingDailyChallenge = spec;
			RunSeed.SetDevOverride(spec.Seed);
			StartDungeon(dungeon, restart: false, runMode: DungeonRunMode.Equipped, threatLevel: 0);
		}

		public void RecordBloodAltarUse()
		{
			if (IsDungeon == false)
				return;
			bloodAltarUses++;
		}

		public System.Collections.Generic.List<RunRelicId> RollUnownedRelicOptions(int maxCount = 3)
		{
			System.Collections.Generic.List<RunRelicId> result = new(maxCount);
			int start = Math.Abs(RunSeed.Current + runRelics.Owned.Count) % RunRelicInventory.MAX_RELIC_SLOTS;
			for (int i = 0; i < RunRelicInventory.MAX_RELIC_SLOTS && result.Count < maxCount; i++)
			{
				RunRelicId candidate = (RunRelicId)((start + i) % RunRelicInventory.MAX_RELIC_SLOTS);
				if (runRelics.Has(candidate) == false)
					result.Add(candidate);
			}
			return result;
		}

		public bool AcquireRunRelic(RunRelicId relicId)
		{
			if (IsDungeon == false || runRelics.TryAcquire(relicId) == false)
				return false;
			SyncRunRelicBonuses();
			RunRelicSpec spec = RunRelicInventory.SpecOf(relicId);
			if (UIManager.TryGetExistingInstance(out UIManager ui) && playerProvider != null && playerProvider.Current != null)
				ui.PopText($"유물 획득: {spec.Name} ({spec.EffectText})", TextType.Warning, playerProvider.Current.transform.position + UnityEngine.Vector3.up * 2.0f);
			return true;
		}

		public void OfferBossKillRelicChoice()
		{
			if (IsDungeon == false)
				return;
			System.Collections.Generic.List<RunRelicId> options = RollUnownedRelicOptions(3);
			if (options.Count == 0)
				return;
			if (clearDelayRoutine != null || IsClearReached())
			{
				AcquireRunRelic(options[0]);
				return;
			}
			UIBossRelicChoice.Show(gameObject, options, selected => AcquireRunRelic(selected));
		}

		public bool GrantNextRunRelic()
		{
			System.Collections.Generic.List<RunRelicId> options = RollUnownedRelicOptions(1);
			return options.Count > 0 && AcquireRunRelic(options[0]);
		}

		private void SyncRunRelicBonuses()
		{
			UnitStat playerStat = playerProvider?.Current?.UnitStat;
			if (playerStat == null)
				return;
			CardSynergyBonuses next = runRelics.ComputeTotalBonuses();
			int dmgDelta = next.DamageBonus - appliedRelicBonuses.DamageBonus;
			int atkDelta = next.AttackSpeedBonus - appliedRelicBonuses.AttackSpeedBonus;
			int critDelta = next.CriticalChance - appliedRelicBonuses.CriticalChance;
			int moveDelta = next.MovementSpeed - appliedRelicBonuses.MovementSpeed;
			if (dmgDelta != 0)
				playerStat[UnitStatType.DAMAGE_BONUS] += dmgDelta;
			if (atkDelta != 0)
				playerStat[UnitStatType.ATTACK_SPEED_BONUS] += atkDelta;
			if (critDelta != 0)
				playerStat[UnitStatType.CRITICAL_CHANCE] += critDelta;
			if (moveDelta != 0)
				playerStat[UnitStatType.MOVEMENT_SPEED] += moveDelta;
			appliedRelicBonuses = next;
		}

		private void ApplyRunStartModifiers()
		{
			ClearRunStartModifiers();
			bloodAltarUses = 0;

			if (pendingDailyChallenge.HasValue)
			{
				activeDailyChallenge = pendingDailyChallenge;
				pendingDailyChallenge = null;
			}
			else
			{
				activeDailyChallenge = null;
			}

			UnitStat playerStat = playerProvider?.Current?.UnitStat;
			if (playerStat == null || dataManager == null)
				return;

			DollTraitPassiveSpec trait = DollTraitPassiveRules.ResolveForDollId(dataManager.CurDollID);
			int damage = trait.DamageBonus;
			int attackSpeed = trait.AttackSpeedBonus;
			int critChance = trait.CriticalChance;
			int moveSpeed = trait.MovementSpeed;
			traitLuckBonus = trait.LuckBonus;

			if (activeDailyChallenge.HasValue)
			{
				DailyChallengeSpec daily = activeDailyChallenge.Value;
				damage += daily.DamageBonusPercent;
				attackSpeed += daily.AttackSpeedBonusPercent;
				critChance += daily.CritChanceBonusPercent;
				moveSpeed += daily.MoveSpeedBonusPercent;
			}

			if (FishingMealBuffStorage.TryConsumeMealBuff(out VillagePreRunBuff mealBuff))
			{
				damage += mealBuff.DamageBonus;
				moveSpeed += mealBuff.MovementSpeed;
				traitLuckBonus += mealBuff.LuckBonus;
			}
			if (OrePolishBuffStorage.TryConsumeOneRun(out VillagePreRunBuff polishBuff))
			{
				damage += polishBuff.DamageBonus;
				critChance += polishBuff.CriticalChance;
			}

			if (damage != 0)
				playerStat[UnitStatType.DAMAGE_BONUS] += damage;
			if (attackSpeed != 0)
				playerStat[UnitStatType.ATTACK_SPEED_BONUS] += attackSpeed;
			if (critChance != 0)
				playerStat[UnitStatType.CRITICAL_CHANCE] += critChance;
			if (moveSpeed != 0)
				playerStat[UnitStatType.MOVEMENT_SPEED] += moveSpeed;

			appliedModDamage = damage;
			appliedModAttackSpeed = attackSpeed;
			appliedModCritChance = critChance;
			appliedModMoveSpeed = moveSpeed;
			hasAppliedRunModifiers = true;
		}

		private void ClearRunStartModifiers()
		{
			if (hasAppliedRunModifiers)
			{
				UnitStat playerStat = playerProvider?.Current?.UnitStat;
				if (playerStat != null)
				{
					if (appliedModDamage != 0)
						playerStat[UnitStatType.DAMAGE_BONUS] -= appliedModDamage;
					if (appliedModAttackSpeed != 0)
						playerStat[UnitStatType.ATTACK_SPEED_BONUS] -= appliedModAttackSpeed;
					if (appliedModCritChance != 0)
						playerStat[UnitStatType.CRITICAL_CHANCE] -= appliedModCritChance;
					if (appliedModMoveSpeed != 0)
						playerStat[UnitStatType.MOVEMENT_SPEED] -= appliedModMoveSpeed;
				}
			}

			if (activeDailyChallenge.HasValue)
				RunSeed.SetDevOverride(null);

			UIBossRelicChoice.Close();
			runRelics.Clear();
			SyncRunRelicBonuses();
			appliedRelicBonuses = default;

			hasAppliedRunModifiers = false;
			appliedModDamage = 0;
			appliedModAttackSpeed = 0;
			appliedModCritChance = 0;
			appliedModMoveSpeed = 0;
			traitLuckBonus = 0f;
			bloodAltarUses = 0;
			activeDailyChallenge = null;
		}
	}
}
