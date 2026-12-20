using System;

namespace WitchMendokusai
{
	/// <summary>능력치 네 가지 묶음. 훈련 한 번의 양, 쌓인 훈련, 상한에 같이 씀</summary>
	[Serializable]
	public struct LeagueGrowth
	{
		public int Attack;
		public int Defense;
		public int MaxHealth;
		public int Speed;

		public int this[LeagueTrainingFocus focus] => focus switch
		{
			LeagueTrainingFocus.Attack => Attack,
			LeagueTrainingFocus.Defense => Defense,
			LeagueTrainingFocus.MaxHealth => MaxHealth,
			LeagueTrainingFocus.Speed => Speed,
			_ => 0,
		};

		/// <summary>한 능력만 amount 만큼 더한 값. 쉬기면 그대로</summary>
		public LeagueGrowth With(LeagueTrainingFocus focus, int amount)
		{
			LeagueGrowth next = this;
			switch (focus)
			{
				case LeagueTrainingFocus.Attack:
					next.Attack += amount;
					break;
				case LeagueTrainingFocus.Defense:
					next.Defense += amount;
					break;
				case LeagueTrainingFocus.MaxHealth:
					next.MaxHealth += amount;
					break;
				case LeagueTrainingFocus.Speed:
					next.Speed += amount;
					break;
			}
			return next;
		}
	}

	/// <summary>팀 운영 수치. 게임에서는 설정 자산이 채움</summary>
	[Serializable]
	public class LeagueClubRules
	{
		public int RosterLimit = 5;
		public int StartingFunds = 100;
		public int WinReward = 30;
		// 지거나 비겼을 때도 받는 참가 보상
		public int EntryReward = 20;

		public int DeployedExperience = 10;
		public int BenchExperience = 5;
		public int ExperiencePerLevel = 20;
		public int AttackPerLevel = 1;
		public int HealthPerLevel = 3;
		public LeagueGrowth Training = new() { Attack = 3, Defense = 4, MaxHealth = 10, Speed = 1 };
		public LeagueGrowth GrowthLimit = new() { Attack = 100, Defense = 100, MaxHealth = 300, Speed = 100 };

		// 보고서는 도착한 주부터 이만큼 뒤 주까지 유효
		public int ReportLifetimeWeeks = 1;
		// 한 번 파견에서 찾는 후보 수는 MinScouted 부터 ScoutedVariation 가지로 돌아감
		public int MinScouted = 2;
		public int ScoutedVariation = 3;

		public int WinPoints = 3;
		public int DrawPoints = 1;
		// 지역 리그에서 이 순위까지 상위 결선 진출
		public int QualifyingRank = 2;
		public int SavedPlanLimit = 6;
	}
}
