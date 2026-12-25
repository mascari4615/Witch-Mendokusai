using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary> 켠 제약의 합산 결과 (적용 수치 미리보기). 같은 스탯은 더하고, 판 규칙은 종류별 합 </summary>
	public static class DungeonConstraintSummary
	{
		/// <summary> 합산 한 항목. Source 는 그 효과를 가진 첫 제약 (그림용) </summary>
		public readonly struct Part
		{
			public readonly DungeonConstraint Source;
			public readonly string Text;

			public Part(DungeonConstraint source, string text)
			{
				Source = source;
				Text = text;
			}
		}

		/// <summary> 쉼표로 이은 한 줄 </summary>
		public static string Describe(IReadOnlyList<DungeonConstraint> applied) => string.Join(", ", PartsOf(applied).Select(part => part.Text));

		public static List<Part> PartsOf(IReadOnlyList<DungeonConstraint> applied)
		{
			List<Part> parts = new();
			// 스탯 효과: 같은 스탯은 더함. 글은 DungeonConstraintEffectText (제약 이름과 별개)
			Dictionary<UnitStatType, int> stats = new();
			List<UnitStatType> statOrder = new();
			foreach (DungeonConstraint constraint in applied)
			{
				foreach (DungeonConstraintEffectInfo effect in constraint.Effects)
				{
					if (effect.Kind != DungeonConstraintEffectKind.Stat)
						continue;
					if (stats.TryGetValue(effect.StatType, out int sum) == false)
						statOrder.Add(effect.StatType);
					stats[effect.StatType] = sum + effect.Value;
				}
			}
			foreach (UnitStatType statType in statOrder)
			{
				DungeonConstraint source = applied.First(constraint => constraint.Effects.Any(effect => effect.Kind == DungeonConstraintEffectKind.Stat && effect.StatType == statType));
				parts.Add(new Part(source, DungeonConstraintEffectText.Part(DungeonConstraintEffectKind.Stat, statType, stats[statType])));
			}

			DungeonConstraintRunEffect run = DungeonConstraintRules.RunEffect(applied);
			AddPart(parts, applied, DungeonConstraintEffectKind.WaveRate, run.WavePercent);
			AddPart(parts, applied, DungeonConstraintEffectKind.HealRate, run.HealPercent);
			AddPart(parts, applied, DungeonConstraintEffectKind.ChoiceCount, run.ChoiceDelta);
			AddPart(parts, applied, DungeonConstraintEffectKind.StartHealth, run.StartHealthPercent);
			AddPart(parts, applied, DungeonConstraintEffectKind.DifficultyPace, run.DifficultyPacePercent);
			AddPart(parts, applied, DungeonConstraintEffectKind.EliteExtra, run.EliteExtraPerGap);

			// 고유 규칙
			DungeonConstraintSideEffect side = DungeonConstraintRules.SideEffect(applied);
			if (side.KillChestEvery > 0)
				parts.Add(new Part(SourceOf(applied, DungeonConstraintEffectKind.KillChest), $"{side.KillChestEvery}마리마다 상자"));
			if (side.HealLossToNyangPercent > 0)
				parts.Add(new Part(SourceOf(applied, DungeonConstraintEffectKind.HealLossToNyang), $"잃은 회복 {side.HealLossToNyangPercent}% 냥"));
			if (side.EliteChestPercent > 0)
				parts.Add(new Part(SourceOf(applied, DungeonConstraintEffectKind.EliteChest), $"정예 상자 {side.EliteChestPercent}%"));
			if (side.ChoiceLuckPercent > 0)
				parts.Add(new Part(SourceOf(applied, DungeonConstraintEffectKind.ChoiceLuck), $"희귀 운 +{side.ChoiceLuckPercent}%"));
			if (side.DifficultyExpOrbs > 0)
				parts.Add(new Part(SourceOf(applied, DungeonConstraintEffectKind.DifficultyExp), $"난이도마다 경험치 x{side.DifficultyExpOrbs}"));
			return parts;
		}

		private static void AddPart(List<Part> parts, IReadOnlyList<DungeonConstraint> applied, DungeonConstraintEffectKind kind, int value)
		{
			if (value != 0)
				parts.Add(new Part(SourceOf(applied, kind), DungeonConstraintEffectText.Part(kind, UnitStatType.NONE, value)));
		}

		private static DungeonConstraint SourceOf(IReadOnlyList<DungeonConstraint> applied, DungeonConstraintEffectKind kind)
			=> applied.First(constraint => constraint.Effects.Any(effect => effect.Kind == kind));
	}
}
