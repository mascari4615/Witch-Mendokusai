using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 처음 만든 시험판에서 떠 둔 판 기록을 같은 씨앗, 같은 조작으로 다시 돌려 대조.
	/// 유닛 19명, 증강 15종, 승리와 패배가 모두 들어 있음. 규칙이나 수치를 일부러 바꾸면 이 기록도 다시 뜸
	/// </summary>
	public class AugmentDefenseReplayTests
	{
		private const double TOLERANCE = 1e-6;

		private static IEnumerable<TestCaseData> Replays()
		{
			string path = Environment.GetEnvironmentVariable("AUGMENT_DEFENSE_REPLAYS") ?? AugmentDefenseContentFile.ReplayPath;
			foreach (JToken replay in JArray.Parse(File.ReadAllText(path)))
				yield return new TestCaseData(replay).SetName("Replay_" + replay["Seed"]);
		}

		[TestCaseSource(nameof(Replays))]
		public void Same_seed_and_commands_give_the_recorded_run(JToken replay)
		{
			AugmentDefenseContent content = AugmentDefenseContentFile.Load();
			content.Rules.StartGold = (int)replay["StartGold"];
			AugmentDefenseRun run = new AugmentDefenseRun(content, (int)replay["Seed"]);

			int index = 0;
			foreach (JToken entry in replay["Log"])
			{
				string command = (string)entry[0];
				double[] numbers = entry[1].Select(argument => double.TryParse((string)argument, out double number) ? number : 0).ToArray();
				string where = $"{index}번째 {command} {entry[1].ToString(Newtonsoft.Json.Formatting.None)}, 라운드 {run.Wave}";
				bool result = Execute(run, command, (string)entry[1].FirstOrDefault(), numbers);
				Assert.That(result, Is.EqualTo((bool)entry[2]), where);
				AssertState(entry[3], Describe(run), where);
				index++;
			}
			Assert.That(run.IsOver, Is.True);
		}

		private static bool Execute(AugmentDefenseRun run, string command, string name, double[] numbers)
		{
			switch (command)
			{
				case "Step":
					for (int i = 0; i < numbers[0]; i++)
						run.Step(numbers[1]);
					return true;
				case "Buy":
					return run.TryBuy((int)numbers[0]);
				case "Reroll":
					return run.TryReroll();
				case "Cancel":
					return run.TryCancelPending();
				case "Merge":
					return run.TryMerge((int)numbers[0], (int)numbers[1]);
				case "Deploy":
					return run.TryPlaceUnit((int)numbers[0], numbers[1], numbers[2], (int)numbers[3]);
				case "Sell":
					return run.TrySell((int)numbers[0]);
				case "Lock":
					run.ToggleShopLock();
					return true;
				case "Terrain":
					return run.TryPlaceTerrain(run.Content.Terrain(name), numbers[1], numbers[2], (int)numbers[3]);
				case "RemoveTerrain":
					return run.TryRemoveTerrain((int)numbers[0]);
				case "Start":
					return run.TryStartWave();
				case "Augment":
					return run.TryChooseAugment((AugmentDefenseAugmentKind)Enum.Parse(typeof(AugmentDefenseAugmentKind), name));
				case "Reward":
					return run.TryChooseReward((int)numbers[0]);
				default:
					throw new ArgumentOutOfRangeException(nameof(command), command, "모르는 명령");
			}
		}

		private static object[] Describe(AugmentDefenseRun run)
		{
			IReadOnlyList<AugmentDefenseEnemy> enemies = run.Battle.Enemies;
			IReadOnlyList<AugmentDefenseUnit> units = run.Board.Units;
			return new object[]
			{
				run.Phase.ToString(), run.Wave, run.Gold, run.Lives, run.Kills, enemies.Count,
				enemies.Sum(enemy => enemy.Traveled), enemies.Sum(enemy => enemy.Health),
				enemies.Sum(enemy => enemy.Slow + enemy.Freeze + Math.Max(0, enemy.Burn)),
				units.Sum(unit => unit.RoundDamage), units.Sum(unit => unit.Shots), units.Sum(unit => unit.SkillCasts), units.Sum(unit => unit.Cooldown),
				run.Battle.ZoneCount,
				string.Join(",", run.Shop.Offers.Select(offer => offer?.Id ?? "")),
				string.Join(",", run.Rewards.Where(reward => reward.Unit != null).Select(reward => reward.Unit.Id)),
				string.Join(",", run.AugmentChoices.Select(augment => augment.Kind)),
			};
		}

		private static void AssertState(JToken expected, object[] actual, string where)
		{
			for (int i = 0; i < actual.Length; i++)
			{
				if (actual[i] is string text)
					Assert.That(text, Is.EqualTo((string)expected[i]), $"{where}, 값 {i}");
				else
					Assert.That(Convert.ToDouble(actual[i]), Is.EqualTo((double)expected[i]).Within(TOLERANCE), $"{where}, 값 {i}");
			}
		}
	}
}
