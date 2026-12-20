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
