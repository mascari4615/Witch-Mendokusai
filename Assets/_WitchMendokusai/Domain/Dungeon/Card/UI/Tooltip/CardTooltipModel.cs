using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	public enum CardStatIcon
	{
		Other = 0,
		Count = 1,
		Damage = 2,
		AttackSpeed = 3,
		Scale = 4,
		Chain = 5,
		Health = 6,
		Move = 7,
		Cooldown = 8,
		Critical = 9,
		Rotate = 10,
	}

	// 강화 카드 한 장에 보이는 값. 판정은 CardManager, 여기는 읽어서 모으기만 함
	public sealed class CardTooltipModel
	{
		// 등장 조건 줄의 끝말
		private const string CONDITION_END = "한 판에 1회.";

		public readonly struct StatLine
		{
			public readonly CardStatIcon Icon;
			public readonly string Value;
			public readonly string Label;

			public StatLine(CardStatIcon icon, string value, string label)
			{
				Icon = icon;
				Value = value;
				Label = label;
			}
		}

		public string Name { get; private set; }
		public CardRarity Rarity { get; private set; }
		// 다른 강화를 모아야 나오는 카드
		public bool IsEvolution { get; private set; }
		public IReadOnlyList<StatLine> Stats { get; private set; }
		// 수치 줄로 다 못 보여 줄 때만 채움. 같은 내용을 두 번 쓰지 않음
		public string Special { get; private set; }
		// 진화 카드가 나오는 조건 문장. 조건이 없는 카드는 null
		public string Condition { get; private set; }
		public int Stack { get; private set; }
		public int NextStack { get; private set; }
		public int MaxStack { get; private set; }

		public static CardTooltipModel From(CardData card, IReadOnlyList<CardData> selectedCards, IReadOnlyList<CardData> deckCards)
		{
			if (card == null)
				throw new ArgumentNullException(nameof(card));

			int stack = 0;
			if (selectedCards != null)
				foreach (CardData selected in selectedCards)
					if (selected != null && selected.ID == card.ID)
						stack++;

			List<StatLine> stats = new();
			bool allShown = card.Effects.Count > 0;
			for (int i = 0; i < card.Effects.Count; i++)
			{
				EffectInfo effect = card.Effects[i];
				if (effect.Type != EffectType.UnitStat || effect.Data is not UnitStatData stat || TryDescribe(stat.Type, out CardStatIcon icon, out string label) == false)
				{
					allShown = false;
					continue;
				}
				// 변신 카드의 0 은 스탯을 켜는 표시. 수치 줄 대신 설명 문장
				if (ChangesNothing(effect))
				{
					allShown = false;
					continue;
				}
				bool percent = card.Description != null && card.Description.Contains($"{{{i}}}%");
				stats.Add(new StatLine(icon, Format(effect.ArithmeticOperator, effect.Value, percent), label));
			}

			return new CardTooltipModel
			{
				Name = card.Name,
				Rarity = card.Rarity,
				IsEvolution = card.Requirements.Count > 0,
				Stats = stats,
				Special = allShown ? ExtraLines(card.DescriptionText) : card.DescriptionText,
				Condition = ConditionLines(card.DescriptionText),
				Stack = stack,
				NextStack = Math.Min(stack + 1, card.MaxStack),
				MaxStack = card.MaxStack,
			};
		}

		// 설명 첫 줄은 수치 요약, "한 판에 1회." 로 끝나는 줄은 등장 조건. 그 밖의 줄은 수치로 안 보이는 효과
		private static string ExtraLines(string description)
		{
			string[] lines = description.Split('\n');
			List<string> extra = new();
			for (int i = 1; i < lines.Length; i++)
				if (lines[i].Trim().Length > 0 && lines[i].TrimEnd().EndsWith(CONDITION_END) == false)
					extra.Add(lines[i].Trim());
			return extra.Count > 0 ? string.Join("\n", extra) : null;
		}

		private static string ConditionLines(string description)
		{
			List<string> conditions = new();
			foreach (string line in description.Split('\n'))
				if (line.TrimEnd().EndsWith(CONDITION_END))
					conditions.Add(line.Trim());
			return conditions.Count > 0 ? string.Join("\n", conditions) : null;
		}

		private static bool ChangesNothing(EffectInfo effect) => effect.ArithmeticOperator switch
		{
			ArithmeticOperator.Add or ArithmeticOperator.Subtract => effect.Value == 0,
			ArithmeticOperator.Multiply or ArithmeticOperator.Divide => effect.Value == 1,
			_ => false,
		};

		private static string Format(ArithmeticOperator op, int value, bool percent)
		{
			string number = percent ? $"{value}%" : value.ToString();
			return op switch
			{
				ArithmeticOperator.Add => value < 0 ? number : $"+{number}",
				ArithmeticOperator.Subtract => $"-{number}",
				ArithmeticOperator.Multiply => $"x{number}",
				ArithmeticOperator.Divide => $"÷{number}",
				_ => number,
			};
		}

		private static bool TryDescribe(UnitStatType type, out CardStatIcon icon, out string label)
		{
			(icon, label) = type switch
			{
				UnitStatType.HP_CUR => (CardStatIcon.Health, "체력 회복"),
				UnitStatType.HP_MAX or UnitStatType.HP_MAX_STAT => (CardStatIcon.Health, "최대 체력"),
				UnitStatType.MOVEMENT_SPEED_BONUS => (CardStatIcon.Move, "이동 속도"),
				UnitStatType.COOLTIME_BONUS => (CardStatIcon.Cooldown, "재사용 대기"),
				UnitStatType.ATTACK_SPEED_BONUS => (CardStatIcon.AttackSpeed, "공격 속도"),
				UnitStatType.DAMAGE_BONUS => (CardStatIcon.Damage, "데미지"),
				UnitStatType.CRITICAL_CHANCE => (CardStatIcon.Critical, "치명타 확률"),
				UnitStatType.CRITICAL_DAMAGE => (CardStatIcon.Critical, "치명타 피해"),
				UnitStatType.EXP_COLLIDER_SCALE => (CardStatIcon.Scale, "경험치 획득 범위"),
				_ => BySuffix(type.ToString()),
			};
			return label != null;
		}

		// 무기 스탯은 <무기>_<성질> 이름 규칙. 무기 이름은 카드 제목이 이미 말함
		private static (CardStatIcon, string) BySuffix(string name)
		{
			if (name.EndsWith("_ROTATE_SPEED_BONUS"))
				return (CardStatIcon.Rotate, "회전 속도");
			if (name.EndsWith("_ATTACK_SPEED_BONUS"))
				return (CardStatIcon.AttackSpeed, "공격 속도");
			if (name.EndsWith("_DAMAGE_BONUS"))
				return (CardStatIcon.Damage, "데미지");
			if (name.EndsWith("_SCALE_BONUS"))
				return (CardStatIcon.Scale, "크기");
			if (name.EndsWith("_COUNT"))
				return (CardStatIcon.Count, name.StartsWith("SWORD_") ? "검 수" : "개수");
			if (name.EndsWith("_CHAIN"))
				return (CardStatIcon.Chain, "연쇄");
			return (CardStatIcon.Other, null);
		}
	}
}
