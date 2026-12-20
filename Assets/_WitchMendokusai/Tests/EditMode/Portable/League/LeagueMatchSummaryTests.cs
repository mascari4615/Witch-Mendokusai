using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>선수별 성적이 기록과 어긋나지 않는지</summary>
	public class LeagueMatchSummaryTests
	{
		[Test]
		public void Totals_match_the_health_each_fighter_lost()
		{
			LeagueMatchRecord record = LeagueSimulator.Run(CreateSetup());
			IReadOnlyList<LeagueFighterResult> results = LeagueMatchSummary.Summarize(record);
			IReadOnlyList<LeagueFighterSnapshot> last = record.Events[^1].Fighters;

			Assert.That(results.Sum(result => result.DamageDealt), Is.GreaterThan(0));
			foreach (LeagueFighterResult result in results)
			{
				int healedOn = record.Events
					.Where(matchEvent => matchEvent.Kind == LeagueEventKind.Support && matchEvent.TargetId == result.FighterId)
					.Sum(matchEvent => matchEvent.Amount);
				int expected = record.InitialFighters[result.FighterId].Health - result.DamageTaken + healedOn;
				Assert.That(result.RemainingHealth, Is.EqualTo(expected), $"fighter {result.FighterId}");
				Assert.That(last[result.FighterId].Health, Is.EqualTo(result.RemainingHealth));
			}
		}

		private static LeagueMatchSetup CreateSetup() => new()
		{
			Rules = new LeagueRuleSettings(),
			Home = new List<LeagueEntry> { CreateEntry(1, 12), CreateEntry(0, 11), CreateEntry(2, 10) },
			Away = new List<LeagueEntry> { CreateEntry(1, 9), CreateEntry(0, 8), CreateEntry(2, 7) },
		};

		private static LeagueEntry CreateEntry(int column, int speed) => new()
		{
			Slot = new LeagueSlot(column == 1, column),
			Fighter = new LeagueFighter
			{
				Name = $"{column}",
				Role = LeagueRole.Healer,
				MaxHealth = 90,
				Attack = 25,
				Defense = 10,
				Speed = speed,
				Skills = new List<LeagueSkill>
				{
					new() { Name = "heal", Effect = LeagueSkillEffect.Heal, Cost = 1, Amount = 20, SelfAmount = 10 },
					new() { Name = "mark", Effect = LeagueSkillEffect.Inflict, Cost = 1, Multiplier = 1 },
				},
			},
			Plan = new LeaguePlan
			{
				Rows = new List<LeaguePlanRow>
				{
					new() { Condition = LeagueCondition.AllyLow, Threshold = 50, SkillIndex = 0 },
					new() { Condition = LeagueCondition.Always, SkillIndex = 1 },
				},
			},
		};
	}
}
