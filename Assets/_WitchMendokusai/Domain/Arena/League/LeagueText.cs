using System.Text;

namespace WitchMendokusai
{
	/// <summary>리그 화면에 쓰는 낱말과 경기 사건 설명</summary>
	public static class LeagueText
	{
		public static string Of(LeagueElement element) => element switch
		{
			LeagueElement.Fire => "불",
			LeagueElement.Nature => "자연",
			_ => "얼음",
		};

		public static string Of(LeagueRole role) => role switch
		{
			LeagueRole.Guard => "방어",
			LeagueRole.Striker => "공격",
			_ => "회복",
		};

		public static string Of(LeagueStatusKind status) => status switch
		{
			LeagueStatusKind.Burn => "화상",
			LeagueStatusKind.Poison => "중독",
			_ => "둔화",
		};

		public static string Of(LeagueCompetition competition) => competition == LeagueCompetition.Regional ? "지역 리그" : "상위 결선";

		public static string Of(LeagueSlot slot) => slot.IsFront ? "앞줄" : "뒷줄";

		public static string Of(LeagueTrainingFocus focus) => focus switch
		{
			LeagueTrainingFocus.Attack => "공격",
			LeagueTrainingFocus.Defense => "방어",
			LeagueTrainingFocus.MaxHealth => "체력",
			LeagueTrainingFocus.Speed => "속도",
			_ => "안 함",
		};

		public static string Of(LeagueCondition condition) => condition switch
		{
			LeagueCondition.Always => "항상",
			LeagueCondition.AllyLow => "아군 체력 이하",
			LeagueCondition.SelfLow => "내 체력 이하",
			LeagueCondition.EnemyStatus => "적에게 상태",
			LeagueCondition.EnemyLow => "적 체력 이하",
			_ => "쓰지 않음",
		};

		public static bool UsesThreshold(LeagueCondition condition) =>
			condition is LeagueCondition.AllyLow or LeagueCondition.SelfLow or LeagueCondition.EnemyLow;

		public static string OfEnemy(LeagueTargetPriority target) => Of(target, "적");

		/// <summary>대상 순서. 보호, 회복, 정화는 아군, 나머지는 적</summary>
		public static string Of(LeagueTargetPriority target, LeagueSkill skill)
		{
			bool targetsAlly = skill.Effect is LeagueSkillEffect.Shield or LeagueSkillEffect.Heal or LeagueSkillEffect.Cleanse;
			return Of(target, targetsAlly ? "아군" : "적");
		}

		private static string Of(LeagueTargetPriority target, string side) => target switch
		{
			LeagueTargetPriority.FrontRow => $"앞줄 {side}부터",
			LeagueTargetPriority.Healer => $"회복 {side}부터",
			LeagueTargetPriority.Advantage => $"유리한 {side}부터",
			_ => $"약한 {side}부터",
		};

		public static string Of(LeaguePlanVerdict verdict) => verdict switch
		{
			LeaguePlanVerdict.Chosen => "사용",
			LeaguePlanVerdict.ConditionMissed => "조건이 안 맞음",
			LeaguePlanVerdict.NoTarget => "쓸 대상 없음",
			_ => "충전 부족",
		};

		public static string Stats(LeagueFighter fighter) =>
			$"체력 {fighter.MaxHealth}, 공격 {fighter.Attack}, 방어 {fighter.Defense}, 속도 {fighter.Speed}";

		public static string Describe(LeaguePlanRow row, LeagueFighter fighter)
		{
			string condition = UsesThreshold(row.Condition) ? $"{Of(row.Condition)} {row.Threshold}%" : Of(row.Condition);
			LeagueSkill skill = fighter.Skills[row.SkillIndex];
			return $"{condition}, {skill.Name}, {Of(row.Target, skill)}";
		}

		/// <summary>기술 설명. 예: 충전 2 소모, 공격력 1.5배 피해</summary>
		public static string Describe(LeagueSkill skill, LeagueFighter fighter)
		{
			string effect = skill.Effect switch
			{
				LeagueSkillEffect.Attack => $"공격력 {skill.Multiplier:0.##}배 피해",
				LeagueSkillEffect.Inflict => $"공격력 {skill.Multiplier:0.##}배 피해, {Of(fighter.Status)} 부여",
				LeagueSkillEffect.Burst => $"상태가 있는 적에게 공격력 {skill.Multiplier:0.##}배 피해, 그 상태를 지움",
				LeagueSkillEffect.Shield => skill.ShieldsSelf ? "자기가 받을 다음 피해 감소" : "다른 아군이 받을 다음 피해 감소",
				LeagueSkillEffect.Heal => skill.Amount == skill.SelfAmount ? $"체력 {skill.Amount} 회복" : $"체력 {skill.Amount} 회복 (자기는 {skill.SelfAmount})",
				_ => "아군의 상태 하나를 지움",
			};
			return $"충전 {skill.Cost} 소모, {effect}";
		}

		public static string OutcomeTitle(LeagueOutcome outcome) => outcome switch
		{
			LeagueOutcome.HomeWin => "승리",
			LeagueOutcome.AwayWin => "패배",
			_ => "무승부",
		};

		public static string SkillName(LeagueMatchRecord record, LeagueMatchEvent matchEvent)
		{
			return matchEvent.SkillIndex == LeagueMatchEvent.BASIC_ATTACK
				? "기본 공격"
				: record.EntryOf(matchEvent.ActorId).Fighter.Skills[matchEvent.SkillIndex].Name;
		}

		/// <summary>사건 한 줄 설명. 예: 링의 강타, 검댕이에게 피해 23 (상성)</summary>
		public static string Describe(LeagueMatchRecord record, LeagueMatchEvent matchEvent)
		{
			if (matchEvent.Kind == LeagueEventKind.End)
			{
				return "경기 종료";
			}

			string target = record.EntryOf(matchEvent.TargetId).Fighter.Name;
			if (matchEvent.Kind == LeagueEventKind.StatusDamage)
			{
				return $"{target}: {Of(matchEvent.StatusDamaged.Value)} 피해 {matchEvent.Amount}";
			}

			string actor = record.EntryOf(matchEvent.ActorId).Fighter.Name;
			StringBuilder text = new($"{actor}: {SkillName(record, matchEvent)}");
			if (matchEvent.ActorId != matchEvent.TargetId)
			{
				text.Append($", 대상 {target}");
			}
			text.Append(DescribeResult(record, matchEvent));
			return text.ToString();
		}

		private static string DescribeResult(LeagueMatchRecord record, LeagueMatchEvent matchEvent)
		{
			if (matchEvent.Kind == LeagueEventKind.Support)
			{
				return record.EntryOf(matchEvent.ActorId).Fighter.Skills[matchEvent.SkillIndex].Effect switch
				{
					LeagueSkillEffect.Heal => $", 회복 {matchEvent.Amount}",
					LeagueSkillEffect.Cleanse => $", {Of(matchEvent.StatusRemoved.Value)} 해제",
					_ => ", 다음 피해 감소",
				};
			}

			StringBuilder text = new($", 피해 {matchEvent.Amount}");
			if (matchEvent.HasAdvantage)
			{
				text.Append(", 상성 유리");
			}
			if (matchEvent.WasShielded)
			{
				text.Append(", 보호로 감소");
			}
			if (matchEvent.StatusApplied.HasValue)
			{
				text.Append($", {Of(matchEvent.StatusApplied.Value)} 부여");
			}
			return text.ToString();
		}
	}
}
