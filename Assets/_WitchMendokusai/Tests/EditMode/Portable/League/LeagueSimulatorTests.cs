using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>경기 규칙을 하나씩 못 박음. 전체 흐름 대조는 LeagueParityTests</summary>
	public class LeagueSimulatorTests
	{
		[Test]
		public void Faster_fighter_acts_first()
		{
			LeagueMatchSetup setup = MakeSetup();
			setup.Away[1].Fighter.Speed = 40;

			LeagueMatchRecord record = LeagueSimulator.Run(setup);

			Assert.That(record.InitialTurnOrder[0], Is.EqualTo(4));
			Assert.That(record.Events[0].ActorId, Is.EqualTo(4));
		}

		[Test]
		public void Basic_attack_charges_until_the_skill_is_affordable()
		{
			LeagueMatchSetup setup = MakeSetup();
			LeagueEntry hero = setup.Home[0];
			hero.Fighter.Skills.Add(new LeagueSkill { Effect = LeagueSkillEffect.Attack, Cost = 2, Multiplier = 1.5d });
			hero.Plan.Rows.Add(new LeaguePlanRow { SkillIndex = 0, Condition = LeagueCondition.Always });

			List<LeagueMatchEvent> actions = LeagueSimulator.Run(setup).Events.Where(matchEvent => matchEvent.ActorId == 0).Take(3).ToList();

			Assert.That(actions.Select(action => action.IsBasicAttack), Is.EqualTo(new[] { true, true, false }));
			Assert.That(actions[0].PlanChecks[0].Verdict, Is.EqualTo(LeaguePlanVerdict.ChargeShort));
			Assert.That(actions[2].ChargeBefore, Is.EqualTo(2));
			Assert.That(actions[2].ChargeAfter, Is.EqualTo(0));
		}

		[Test]
		public void Shield_halves_one_hit_and_is_gone()
		{
			LeagueMatchSetup setup = MakeSetup();
			LeagueEntry hero = setup.Home[0];
			hero.Fighter.Skills.Add(new LeagueSkill { Effect = LeagueSkillEffect.Shield, Cost = 0, ShieldsSelf = true });
			hero.Plan.Rows.Add(new LeaguePlanRow { SkillIndex = 0, Condition = LeagueCondition.Always });
			hero.Fighter.Speed = 30;

			IReadOnlyList<LeagueMatchEvent> events = LeagueSimulator.Run(setup).Events;
			LeagueMatchEvent blocked = events.First(matchEvent => matchEvent.Kind == LeagueEventKind.Attack && matchEvent.WasShielded);
			LeagueMatchEvent open = events.First(matchEvent => matchEvent.Kind == LeagueEventKind.Attack && matchEvent.WasShielded == false);

			Assert.That(blocked.Amount, Is.EqualTo(open.Amount / 2d).Within(0.5d));
			Assert.That(blocked.Fighters[blocked.TargetId].IsShielded, Is.False);
		}

		[Test]
		public void Same_setup_gives_the_same_record()
		{
			LeagueMatchRecord first = LeagueSimulator.Run(MakeSetup());
			LeagueMatchRecord second = LeagueSimulator.Run(MakeSetup());

			Assert.That(second.Events.Select(matchEvent => matchEvent.Amount), Is.EqualTo(first.Events.Select(matchEvent => matchEvent.Amount)));
			Assert.That(second.Outcome, Is.EqualTo(first.Outcome));
		}

		[Test]
		public void Endless_match_is_a_draw_at_the_action_limit()
		{
			LeagueMatchSetup setup = MakeSetup();
			foreach (LeagueEntry entry in setup.Home.Concat(setup.Away))
			{
				entry.Fighter.MaxHealth = 100000;
			}

			LeagueMatchRecord record = LeagueSimulator.Run(setup);

			Assert.That(record.Outcome, Is.EqualTo(LeagueOutcome.Draw));
			Assert.That(record.ActionCount, Is.EqualTo(setup.Rules.ActionLimit));
		}

		[Test]
		public void Broken_lineup_is_refused()
		{
			LeagueMatchSetup sameSlot = MakeSetup();
			sameSlot.Home[1].Slot = sameSlot.Home[0].Slot;
			Assert.Throws<InvalidOperationException>(() => LeagueSimulator.Run(sameSlot));

			LeagueMatchSetup missingSkill = MakeSetup();
			missingSkill.Home[0].Plan.Rows.Add(new LeaguePlanRow { SkillIndex = 3 });
			Assert.Throws<InvalidOperationException>(() => LeagueSimulator.Run(missingSkill));

			LeagueMatchSetup shortTeam = MakeSetup();
			shortTeam.Away.RemoveAt(0);
			Assert.Throws<InvalidOperationException>(() => LeagueSimulator.Run(shortTeam));
		}

		private static LeagueMatchSetup MakeSetup()
		{
			LeagueMatchSetup setup = new();
			for (int column = 0; column < LeagueSlot.COLUMN_COUNT; column++)
			{
				setup.Home.Add(MakeEntry(column));
				setup.Away.Add(MakeEntry(column));
			}
			return setup;
		}

		private static LeagueEntry MakeEntry(int column) => new()
		{
			Fighter = new LeagueFighter { Name = $"선수 {column}" },
			Slot = new LeagueSlot(true, column),
			Plan = new LeaguePlan(),
		};
	}
}
