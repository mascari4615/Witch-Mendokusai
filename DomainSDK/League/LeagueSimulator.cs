using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>
	/// 경기 한 판을 끝까지 계산해 기록으로 냄. 화면은 이 기록을 재생만 함.
	/// 속도가 빠른 쪽부터 한 명씩 행동하고, 기본 공격으로 충전을 모아 작전 줄의 기술을 씀
	/// </summary>
	public sealed class LeagueSimulator
	{
		private readonly LeagueMatchSetup setup;
		private readonly LeagueRuleSettings rules;
		private readonly List<LeagueFighterState> fighters = new();
		private readonly List<LeagueMatchEvent> events = new();
		private double time;
		private int actionCount;

		private LeagueSimulator(LeagueMatchSetup setup)
		{
			this.setup = setup;
			rules = setup.Rules;
			AddTeam(setup.Home, isHome: true);
			AddTeam(setup.Away, isHome: false);
		}

		public static LeagueMatchRecord Run(LeagueMatchSetup setup)
		{
			setup.Validate();
			return new LeagueSimulator(setup).Run();
		}

		private void AddTeam(List<LeagueEntry> team, bool isHome)
		{
			foreach (LeagueEntry entry in team)
			{
				fighters.Add(new LeagueFighterState(fighters.Count, isHome, entry, rules));
			}
		}

		private LeagueMatchRecord Run()
		{
			LeagueMatchRecord record = new()
			{
				Setup = setup,
				InitialFighters = CaptureFighters(),
				InitialTurnOrder = CaptureTurnOrder(),
			};

			while (actionCount < rules.ActionLimit && Living(isHome: true).Count > 0 && Living(isHome: false).Count > 0)
			{
				actionCount++;
				Act(NextActor());
			}

			Emit(new LeagueMatchEvent { Kind = LeagueEventKind.End });
			record.Events = events;
			record.ActionCount = actionCount;
			record.Outcome = Judge();
			return record;
		}

		private LeagueOutcome Judge()
		{
			bool isHomeAlive = Living(isHome: true).Count > 0;
			bool isAwayAlive = Living(isHome: false).Count > 0;
			if (isHomeAlive == isAwayAlive)
			{
				return LeagueOutcome.Draw;
			}
			return isHomeAlive ? LeagueOutcome.HomeWin : LeagueOutcome.AwayWin;
		}

		private void Act(LeagueFighterState actor)
		{
			time = actor.NextActionTime;
			// 이번 행동에서 풀리는 둔화도 다음 순서는 늦춤
			bool isSlowed = actor.HasStatus(LeagueStatusKind.Slow);
			TickStatuses(actor);
			if (actor.IsAlive == false)
			{
				return;
			}

			int speed = actor.Fighter.Speed - (isSlowed ? rules.SlowSpeedLoss : 0);
			actor.NextActionTime = time + rules.TurnLength / Math.Max(1, speed);

			List<LeagueFighterState> allies = Living(actor.IsHome);
			List<LeagueFighterState> enemies = Living(actor.IsHome == false);
			List<LeaguePlanCheck> checks = new();
			int chargeBefore = actor.Charge;
			int skillIndex = ChooseSkill(actor, allies, enemies, checks, out LeagueFighterState target);

			LeagueMatchEvent matchEvent = new()
			{
				ActorId = actor.Id,
				SkillIndex = skillIndex,
				ChargeBefore = chargeBefore,
				PlanChecks = checks,
			};

			if (skillIndex == LeagueMatchEvent.BASIC_ATTACK)
			{
				target = LeagueTargeting.Pick(enemies, actor.Entry.Plan.BasicTarget, actor);
				Strike(actor, target, null, matchEvent);
				actor.Charge = Math.Min(rules.MaxCharge, actor.Charge + rules.BasicAttackCharge);
			}
			else
			{
				LeagueSkill skill = actor.Fighter.Skills[skillIndex];
				actor.Charge -= skill.Cost;
				if (skill.IsSupport)
				{
					Support(actor, target, skill, matchEvent);
				}
				else
				{
					Strike(actor, target, skill, matchEvent);
				}
			}

			matchEvent.TargetId = target.Id;
			matchEvent.ChargeAfter = actor.Charge;
			Emit(matchEvent);
		}

		private void TickStatuses(LeagueFighterState actor)
		{
			foreach (LeagueStatusTurns status in actor.Statuses.ToArray())
			{
				if (status.Turns <= 1)
				{
					actor.RemoveStatus(status.Kind);
				}
				else
				{
					actor.SetStatus(status.Kind, status.Turns - 1);
				}

				if (status.Kind == LeagueStatusKind.Slow)
				{
					continue;
				}

				int damage = Math.Min(actor.Health, status.Kind == LeagueStatusKind.Burn ? rules.BurnDamage : rules.PoisonDamage);
				actor.Health -= damage;
				Emit(new LeagueMatchEvent
				{
					Kind = LeagueEventKind.StatusDamage,
					ActorId = actor.Id,
					TargetId = actor.Id,
					Amount = damage,
					StatusDamaged = status.Kind,
					ChargeBefore = actor.Charge,
					ChargeAfter = actor.Charge,
				});
				if (actor.IsAlive == false)
				{
					return;
				}
			}
		}

		private static int ChooseSkill(LeagueFighterState actor, List<LeagueFighterState> allies, List<LeagueFighterState> enemies, List<LeaguePlanCheck> checks, out LeagueFighterState target)
		{
			List<LeaguePlanRow> rows = actor.Entry.Plan.Rows;
			for (int i = 0; i < rows.Count; i++)
			{
				LeaguePlanRow row = rows[i];
				LeaguePlanVerdict verdict = CheckRow(row, actor, allies, enemies, out target);
				checks.Add(new LeaguePlanCheck(i, row.SkillIndex, verdict));
				if (verdict == LeaguePlanVerdict.Chosen)
				{
					return row.SkillIndex;
				}
			}
			target = null;
			return LeagueMatchEvent.BASIC_ATTACK;
		}

		private static LeaguePlanVerdict CheckRow(LeaguePlanRow row, LeagueFighterState actor, List<LeagueFighterState> allies, List<LeagueFighterState> enemies, out LeagueFighterState target)
		{
			target = null;
			if (LeagueTargeting.IsConditionMet(row, actor, allies, enemies) == false)
			{
				return LeaguePlanVerdict.ConditionMissed;
			}

			LeagueSkill skill = actor.Fighter.Skills[row.SkillIndex];
			target = LeagueTargeting.Pick(LeagueTargeting.FindCandidates(skill, row, actor, allies, enemies), row.Target, actor);
			if (target == null)
			{
				return LeaguePlanVerdict.NoTarget;
			}
			return actor.Charge < skill.Cost ? LeaguePlanVerdict.ChargeShort : LeaguePlanVerdict.Chosen;
		}

		private void Support(LeagueFighterState actor, LeagueFighterState target, LeagueSkill skill, LeagueMatchEvent matchEvent)
		{
			matchEvent.Kind = LeagueEventKind.Support;
			switch (skill.Effect)
			{
				case LeagueSkillEffect.Shield:
					target.Shield = rules.ShieldReduction;
					break;
				case LeagueSkillEffect.Heal:
					int limit = target == actor ? skill.SelfAmount : skill.Amount;
					matchEvent.Amount = Math.Min(limit, target.Fighter.MaxHealth - target.Health);
					target.Health += matchEvent.Amount;
					break;
				case LeagueSkillEffect.Cleanse:
					matchEvent.StatusRemoved = target.TakeFirstStatus();
					break;
				default:
					throw new InvalidOperationException($"{skill.Effect} 는 돕는 기술이 아님");
			}
		}

		// skill 이 null 이면 기본 공격
		private void Strike(LeagueFighterState actor, LeagueFighterState target, LeagueSkill skill, LeagueMatchEvent matchEvent)
		{
			matchEvent.Kind = LeagueEventKind.Attack;
			if (skill != null && skill.Effect == LeagueSkillEffect.Burst)
			{
				matchEvent.StatusRemoved = target.TakeFirstStatus();
			}

			matchEvent.HasAdvantage = LeagueTargeting.StrongAgainst(actor.Fighter.Element) == target.Fighter.Element;
			matchEvent.WasShielded = target.IsShielded;
			double multiplier = (skill?.Multiplier ?? 1d) * (matchEvent.HasAdvantage ? rules.AdvantageMultiplier : 1d);
			int damage = AtLeastOne(actor.Fighter.Attack * multiplier * 100d / (100 + target.Fighter.Defense));
			matchEvent.Amount = Math.Min(target.Health, AtLeastOne(damage * (1d - target.Shield)));
			target.Shield = 0d;
			target.Health -= matchEvent.Amount;

			if (skill != null && skill.Effect == LeagueSkillEffect.Inflict && target.IsAlive)
			{
				matchEvent.StatusApplied = actor.Fighter.Status;
				target.SetStatus(actor.Fighter.Status, rules.StatusTurns);
			}
		}

		// Math.Round 는 0.5 를 짝수로 보내므로 안 씀. 0.5 는 항상 올림
		private static int AtLeastOne(double value) => Math.Max(1, (int)Math.Floor(value + 0.5d));

		private List<LeagueFighterState> Living(bool isHome) => fighters.FindAll(fighter => fighter.IsAlive && fighter.IsHome == isHome);

		private LeagueFighterState NextActor() => fighters[CaptureTurnOrder()[0]];

		private int[] CaptureTurnOrder()
		{
			List<LeagueFighterState> order = fighters.FindAll(fighter => fighter.IsAlive);
			order.Sort((left, right) =>
			{
				int byTime = left.NextActionTime.CompareTo(right.NextActionTime);
				return byTime != 0 ? byTime : left.Id.CompareTo(right.Id);
			});
			return order.ConvertAll(fighter => fighter.Id).ToArray();
		}

		private LeagueFighterSnapshot[] CaptureFighters() => fighters.ConvertAll(fighter => fighter.Capture()).ToArray();

		private void Emit(LeagueMatchEvent matchEvent)
		{
			matchEvent.Index = events.Count;
			matchEvent.Time = time;
			matchEvent.Round = (Math.Max(1, actionCount) - 1) / rules.ActionsPerRound + 1;
			matchEvent.TurnOrder = CaptureTurnOrder();
			matchEvent.Fighters = CaptureFighters();
			events.Add(matchEvent);
		}
	}
}
