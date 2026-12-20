using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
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
			string[] lines = File.ReadAllLines(DataPath());
			Assert.That(lines.Length, Is.GreaterThanOrEqualTo(MINIMUM_MATCH_COUNT));

			List<int> mismatches = new();
			for (int i = 0; i < lines.Length; i++)
			{
				string[] parts = lines[i].Split('#');
				if (Hash(Trace(LeagueSimulator.Run(ParseSetup(parts[0])))) != parts[1])
				{
					mismatches.Add(i);
				}
			}
			TestContext.WriteLine($"matches {lines.Length}, mismatches {mismatches.Count}");
			Assert.That(mismatches, Is.Empty);
		}

		private static string DataPath([CallerFilePath] string sourcePath = "")
		{
			string external = Environment.GetEnvironmentVariable(EXTERNAL_DATA_VARIABLE);
			return string.IsNullOrEmpty(external) ? Path.Combine(Path.GetDirectoryName(sourcePath), "league-parity.txt") : external;
		}

		private static LeagueMatchSetup ParseSetup(string text)
		{
			List<LeagueEntry> entries = text.Split(' ').Select(ParseEntry).ToList();
			return new LeagueMatchSetup
			{
				Home = entries.Take(HOME_COUNT).ToList(),
				Away = entries.Skip(HOME_COUNT).ToList(),
			};
		}

		private static LeagueEntry ParseEntry(string text)
		{
			string[] sections = text.Split(';');
			int[] numbers = sections[0].Split(',').Select(int.Parse).ToArray();
			LeagueFighter fighter = new()
			{
				MaxHealth = numbers[0],
				Attack = numbers[1],
				Defense = numbers[2],
				Speed = numbers[3],
				Element = (LeagueElement)numbers[4],
				Role = (LeagueRole)numbers[5],
				Status = (LeagueStatusKind)numbers[6],
				Skills = sections[1].Split('/').Select(ParseSkill).ToList(),
			};
			LeaguePlan plan = new() { BasicTarget = (LeagueTargetPriority)numbers[9] };
			if (sections[2].Length > 0)
			{
				plan.Rows = sections[2].Split('/').Select(ParseRow).ToList();
			}
			return new LeagueEntry { Fighter = fighter, Plan = plan, Slot = new LeagueSlot(numbers[7] == 1, numbers[8]) };
		}

		private static LeagueSkill ParseSkill(string text)
		{
			string[] values = text.Split(',');
			return new LeagueSkill
			{
				Effect = (LeagueSkillEffect)int.Parse(values[0]),
				Cost = int.Parse(values[1]),
				Multiplier = double.Parse(values[2], CultureInfo.InvariantCulture),
				Amount = int.Parse(values[3]),
				SelfAmount = int.Parse(values[4]),
				ShieldsSelf = values[5] == "1",
			};
		}

		private static LeaguePlanRow ParseRow(string text)
		{
			int[] values = text.Split(',').Select(int.Parse).ToArray();
			return new LeaguePlanRow
			{
				SkillIndex = values[0],
				Condition = (LeagueCondition)values[1],
				Threshold = values[2],
				Target = (LeagueTargetPriority)values[3],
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

		private static string Hash(string text)
		{
			using SHA256 sha = SHA256.Create();
			return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(value => value.ToString("x2")));
		}
	}
}
