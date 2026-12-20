using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace WitchMendokusai.Tests
{
	/// <summary>시제품 대조 자료의 글자 형식. 선수 한 명은 "능력치;기술;작전", 이름 없이 번호만</summary>
	internal static class LeagueParityText
	{
		/// <summary>이 폴더의 자료 파일. 환경 변수로 더 큰 자료를 줄 수 있음</summary>
		public static string DataPath(string fileName, string overrideVariable, [CallerFilePath] string sourcePath = "")
		{
			string external = System.Environment.GetEnvironmentVariable(overrideVariable);
			return string.IsNullOrEmpty(external) ? Path.Combine(Path.GetDirectoryName(sourcePath), fileName) : external;
		}

		public static LeagueEntry ParseEntry(string text)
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
			LeaguePlan plan = new() { BasicTarget = (LeagueTargetPriority)numbers[9], Rows = ParseRows(sections[2]) };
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

		public static List<LeaguePlanRow> ParseRows(string text) =>
			text.Length == 0 ? new List<LeaguePlanRow>() : text.Split('/').Select(ParseRow).ToList();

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

		public static string FormatRows(IEnumerable<LeaguePlanRow> rows) =>
			string.Join("/", rows.Select(row => $"{row.SkillIndex},{(int)row.Condition},{row.Threshold},{(int)row.Target}"));

		public static string Hash(string text)
		{
			using SHA256 sha = SHA256.Create();
			return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(value => value.ToString("x2")));
		}
	}
}
