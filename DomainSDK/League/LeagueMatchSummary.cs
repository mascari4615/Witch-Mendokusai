using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>선수 한 명의 경기 성적</summary>
	public class LeagueFighterResult
	{
		public int FighterId;
		public int DamageDealt;
		public int DamageTaken;
		public int Healed;
		public int SkillsUsed;
		public int RemainingHealth;
	}

	/// <summary>기록에서 선수별 성적을 셈. 상태 피해는 누가 남겼는지 기록에 없어 받은 피해에만 들어감</summary>
	public static class LeagueMatchSummary
	{
		public static IReadOnlyList<LeagueFighterResult> Summarize(LeagueMatchRecord record)
		{
			LeagueFighterResult[] results = new LeagueFighterResult[record.InitialFighters.Count];
			for (int i = 0; i < results.Length; i++)
			{
				results[i] = new LeagueFighterResult { FighterId = i };
			}

			foreach (LeagueMatchEvent matchEvent in record.Events)
			{
				switch (matchEvent.Kind)
				{
					case LeagueEventKind.Attack:
						results[matchEvent.ActorId].DamageDealt += matchEvent.Amount;
						results[matchEvent.TargetId].DamageTaken += matchEvent.Amount;
						break;
					case LeagueEventKind.StatusDamage:
						results[matchEvent.TargetId].DamageTaken += matchEvent.Amount;
						break;
					case LeagueEventKind.Support:
						results[matchEvent.ActorId].Healed += matchEvent.Amount;
						break;
					case LeagueEventKind.End:
						for (int i = 0; i < results.Length; i++)
						{
							results[i].RemainingHealth = matchEvent.Fighters[i].Health;
						}
						break;
					default:
						throw new InvalidOperationException($"모르는 사건 {matchEvent.Kind}");
				}

				if (matchEvent.SkillIndex != LeagueMatchEvent.BASIC_ATTACK)
				{
					results[matchEvent.ActorId].SkillsUsed++;
				}
			}
			return results;
		}
	}
}
