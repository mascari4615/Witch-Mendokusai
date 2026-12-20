using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>한 경기의 입력 전부. 같은 입력이면 기록도 같음 (경기 안에 난수 없음)</summary>
	public class LeagueMatchSetup
	{
		public LeagueRuleSettings Rules = new();
		public List<LeagueEntry> Home = new();
		public List<LeagueEntry> Away = new();

		/// <summary>시작할 수 없는 편성이면 이유와 함께 예외</summary>
		public void Validate()
		{
			ValidateTeam(Home, nameof(Home));
			ValidateTeam(Away, nameof(Away));
		}

		private void ValidateTeam(List<LeagueEntry> team, string teamName)
		{
			if (team.Count != Rules.TeamSize)
			{
				throw new InvalidOperationException($"{teamName} 출전 {team.Count}명. {Rules.TeamSize}명이어야 함");
			}

			HashSet<LeagueSlot> usedSlots = new();
			foreach (LeagueEntry entry in team)
			{
				string fighterName = entry.Fighter.Name;
				if (entry.Slot.Column < 0 || entry.Slot.Column >= LeagueSlot.COLUMN_COUNT)
				{
					throw new InvalidOperationException($"{teamName} {fighterName} 의 자리 {entry.Slot.Column} 이 범위 밖");
				}
				if (usedSlots.Add(entry.Slot) == false)
				{
					throw new InvalidOperationException($"{teamName} {fighterName} 의 자리가 다른 선수와 겹침");
				}
				if (entry.Fighter.MaxHealth <= 0 || entry.Fighter.Speed <= 0)
				{
					throw new InvalidOperationException($"{teamName} {fighterName} 의 체력이나 속도가 0 이하");
				}
				if (entry.Plan.Rows.Count > Rules.MaxPlanRows)
				{
					throw new InvalidOperationException($"{teamName} {fighterName} 의 작전이 {Rules.MaxPlanRows}줄을 넘음");
				}
				foreach (LeaguePlanRow row in entry.Plan.Rows)
				{
					if (row.SkillIndex < 0 || row.SkillIndex >= entry.Fighter.Skills.Count)
					{
						throw new InvalidOperationException($"{teamName} {fighterName} 의 작전이 없는 기술 {row.SkillIndex} 을 가리킴");
					}
				}
			}
		}
	}
}
