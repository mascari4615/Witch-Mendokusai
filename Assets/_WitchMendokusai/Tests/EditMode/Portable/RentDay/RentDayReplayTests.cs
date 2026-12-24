using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 처음 만든 시험판에서 떠 둔 판 기록을 같은 씨앗, 같은 조작으로 다시 돌려 대조. 놀이 넷이 모두 들어 있음.
	/// 규칙이나 수치를 일부러 바꾸면 이 기록도 다시 뜸
	/// </summary>
	public class RentDayReplayTests
	{
		private const double TOLERANCE = 1e-6;
		private const double STEP = 0.04;
		private const int STEP_LIMIT = 20000;
		private const int PACKING_BASE = 1000;

		private static IEnumerable<TestCaseData> Replays()
		{
			foreach (JToken replay in JArray.Parse(File.ReadAllText(RentDayContentFile.ReplayPath)))
				yield return new TestCaseData(replay).SetName($"Replay_{replay["Mode"]}_{replay["Seed"]}");
		}

		[TestCaseSource(nameof(Replays))]
		public void Same_seed_and_commands_give_the_recorded_run(JToken replay)
		{
			RentDayMode mode = (RentDayMode)Enum.Parse(typeof(RentDayMode), (string)replay["Mode"]);
			RentDaySession session = RentDaySession.Start(RentDayContentFile.Load(), mode, (int)replay["Seed"]);
			if ((double)replay["Cash"] > 0)
				session.Run.Cash = (double)replay["Cash"];

			int notes = 0;
			int index = 0;
			foreach (JToken entry in replay["Log"])
			{
				string command = (string)entry[0];
				int[] numbers = entry[1].Select(number => (int)number).ToArray();
				string where = $"{index}번째 {command} {entry[1].ToString(Newtonsoft.Json.Formatting.None)}, 월세 {session.Run.Rent}, 날 {session.Run.Day}";
				Assert.That(Execute(session, command, numbers, ref notes), Is.EqualTo((int)entry[2] == 1), where);
				AssertState(entry[3], Describe(session.Run, notes), where);
				index++;
			}
		}

		private static bool Execute(RentDaySession session, string command, int[] numbers, ref int notes)
		{
			RentDayRun run = session.Run;
			switch (command)
			{
				case "Take":
					return session.Take(numbers[0], out _) == RentDayActionResult.Done;
				case "Reroll":
					return session.Reroll() == RentDayActionResult.Done;
				case "Relic":
					return session.ChooseRelic(numbers[0], out _) == RentDayActionResult.Done;
				case "Discard":
					return session.Discard(run.Pieces[numbers[0]]) == RentDayActionResult.Done;
				case "Store":
					return session.Store(run.Pieces[numbers[0]]) == RentDayActionResult.Done;
				case "Place":
					return session.Place(run.Pieces[numbers[0]], numbers[1]) == RentDayActionResult.Done;
				case "Heal":
					run.Health = numbers[0];
					return true;
				case "Go":
					notes = session.IsFight ? PlayNight(session) : PlayDay(session);
					return true;
				default:
					throw new ArgumentOutOfRangeException(nameof(command), command, "모르는 명령");
			}
		}

		private static int PlayDay(RentDaySession session)
		{
			int count = session.BeginDay().Events.Count;
			session.FinishDay();
			return count;
		}

		private static int PlayNight(RentDaySession session)
		{
			RentDayBattle battle = session.BeginNight();
			for (int i = 0; i < STEP_LIMIT && battle.IsWon.HasValue == false; i++)
				battle.Step(STEP);
			int count = (battle.Settlement.Events.Count * PACKING_BASE) + battle.TakeEvents().Count;
			session.FinishNight();
			return count;
		}

		private static object[] Describe(RentDayRun run, int notes)
		{
			bool isPlaced = run.Mode != RentDayMode.Rain;
			return new object[]
			{
				run.Rent, run.Day, run.Cash, run.Health, run.Pieces.Count,
				run.Pieces.Sum(piece => piece.Grown), run.Pieces.Sum(piece => piece.Days), run.Pieces.Sum(piece => piece.Level),
				isPlaced ? run.Pieces.Select((piece, i) => piece.Place * (i + 1)).Sum() : 0,
				string.Join(",", run.Pieces.Select(piece => piece.Kind)),
				string.Join(",", run.Offers),
				string.Join(",", run.RelicChoices),
				run.Week.ToString(),
				string.Join(",", run.Wave.Select(foe => foe.Kind + (foe.IsFromRight ? "R" : ""))),
				run.BestSum, run.TotalSum, run.IsLost ? 1 : 0, notes,
			};
		}

		private static void AssertState(JToken expected, object[] actual, string where)
		{
			for (int i = 0; i < actual.Length; i++)
			{
				if (actual[i] is string text)
				{
					Assert.That(text, Is.EqualTo((string)expected[i]), $"{where}, 값 {i}");
					continue;
				}
				double wanted = (double)expected[i];
				Assert.That(Convert.ToDouble(actual[i]), Is.EqualTo(wanted).Within(Math.Max(TOLERANCE, Math.Abs(wanted) * TOLERANCE)), $"{where}, 값 {i}");
			}
		}
	}
}
