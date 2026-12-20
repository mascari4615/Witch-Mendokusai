using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 규칙을 처음 세운 웹 시제품과 행동 하나하나가 같은지 대조.
	/// 자료 한 줄은 무작위 편성 하나와 시제품이 낸 경기 기록의 SHA256. 시각은 double 비트까지 비교.
	/// 규칙을 일부러 바꾸면 빨강이 맞음. 그때는 자료를 새 규칙으로 다시 뽑거나 이 시험을 은퇴시킴
	/// </summary>
	public class LeagueParityTests
	{
		private const int HOME_COUNT = 3;
		private const int MINIMUM_MATCH_COUNT = 300;
		// 더 큰 자료로 돌릴 때만 지정. 없으면 저장소의 자료
		private const string EXTERNAL_DATA_VARIABLE = "WM_LEAGUE_PARITY_DATA";

		[Test]
		public void Every_match_replays_the_prototype_exactly()
		{
			string[] lines = File.ReadAllLines(LeagueParityText.DataPath("league-parity.txt", EXTERNAL_DATA_VARIABLE));
			Assert.That(lines.Length, Is.GreaterThanOrEqualTo(MINIMUM_MATCH_COUNT));

			List<int> mismatches = new();
			for (int i = 0; i < lines.Length; i++)
			{
				string[] parts = lines[i].Split('#');
				if (LeagueParityText.Hash(Trace(LeagueSimulator.Run(ParseSetup(parts[0])))) != parts[1])
				{
					mismatches.Add(i);
				}
			}
			TestContext.WriteLine($"matches {lines.Length}, mismatches {mismatches.Count}");
			Assert.That(mismatches, Is.Empty);
		}

		private static LeagueMatchSetup ParseSetup(string text)
		{
			List<LeagueEntry> entries = text.Split(' ').Select(LeagueParityText.ParseEntry).ToList();
			return new LeagueMatchSetup
			{
				Home = entries.Take(HOME_COUNT).ToList(),
				Away = entries.Skip(HOME_COUNT).ToList(),
			};
		}

		private static string Trace(LeagueMatchRecord record) => string.Join("\n", record.Events.Select(matchEvent => TraceEvent(record, matchEvent)));

		private static string TraceEvent(LeagueMatchRecord record, LeagueMatchEvent matchEvent)
		{
			string head = matchEvent.Kind == LeagueEventKind.End
				? $"3|{(int)record.Outcome}"
				: string.Join("|", (int)matchEvent.Kind, matchEvent.ActorId, matchEvent.TargetId, matchEvent.Amount, matchEvent.SkillIndex,
					matchEvent.ChargeBefore, matchEvent.ChargeAfter, string.Concat(matchEvent.PlanChecks.Select(check => (int)check.Verdict)));
			string fighters = string.Join(" ", matchEvent.Fighters.Select(TraceFighter));
			return string.Join("|", head, matchEvent.Round, Bits(matchEvent.Time), string.Join(",", matchEvent.TurnOrder), fighters);
		}

		private static string TraceFighter(LeagueFighterSnapshot fighter)
		{
			string statuses = string.Join("+", fighter.Statuses.Select(status => $"{(int)status.Kind}:{status.Turns}"));
			return string.Join("/", fighter.Health, fighter.Charge, fighter.IsShielded ? 1 : 0, Bits(fighter.NextActionTime), statuses);
		}

		private static string Bits(double value) => BitConverter.DoubleToInt64Bits(value).ToString("x16");
	}
}
