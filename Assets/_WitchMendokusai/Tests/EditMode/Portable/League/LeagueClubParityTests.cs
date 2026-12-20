using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 팀 운영을 웹 시제품과 대조. 무작위 진행 (훈련, 파견, 영입, 편성, 작전, 경기, 시즌) 을 한 걸음씩 따라가며
	/// 걸음마다 팀 상태 전체와 순위표, 다음 대진이 같은지 봄
	/// </summary>
	public class LeagueClubParityTests
	{
		private const int HASH_LENGTH = 12;

		[Test]
		public void Every_club_step_matches_the_prototype()
		{
			ILookup<string, string[]> lines = File.ReadAllLines(LeagueParityText.DataPath("league-club-parity.txt", "WM_LEAGUE_CLUB_PARITY_DATA"))
				.Select(line => line.Split('|'))
				.ToLookup(parts => parts[0], parts => parts.Skip(1).ToArray());
			LeagueCatalog catalog = new()
			{
				Fighters = lines["F"].Select(ParseFighter).ToList(),
				StartingLineup = ParseLineup(lines["S"].Single()[0]),
				RegionalOpponents = lines["R"].Select(ParseOpponent).ToList(),
				UpperOpponents = lines["U"].Select(ParseOpponent).ToList(),
			};

			int stepCount = 0;
			foreach (string[] run in lines["C"])
			{
				LeagueClub club = new(catalog, LeagueClub.CreateState(catalog), string.Empty);
				foreach (string step in run[0].Split(' '))
				{
					string[] parts = step.Split('=');
					Apply(club, parts[0]);
					string digest = Digest(club);
					Assert.That(LeagueParityText.Hash(digest).Substring(0, HASH_LENGTH), Is.EqualTo(parts[1]), $"{stepCount}번째 걸음 {parts[0]}\n{digest}");
					stepCount++;
				}
			}
			TestContext.WriteLine($"steps {stepCount}");
			Assert.That(stepCount, Is.GreaterThan(1000));
		}

		private static void Apply(LeagueClub club, string step)
		{
			string[] sections = step.Split(';');
			string[] values = sections[0].Split(',');
			switch (values[0])
			{
				case "T":
					club.SetFocus(values[1], (LeagueTrainingFocus)int.Parse(values[2]));
					break;
				case "S":
					club.SendScout((LeagueRole)int.Parse(values[1]));
					break;
				case "W":
					club.PrepareWeek();
					break;
				case "H":
					club.Recruit(values[1]);
					break;
				case "P":
					club.Place(values[1], new LeagueSlot(values[2] == "1", int.Parse(values[3])));
					break;
				case "A":
					club.SetPlan(values[1], new LeaguePlan { BasicTarget = club.MemberOf(values[1]).Plan.BasicTarget, Rows = LeagueParityText.ParseRows(sections[1]) });
					break;
				case "M":
					club.Settle(LeagueSimulator.Run(club.CreateMatch()).Outcome);
					break;
				case "X":
					club.EnterUpper();
					break;
				case "N":
					club.StartNextSeason();
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(step), step, null);
			}
		}

		private static string Digest(LeagueClub club)
		{
			LeagueClubState state = club.State;
			return string.Join("|",
				state.Season, (int)state.Competition, state.Round, state.Week, state.Funds,
				state.IsWeekPrepared ? 1 : 0, state.HasRecruitedThisWeek ? 1 : 0, state.IsScouting ? (int)state.ScoutRole : -1,
				string.Join(" ", state.Roster.Select(member => FormatMember(club, member))),
				FormatLineup(state.Lineup),
				string.Join(" ", state.ScoutReports.Select(report => $"{report.FighterKey},{report.ExpiresWeek}")),
				string.Concat(state.Results.Select(result => (int)result.Outcome)),
				string.Join(" ", club.Standings().Select(standing => $"{standing.OpponentIndex},{standing.Points},{standing.Rank}")),
				string.Join("/", club.Opponents.Select(opponent => FormatLineup(opponent.Lineup))));
		}

		private static string FormatMember(LeagueClub club, LeagueMember member)
		{
			LeagueGrowth growth = club.GrowthOf(member);
			return $"{member.FighterKey},{member.Experience},{FormatGrowth(member.Training)},{(int)member.Focus},{FormatGrowth(growth)};{LeagueParityText.FormatRows(member.Plan.Rows)}";
		}

		private static string FormatGrowth(LeagueGrowth growth) => $"{growth.Attack},{growth.Defense},{growth.MaxHealth},{growth.Speed}";

		private static string FormatLineup(IEnumerable<LeagueLineupSlot> lineup) =>
			string.Join(" ", lineup.Select(slot => $"{slot.FighterKey},{(slot.Slot.IsFront ? 1 : 0)},{slot.Slot.Column}"));

		private static LeagueCatalogFighter ParseFighter(string[] parts)
		{
			LeagueEntry entry = LeagueParityText.ParseEntry(parts[2]);
			return new LeagueCatalogFighter { Key = parts[0], RecruitCost = int.Parse(parts[1]), Fighter = entry.Fighter, DefaultPlan = entry.Plan };
		}

		private static LeagueOpponent ParseOpponent(string[] parts) => new() { Lineup = ParseLineup(parts[0]) };

		private static List<LeagueLineupSlot> ParseLineup(string text) => text.Split(' ')
			.Select(member => member.Split(','))
			.Select(values => new LeagueLineupSlot { FighterKey = values[0], Slot = new LeagueSlot(values[1] == "1", int.Parse(values[2])) })
			.ToList();
	}
}
