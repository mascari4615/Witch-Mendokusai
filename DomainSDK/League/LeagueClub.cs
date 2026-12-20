using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>
	/// 팀 운영 규칙. 한 주는 훈련과 파견 계획, 준비 주간 보내기, 경기 하나로 이어짐.
	/// 화면은 Can 으로 시작하는 값으로 단추를 켜고 끔. 못 하는 일을 부르면 예외
	/// </summary>
	public sealed class LeagueClub
	{
		private readonly LeagueCatalog catalog;

		public LeagueClubState State { get; }
		public string TeamName { get; }
		public LeagueCatalog Catalog => catalog;
		/// <summary>이번 대회 상대. 라운드 순서</summary>
		public IReadOnlyList<LeagueOpponent> Opponents { get; private set; }

		public LeagueClub(LeagueCatalog catalog, LeagueClubState state, string teamName)
		{
			this.catalog = catalog;
			State = state;
			TeamName = teamName;
			Opponents = CurrentOpponents();
		}

		public static LeagueClubState CreateState(LeagueCatalog catalog) => new()
		{
			Funds = catalog.ClubRules.StartingFunds,
			Roster = catalog.StartingLineup.Select(slot => CreateMember(catalog, slot.FighterKey)).ToList(),
			Lineup = catalog.StartingLineup.Select(slot => slot.Clone()).ToList(),
		};

		/// <summary>지금 명부와 규칙으로 이어서 할 수 있는 세이브인지. 명부에서 빠진 선수가 있으면 아님</summary>
		public static bool CanLoad(LeagueCatalog catalog, LeagueClubState state)
		{
			bool knowsEveryone = state.Roster.All(member => catalog.Contains(member.FighterKey))
				&& state.ScoutReports.All(report => catalog.Contains(report.FighterKey));
			return knowsEveryone
				&& state.Lineup.Count == catalog.MatchRules.TeamSize
				&& state.Lineup.All(slot => state.Roster.Exists(member => member.FighterKey == slot.FighterKey))
				&& state.Roster.All(member => IsPlanUsable(catalog, member.FighterKey, member.Plan))
				&& state.SavedPlans.All(saved => IsSavedPlanUsable(catalog, saved))
				&& state.Round <= catalog.RegionalOpponents.Count;
		}

		private static bool IsSavedPlanUsable(LeagueCatalog catalog, LeagueSavedPlan saved) =>
			saved.Lineup.Count == saved.Plans.Count
			&& saved.Lineup.Zip(saved.Plans, (slot, plan) => catalog.Contains(slot.FighterKey) && IsPlanUsable(catalog, slot.FighterKey, plan)).All(isUsable => isUsable);

		private static bool IsPlanUsable(LeagueCatalog catalog, string fighterKey, LeaguePlan plan) =>
			plan.Rows.All(row => row.SkillIndex < catalog.Find(fighterKey).Fighter.Skills.Count);

		// 선수

		public LeagueMember MemberOf(string fighterKey) =>
			State.Roster.Find(member => member.FighterKey == fighterKey)
			?? throw new InvalidOperationException($"소속이 아닌 선수 '{fighterKey}'");

		public bool Owns(string fighterKey) => State.Roster.Exists(member => member.FighterKey == fighterKey);

		public int LevelOf(LeagueMember member) => member.Experience / catalog.ClubRules.ExperiencePerLevel;

		/// <summary>훈련과 레벨로 더해지는 값. 상한까지</summary>
		public LeagueGrowth GrowthOf(LeagueMember member)
		{
			LeagueClubRules rules = catalog.ClubRules;
			int level = LevelOf(member);
			return new LeagueGrowth
			{
				Attack = Math.Min(rules.GrowthLimit.Attack, member.Training.Attack + level * rules.AttackPerLevel),
				Defense = Math.Min(rules.GrowthLimit.Defense, member.Training.Defense),
				MaxHealth = Math.Min(rules.GrowthLimit.MaxHealth, member.Training.MaxHealth + level * rules.HealthPerLevel),
				Speed = Math.Min(rules.GrowthLimit.Speed, member.Training.Speed),
			};
		}

		/// <summary>성장까지 더한 실제 출전 능력치</summary>
		public LeagueFighter FighterOf(LeagueMember member)
		{
			LeagueFighter source = catalog.Find(member.FighterKey).Fighter;
			LeagueGrowth growth = GrowthOf(member);
			return new LeagueFighter
			{
				Name = source.Name,
				Element = source.Element,
				Role = source.Role,
				MaxHealth = source.MaxHealth + growth.MaxHealth,
				Attack = source.Attack + growth.Attack,
				Defense = source.Defense + growth.Defense,
				Speed = source.Speed + growth.Speed,
				Status = source.Status,
				Skills = source.Skills,
			};
		}

		// 편성과 작전

		public bool IsDeployed(string fighterKey) => State.Lineup.Exists(slot => slot.FighterKey == fighterKey);

		/// <summary>
		/// 선수를 자리에 놓음. 자리에 누가 있으면 서로 바꿈.
		/// 벤치 선수를 빈 자리에 놓을 수는 없음 (선발 수가 늘어남)
		/// </summary>
		public bool CanPlace(string fighterKey, LeagueSlot slot) =>
			Owns(fighterKey) && (IsDeployed(fighterKey) || State.Lineup.Exists(candidate => candidate.Slot.Equals(slot)));

		public void Place(string fighterKey, LeagueSlot slot)
		{
			Require(CanPlace(fighterKey, slot), "그 자리에 놓을 수 없음");
			LeagueLineupSlot moving = State.Lineup.Find(candidate => candidate.FighterKey == fighterKey);
			LeagueLineupSlot occupant = State.Lineup.Find(candidate => candidate.Slot.Equals(slot));
			if (moving == null)
			{
				occupant.FighterKey = fighterKey;
				return;
			}
			if (occupant != null)
			{
				occupant.Slot = moving.Slot;
			}
			moving.Slot = slot;
		}

		public void SetPlan(string fighterKey, LeaguePlan plan)
		{
			Require(plan.Rows.Count <= catalog.MatchRules.MaxPlanRows, "작전 줄이 너무 많음");
			MemberOf(fighterKey).Plan = plan.Clone();
		}

		public bool CanSavePlan => State.SavedPlans.Count < catalog.ClubRules.SavedPlanLimit;

		public void SavePlan(string planName)
		{
			Require(CanSavePlan, "보관한 편성이 가득 참");
			State.SavedPlans.Add(new LeagueSavedPlan
			{
				Name = planName,
				Lineup = State.Lineup.Select(slot => slot.Clone()).ToList(),
				Plans = State.Lineup.Select(slot => MemberOf(slot.FighterKey).Plan.Clone()).ToList(),
			});
		}

		public void ApplyPlan(LeagueSavedPlan saved)
		{
			State.Lineup = saved.Lineup.Select(slot => slot.Clone()).ToList();
			for (int i = 0; i < saved.Lineup.Count; i++)
			{
				SetPlan(saved.Lineup[i].FighterKey, saved.Plans[i]);
			}
		}

		public void RemovePlan(LeagueSavedPlan saved) => State.SavedPlans.Remove(saved);

		// 한 주

		public bool IsCompetitionOver => State.Round >= Opponents.Count;
		public bool CanPlanWeek => IsCompetitionOver == false && State.IsWeekPrepared == false;

		public void SetFocus(string fighterKey, LeagueTrainingFocus focus)
		{
			Require(CanPlanWeek, "이번 주 훈련은 이미 처리함");
			MemberOf(fighterKey).Focus = focus;
		}

		public bool CanScout(LeagueRole role) => CanPlanWeek && CandidatesOf(role).Count > 0;

		public void SendScout(LeagueRole role)
		{
			Require(CanScout(role), "파견할 수 없음");
			State.IsScouting = true;
			State.ScoutRole = role;
		}

		public void RecallScout()
		{
			Require(CanPlanWeek, "이번 주 파견은 이미 처리함");
			State.IsScouting = false;
		}

		/// <summary>훈련을 한꺼번에 적용하고 스카우트 보고를 받음. 경기마다 한 번</summary>
		public LeagueWeekReport PrepareWeek()
		{
			Require(CanPlanWeek, "이번 주는 이미 준비함");
			LeagueWeekReport report = new() { Week = State.Week };
			foreach (LeagueMember member in State.Roster)
			{
				int amount = catalog.ClubRules.Training[member.Focus];
				member.Training = member.Training.With(member.Focus, amount);
				report.Training.Add(new LeagueTrainingResult { FighterKey = member.FighterKey, Focus = member.Focus, Amount = amount });
			}
			if (State.IsScouting)
			{
				report.FoundFighterKeys = FindCandidates(State.ScoutRole);
				State.ScoutReports.RemoveAll(known => report.FoundFighterKeys.Contains(known.FighterKey));
				int expiresWeek = State.Week + catalog.ClubRules.ReportLifetimeWeeks;
				State.ScoutReports.AddRange(report.FoundFighterKeys.Select(key => new LeagueScoutReport { FighterKey = key, ExpiresWeek = expiresWeek }));
				State.IsScouting = false;
			}
			State.LastWeek = report;
			State.IsWeekPrepared = true;
			return report;
		}

		private List<string> CandidatesOf(LeagueRole role) => catalog.Fighters
			.Where(source => source.Fighter.Role == role && Owns(source.Key) == false)
			.Select(source => source.Key)
			.ToList();

		// 난수 없이 시즌, 주, 역할로 정해짐. 다시 불러와도 같은 후보가 나옴
		private List<string> FindCandidates(LeagueRole role)
		{
			List<string> pool = CandidatesOf(role);
			LeagueClubRules rules = catalog.ClubRules;
			int count = Math.Min(pool.Count, rules.MinScouted + (State.Season + State.Week + (int)role) % rules.ScoutedVariation);
			int offset = pool.Count == 0 ? 0 : (State.Week - 1 + (State.Season - 1) * 2 + (int)role) % pool.Count;
			return pool.Skip(offset).Concat(pool.Take(offset)).Take(count).ToList();
		}

		public bool CanRecruit(string fighterKey) =>
			IsCompetitionOver == false
			&& State.HasRecruitedThisWeek == false
			&& State.Roster.Count < catalog.ClubRules.RosterLimit
			&& State.ScoutReports.Exists(report => report.FighterKey == fighterKey)
			&& State.Funds >= catalog.Find(fighterKey).RecruitCost;

		public void Recruit(string fighterKey)
		{
			Require(CanRecruit(fighterKey), "영입할 수 없음");
			State.Funds -= catalog.Find(fighterKey).RecruitCost;
			State.Roster.Add(CreateMember(catalog, fighterKey));
			State.ScoutReports.RemoveAll(report => report.FighterKey == fighterKey);
			State.HasRecruitedThisWeek = true;
		}

		// 경기와 대회

		public LeagueOpponent NextOpponent => Opponents[State.Round];

		public LeagueMatchSetup CreateMatch()
		{
			Require(IsCompetitionOver == false, "남은 경기가 없음");
			return new LeagueMatchSetup
			{
				Rules = catalog.MatchRules,
				Home = State.Lineup.Select(slot =>
				{
					LeagueMember member = MemberOf(slot.FighterKey);
					return new LeagueEntry { Fighter = FighterOf(member), Slot = slot.Slot, Plan = member.Plan.Clone() };
				}).ToList(),
				Away = catalog.EntriesOf(NextOpponent),
			};
		}

		/// <summary>공식 경기 결과를 팀에 반영하고 다음 주로</summary>
		public LeagueResultSummary Settle(LeagueOutcome outcome)
		{
			Require(IsCompetitionOver == false, "남은 경기가 없음");
			LeagueClubRules rules = catalog.ClubRules;
			LeagueResultSummary summary = new()
			{
				Competition = State.Competition,
				OpponentName = NextOpponent.Name,
				Outcome = outcome,
				Reward = outcome == LeagueOutcome.HomeWin ? rules.WinReward : rules.EntryReward,
			};
			foreach (LeagueMember member in State.Roster)
			{
				member.Experience += IsDeployed(member.FighterKey) ? rules.DeployedExperience : rules.BenchExperience;
				member.Focus = LeagueTrainingFocus.Rest;
			}
			State.Results.Add(summary);
			State.Funds += summary.Reward;
			State.Round++;
			State.Week++;
			State.IsWeekPrepared = false;
			State.HasRecruitedThisWeek = false;
			State.IsScouting = false;
			State.ScoutReports.RemoveAll(report => report.ExpiresWeek < State.Week);
			return summary;
		}

		public List<LeagueStanding> Standings() => LeagueStandings.Calculate(catalog, TeamName, Opponents, State.Results);

		private int ClubRank() => Standings().Find(standing => standing.IsClub).Rank;

		public bool CanEnterUpper =>
			State.Competition == LeagueCompetition.Regional && IsCompetitionOver && ClubRank() <= catalog.ClubRules.QualifyingRank;

		public bool IsChampion => State.Competition == LeagueCompetition.Upper && IsCompetitionOver && ClubRank() == 1;

		public void EnterUpper()
		{
			Require(CanEnterUpper, "상위 결선 진출 조건을 못 채움");
			State.RegionalResults = State.Results;
			State.Results = new List<LeagueResultSummary>();
			State.Competition = LeagueCompetition.Upper;
			State.Round = 0;
			Opponents = CurrentOpponents();
		}

		public bool CanStartNextSeason => IsCompetitionOver && CanEnterUpper == false;

		public void StartNextSeason()
		{
			Require(CanStartNextSeason, "이번 시즌 대회가 남음");
			bool enteredUpper = State.Competition == LeagueCompetition.Upper;
			State.History.Add(new LeagueSeasonHistory
			{
				Season = State.Season,
				EnteredUpper = enteredUpper,
				RegionalRank = enteredUpper ? RegionalStandings().Find(standing => standing.IsClub).Rank : ClubRank(),
				UpperRank = enteredUpper ? ClubRank() : 0,
			});
			State.Season++;
			State.Competition = LeagueCompetition.Regional;
			State.Round = 0;
			State.Results = new List<LeagueResultSummary>();
			State.RegionalResults = new List<LeagueResultSummary>();
			Opponents = CurrentOpponents();
		}

		private List<LeagueStanding> RegionalStandings() =>
			LeagueStandings.Calculate(catalog, TeamName, catalog.RegionalOpponents, State.RegionalResults);

		// 상위 결선은 같이 올라온 지역 팀이 먼저, 남는 자리는 외부 팀
		private IReadOnlyList<LeagueOpponent> CurrentOpponents()
		{
			if (State.Competition == LeagueCompetition.Regional)
			{
				return catalog.RegionalOpponents;
			}
			return RegionalStandings()
				.Where(standing => standing.IsClub == false && standing.Rank <= catalog.ClubRules.QualifyingRank)
				.OrderBy(standing => standing.OpponentIndex)
				.Select(standing => catalog.RegionalOpponents[standing.OpponentIndex])
				.Concat(catalog.UpperOpponents)
				.Take(catalog.UpperOpponents.Count)
				.ToList();
		}

		private static LeagueMember CreateMember(LeagueCatalog catalog, string fighterKey) =>
			new() { FighterKey = fighterKey, Plan = catalog.Find(fighterKey).DefaultPlan.Clone() };

		private static void Require(bool isAllowed, string reason)
		{
			if (isAllowed == false)
			{
				throw new InvalidOperationException(reason);
			}
		}
	}
}
