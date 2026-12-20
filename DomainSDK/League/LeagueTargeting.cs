using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>작전 조건 판정과 대상 고르기</summary>
	public static class LeagueTargeting
	{
		/// <summary>불은 자연에, 자연은 얼음에, 얼음은 불에 강함</summary>
		public static LeagueElement StrongAgainst(LeagueElement element) => element switch
		{
			LeagueElement.Fire => LeagueElement.Nature,
			LeagueElement.Nature => LeagueElement.Ice,
			_ => LeagueElement.Fire,
		};

		internal static bool IsConditionMet(LeaguePlanRow row, LeagueFighterState actor, List<LeagueFighterState> allies, List<LeagueFighterState> enemies)
		{
			return row.Condition switch
			{
				LeagueCondition.Always => true,
				LeagueCondition.AllyLow => allies.Exists(ally => ally.IsAtOrBelow(row.Threshold)),
				LeagueCondition.SelfLow => actor.IsAtOrBelow(row.Threshold),
				LeagueCondition.EnemyLow => enemies.Exists(enemy => enemy.IsAtOrBelow(row.Threshold)),
				LeagueCondition.EnemyStatus => enemies.Exists(enemy => enemy.Statuses.Count > 0),
				_ => false,
			};
		}

		/// <summary>기술이 닿을 수 있는 후보. 조건에 체력이나 상태가 걸려 있으면 그 조건을 채운 쪽만</summary>
		internal static List<LeagueFighterState> FindCandidates(LeagueSkill skill, LeaguePlanRow row, LeagueFighterState actor, List<LeagueFighterState> allies, List<LeagueFighterState> enemies)
		{
			List<LeagueFighterState> candidates = skill.Effect switch
			{
				LeagueSkillEffect.Shield => allies.FindAll(ally => (ally == actor) == skill.ShieldsSelf && ally.IsShielded == false),
				LeagueSkillEffect.Heal => allies.FindAll(ally => ally.Health < ally.Fighter.MaxHealth),
				LeagueSkillEffect.Cleanse => allies.FindAll(ally => ally.Statuses.Count > 0),
				LeagueSkillEffect.Burst => enemies.FindAll(enemy => enemy.Statuses.Count > 0),
				_ => new List<LeagueFighterState>(enemies),
			};

			LeagueCondition lowCondition = skill.IsSupport ? LeagueCondition.AllyLow : LeagueCondition.EnemyLow;
			if (row.Condition == lowCondition)
			{
				candidates.RemoveAll(candidate => candidate.IsAtOrBelow(row.Threshold) == false);
			}
			if (skill.IsSupport == false && row.Condition == LeagueCondition.EnemyStatus)
			{
				candidates.RemoveAll(candidate => candidate.Statuses.Count == 0);
			}
			return candidates;
		}

		/// <summary>후보 중 한 명. 후보가 없으면 null</summary>
		internal static LeagueFighterState Pick(List<LeagueFighterState> candidates, LeagueTargetPriority priority, LeagueFighterState actor)
		{
			LeagueFighterState best = null;
			foreach (LeagueFighterState candidate in candidates)
			{
				if (best == null || IsBetter(candidate, best, priority, actor))
				{
					best = candidate;
				}
			}
			return best;
		}

		private static bool IsBetter(LeagueFighterState candidate, LeagueFighterState best, LeagueTargetPriority priority, LeagueFighterState actor)
		{
			bool isCandidatePreferred = IsPreferred(candidate, priority, actor);
			if (isCandidatePreferred != IsPreferred(best, priority, actor))
			{
				return isCandidatePreferred;
			}
			if (candidate.HealthRatio != best.HealthRatio)
			{
				return candidate.HealthRatio < best.HealthRatio;
			}
			return candidate.Id < best.Id;
		}

		private static bool IsPreferred(LeagueFighterState candidate, LeagueTargetPriority priority, LeagueFighterState actor)
		{
			return priority switch
			{
				LeagueTargetPriority.FrontRow => candidate.Entry.Slot.IsFront,
				LeagueTargetPriority.Healer => candidate.Fighter.Role == LeagueRole.Healer,
				LeagueTargetPriority.Advantage => candidate.IsHome != actor.IsHome && candidate.Fighter.Element == StrongAgainst(actor.Fighter.Element),
				_ => false,
			};
		}
	}
}
