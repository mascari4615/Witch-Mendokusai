using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 브라우저 원본의 규칙을 그대로 돌려 떠 둔 기록을 같은 씨앗, 같은 조작으로 다시 돌려 대조.
	/// 능력 13종, 이사, 다음 생, 출근, 룰렛이 모두 들어 있음. 규칙이나 수치를 일부러 바꾸면 이 기록은 역할을 다함
	/// </summary>
	public class NoWorkReplayTests
	{
		private const double RELATIVE_TOLERANCE = 1e-9;

		private static readonly Dictionary<NoWorkJobPhase, string> JOB_PHASES = new()
		{
			[NoWorkJobPhase.Working] = "work",
			[NoWorkJobPhase.Ready] = "ready",
			[NoWorkJobPhase.Retrying] = "roll",
			[NoWorkJobPhase.Lost] = "boom",
			[NoWorkJobPhase.Sold] = "win",
		};

		private static readonly Dictionary<NoWorkCatVisit, string> CAT_VISITS = new()
		{
			[NoWorkCatVisit.NotYet] = "false",
			[NoWorkCatVisit.PassedBy] = "no",
			[NoWorkCatVisit.Stepped] = "yes",
		};

		private static readonly Dictionary<NoWorkRoulettePhase, string> ROULETTE_PHASES = new()
		{
			[NoWorkRoulettePhase.Waiting] = "wait",
			[NoWorkRoulettePhase.Spinning] = "spin",
			[NoWorkRoulettePhase.Bust] = "bust",
		};

		private static IEnumerable<TestCaseData> Replays()
		{
			foreach (JToken replay in JArray.Parse(File.ReadAllText(NoWorkContentFile.ReplayPath)))
				yield return new TestCaseData(replay).SetName("NoWorkReplay_" + replay["Seed"]);
		}

		[TestCaseSource(nameof(Replays))]
		public void Same_seed_and_commands_give_the_recorded_game(JToken replay)
		{
			NoWorkContent content = NoWorkContentFile.Load();
			NoWorkRandom random = new NoWorkRandom((int)replay["Seed"]);
			NoWorkSession session = new NoWorkSession(content, NoWorkState.CreateNew(content), random);
			string lastText = "";
			session.Noticed += notice => lastText = notice.Text.Length > 0 ? notice.Text : lastText;

			int index = 0;
			int compared = 0;
			foreach (JToken check in replay["Checks"])
			{
				foreach (string command in ((string)check[0]).Split(' '))
					Execute(session, command, (double)replay["Step"]);
				string where = $"확인 {index}, 집 {session.State.House}, {session.State.Time:0.00}초";
				compared += AssertSame(check[1], Describe(session, random, lastText), where);
				index++;
			}
			Assert.That(session.State.House, Is.EqualTo((int)replay["Moves"]));
			TestContext.WriteLine($"확인 {index}번, 값 {compared}개 같음");
		}

		private static void Execute(NoWorkSession session, string command, double step)
		{
			string argument = command.Substring(1).TrimStart(':');
			switch (command[0])
			{
				case 'A':
					for (int i = 0; i < int.Parse(argument); i++)
						session.Advance(step);
					break;
				case 'T':
					Assert.That(session.Tap(), Is.True);
					break;
				case 'B':
					// 모자라서 못 사는 조작도 섞여 있음. 결과는 상태로 대조
					session.TryBuy(Parse<NoWorkUpgradeKind>(argument));
					break;
				case 'G':
					Assert.That(session.Release(int.Parse(argument)), Is.True);
					break;
				case 'P':
					Assert.That(session.Polish(int.Parse(argument)), Is.True);
					break;
				case 'O':
					Assert.That(session.OpenParcel(), Is.True);
					break;
				case 'S':
					Assert.That(session.Spin(), Is.True);
					break;
				case 'C':
					Assert.That(session.TakePot(), Is.True);
					break;
				case 'M':
					Assert.That(session.TryStartMove(), Is.True);
					break;
				case '?':
					Assert.That(string.Join(",", session.State.Offers), Is.EqualTo(argument));
					break;
				case 'K':
					Assert.That(session.ChoosePerk(Parse<NoWorkPerkKind>(argument)), Is.True);
					break;
				case 'W':
					Assert.That(session.StopAlarm(), Is.True);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(command), command, "모르는 조작");
			}
		}

		private static object[] Describe(NoWorkSession session, NoWorkRandom random, string lastText)
		{
			NoWorkState state = session.State;
			NoWorkRoulette roulette = state.Roulette;
			return new object[]
			{
				random.State, state.House, state.Made, state.Sold, state.Taps, state.WorkDays, state.BustCount,
				state.Days, state.Best, state.Time, state.Combo, Math.Max(0, state.ComboLeft), state.Heat, state.FeverLeft, state.SuperLeft, state.SuperHeat, state.AutoTapCharge, state.NextParcelIn,
				state.Parcel == null ? -1 : state.Parcel.Age, state.Parcel == null ? 0 : state.Parcel.Spot.X,
				roulette == null ? "" : ROULETTE_PHASES[roulette.Phase], roulette?.Pot ?? 0, roulette?.Spins ?? 0, roulette?.Time ?? 0, roulette?.IdleTime ?? 0, roulette?.Result ?? 0,
				Levels<NoWorkUpgradeKind>(state.LevelOf), Levels<NoWorkPerkKind>(state.LevelOf),
				lastText, session.Captions.Days, session.Format.Hours(session.Formulas.HoursPerTap),
				state.Jobs.Select(DescribeJob).ToArray(),
			};
		}

		private static object[] DescribeJob(NoWorkJob job) => new object[]
		{
			JOB_PHASES[job.Phase], job.Title, job.Line, CAT_VISITS[job.Cat], job.HasSequel, job.IsBig, job.Retries,
			job.Time, job.Length, job.Multiplier, job.Polish, job.BaseDays, job.Gain,
		};

		private static string Levels<TKind>(Func<TKind, int> levelOf) where TKind : Enum =>
			string.Join(" ", Enum.GetValues(typeof(TKind)).Cast<TKind>().Where(kind => levelOf(kind) > 0).Select(kind => kind.ToString() + levelOf(kind)));

		private static TKind Parse<TKind>(string name) where TKind : struct => (TKind)Enum.Parse(typeof(TKind), name);

		private static int AssertSame(JToken expected, object[] actual, string where)
		{
			Assert.That(actual.Length, Is.EqualTo(expected.Count()), where);
			int compared = 0;
			for (int i = 0; i < actual.Length; i++)
			{
				string label = $"{where}, 값 {i}";
				if (actual[i] is object[] inner)
				{
					compared += AssertSame(expected[i], inner, label);
					continue;
				}
				if (actual[i] is string text)
					Assert.That(text, Is.EqualTo((string)expected[i]), label);
				else if (actual[i] is bool flag)
					Assert.That(flag, Is.EqualTo((bool)expected[i]), label);
				else
					AssertNumber((double)expected[i], Convert.ToDouble(actual[i]), label);
				compared++;
			}
			return compared;
		}

		private static void AssertNumber(double expected, double actual, string where) =>
			Assert.That(actual, Is.EqualTo(expected).Within(Math.Max(1, Math.Abs(expected)) * RELATIVE_TOLERANCE), where);
	}
}
