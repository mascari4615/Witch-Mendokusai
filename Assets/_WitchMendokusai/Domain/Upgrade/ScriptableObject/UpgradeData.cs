using System;
using System.Linq;
using UnityEngine;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	public enum UpgradeType
	{
		AttackPower,
		HPMax,
		HPRegen,
		CooldownReduction,
		AttackCount,
		AttackRange,
		Knockback,
		CriticalChance,
		MoveSpeed,
		PickupRange,
		Luck,
		ExpBonus,
		GoldBonus,
		InvincibilityTime,
		Evasion,
		Revive,
		RerollCharge = 16,
		SkipCharge = 17,
		BanCharge = 18
	}

	public enum UpgradeFailReason
	{
		None,
		InsufficientNyang,
		MaxLevel
	}

	public enum DowngradeFailReason
	{
		None,
		MinLevel
	}

	public struct UpgradeSaveData
	{
		public int Level;
	}

	[CreateAssetMenu(fileName = nameof(UpgradeData), menuName = "WM/Variable/UpgradeData")]
	public class UpgradeData : DataSO, ISavable<UpgradeSaveData>
	{
		[field: Header("_" + nameof(UpgradeData))]
		[field: SerializeField] public UpgradeType Type { get; private set; } = new();
		[field: SerializeField] public UnitStatType UnitStatType { get; private set; } = new();
		[field: SerializeField] public int MaxLevel { get; private set; } = 10;
		[field: SerializeField] public int[] PricePerLevel { get; private set; } = new int[1];
		[field: SerializeField] public float[] ValuePerLevel { get; private set; } = new float[1];
		[field: SerializeField] public string DisplayName { get; private set; } = "";
		[field: SerializeField] public string DisplayDescription { get; private set; } = "";
		[field: SerializeField] public UpgradeCategory Category { get; private set; } = UpgradeCategory.Attack;
		[field: SerializeField] public int DisplayOrder { get; private set; } = 0;
		[field: SerializeField] public bool EffectPending { get; private set; } = false;
		// 화면에 적을 값 = 수치 x DisplayScale + DisplayUnit (무적 시간 100 은 0.1초)
		[field: SerializeField] public float DisplayScale { get; private set; } = 1f;
		[field: SerializeField] public string DisplayUnit { get; private set; } = "%";
		[field: SerializeField] public bool IsReduction { get; private set; } = false;

		[field: NonSerialized] public int CurLevel { get; set; }

		// 스탯 칸 없는 영구 행운, 0~1 비율. 닿는 곳과 계수는 SurvivalRunRules 의 Luck 칸
		public static float Luck => (float)Get<UpgradeData>((int)UpgradeType.Luck).TotalValue / UnitStat.PERCENT;

		public static int BonusOf(UpgradeType type) => Get<UpgradeData>((int)type).TotalValue;

		public int TotalValue => TotalValueAt(CurLevel);

		private int TotalValueAt(int level)
		{
			int total = 0;
			for (int i = 0; i < level; i++)
			{
				total += (int)ValuePerLevel[i];
			}
			return total;
		}

		public bool IsMaxLevel => CurLevel >= MaxLevel;

		/// <summary>지금 레벨까지 쓴 냥. 초기화하면 돌려받는 값</summary>
		public int SpentNyang => PricePerLevel.Take(CurLevel).Sum();

		/// <summary>그 레벨의 효과를 화면에 적는 글 (+12%, -3%, +0.1초). 0 은 부호 없음</summary>
		public string ValueTextAt(int level)
		{
			int total = TotalValueAt(level);
			string sign = total == 0 ? string.Empty : IsReduction ? "-" : "+";
			return $"{sign}{total * DisplayScale:0.#}{DisplayUnit}";
		}

		// TASK-WM-107 Slice 3-3 — static Effect.ApplyEffect 우회 폐기. UpgradeData 는 순수 데이터,
		// dispatch 는 DI caller(GameManager.effectRunner) 책임 (POCO 가 매니저/static 안 앎 = seed 정수).
		public EffectInfo ToEffectInfo() => new EffectInfo
		{
			Type = EffectType.UnitStat,
			Data = Get<UnitStatData>((int)UnitStatType),
			ArithmeticOperator = ArithmeticOperator.Add,
			Value = TotalValue
		};

		public bool TryUpgrade(GameStat gameStat, out UpgradeFailReason reason, out int upgradePrice)
		{
			reason = UpgradeFailReason.None;
			upgradePrice = 0;

			if (CurLevel >= MaxLevel)
			{
				reason = UpgradeFailReason.MaxLevel;
				return false;
			}

			upgradePrice = PricePerLevel[CurLevel];
			if (upgradePrice > gameStat[GameStatType.NYANG])
			{
				reason = UpgradeFailReason.InsufficientNyang;
				return false;
			}

			gameStat[GameStatType.NYANG] -= upgradePrice;
			CurLevel++;
			return true;
		}

		public bool TryDowngrade(GameStat gameStat, out DowngradeFailReason reason, out int refundedNyang)
		{
			reason = DowngradeFailReason.None;

			if (CurLevel <= 0)
			{
				reason = DowngradeFailReason.MinLevel;
				refundedNyang = 0;
				return false;
			}

			CurLevel--;
			refundedNyang = PricePerLevel[CurLevel];
			gameStat[GameStatType.NYANG] += refundedNyang;
			return true;
		}

		public bool TryReset(GameStat gameStat, out DowngradeFailReason reason, out int refundedNyang)
		{
			reason = DowngradeFailReason.None;

			if (CurLevel <= 0)
			{
				reason = DowngradeFailReason.MinLevel;
				refundedNyang = 0;
				return false;
			}

			refundedNyang = SpentNyang;
			gameStat[GameStatType.NYANG] += refundedNyang;
			CurLevel = 0;
			return true;
		}

		public void Load(UpgradeSaveData saveData)
		{
			// 최대 레벨을 줄인 강화 (2026-11-16 공격 횟수 3 -> 1) 의 옛 세이브는 새 최대로 맞춤
			CurLevel = Mathf.Min(saveData.Level, MaxLevel);
		}

		public UpgradeSaveData Save()
		{
			return new UpgradeSaveData()
			{
				Level = CurLevel
			};
		}
	}
}