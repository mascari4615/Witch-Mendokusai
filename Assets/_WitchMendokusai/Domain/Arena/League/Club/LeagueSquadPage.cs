using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>편성과 작전. 왼쪽에서 선수를 고르고, 가운데 자리에 놓고, 오른쪽에서 작전을 짬</summary>
	public sealed class LeagueSquadPage : ILeagueClubPage
	{
		private const int MAX_PERCENT = 100;

		private readonly LeagueClubView view;
		private readonly LeagueClub club;
		private readonly int thresholdStep;
		private string selectedKey;

		public LeagueSquadPage(LeagueClubView view, LeagueClub club, int thresholdStep)
		{
			this.view = view;
			this.club = club;
			this.thresholdStep = thresholdStep;
			selectedKey = club.State.Lineup[0].FighterKey;
		}

		public void Build(VisualElement body)
		{
			VisualElement columns = LeagueUI.Part(body, "wm-league-columns");
			VisualElement left = LeagueUI.Part(columns, "wm-league-columns__narrow");
			BuildRoster(LeagueClubParts.Panel(left, "선수"));
			BuildSavedPlans(LeagueClubParts.Panel(left, "보관한 편성"));
			BuildFormation(LeagueClubParts.Panel(columns, "자리", "wm-league-columns__narrow"));

			LeagueMember member = club.MemberOf(selectedKey);
			LeagueFighter fighter = club.FighterOf(member);
			BuildPlan(LeagueClubParts.Panel(columns, $"{fighter.Name} 작전", "wm-league-columns__wide", "wm-league-columns__last"), member, fighter);
		}

		private void BuildRoster(VisualElement panel)
		{
			foreach (LeagueMember member in club.State.Roster)
			{
				string key = member.FighterKey;
				LeagueFighter fighter = club.Catalog.Find(key).Fighter;
				Button button = view.AddAction(panel, $"pick-{key}", $"{fighter.Name}  {LeagueText.Of(fighter.Element)} {LeagueText.Of(fighter.Role)}", () => selectedKey = key, true, "wm-league-pick");
				view.AddPortrait(button, key, "wm-league-pick__face");
				button.EnableInClassList("wm-league-button--current", key == selectedKey);
				button.EnableInClassList("wm-league-pick--deployed", club.IsDeployed(key));
			}
			LeagueUI.Text(panel, "선수를 고르고 자리를 누르면 서로 바뀝니다", "wm-league-hint");
		}

		private void BuildSavedPlans(VisualElement panel)
		{
			foreach (LeagueSavedPlan saved in club.State.SavedPlans.ToList())
			{
				VisualElement row = LeagueUI.Part(panel, "wm-league-buttons");
				view.AddAction(row, $"plan-{saved.Name}", saved.Name, () => club.ApplyPlan(saved), true, "wm-league-button--grow");
				view.AddAction(row, $"drop-{saved.Name}", "지우기", () => club.RemovePlan(saved));
			}
			view.AddAction(panel, "save-plan", "지금 편성 보관", () => club.SavePlan(NextPlanName()), club.CanSavePlan);
		}

		// 지운 번호는 다시 씀
		private string NextPlanName()
		{
			int number = 1;
			while (club.State.SavedPlans.Exists(saved => saved.Name == $"편성 {number}"))
			{
				number++;
			}
			return $"편성 {number}";
		}

		// 무대와 같은 방향. 우리 팀은 왼쪽에서 오른쪽을 보고, 세 번째 칸이 화면 안쪽
		private void BuildFormation(VisualElement panel)
		{
			VisualElement heads = LeagueUI.Part(panel, "wm-league-formation__row");
			LeagueUI.Text(heads, "뒷줄", "wm-league-formation__head");
			LeagueUI.Text(heads, "앞줄", "wm-league-formation__head");
			for (int column = LeagueSlot.COLUMN_COUNT - 1; column >= 0; column--)
			{
				VisualElement row = LeagueUI.Part(panel, "wm-league-formation__row");
				AddSlot(row, new LeagueSlot(false, column));
				AddSlot(row, new LeagueSlot(true, column));
			}
			LeagueUI.Text(panel, "앞줄과 뒷줄은 대상 순서에만 쓰입니다", "wm-league-hint");
		}

		private void AddSlot(VisualElement row, LeagueSlot slot)
		{
			LeagueLineupSlot occupant = club.State.Lineup.Find(candidate => candidate.Slot.Equals(slot));
			string text = occupant == null ? "빈 자리" : club.Catalog.Find(occupant.FighterKey).Fighter.Name;
			Button button = view.AddAction(row, $"slot-{slot.IsFront}-{slot.Column}", text, () => club.Place(selectedKey, slot), club.CanPlace(selectedKey, slot), "wm-league-formation__slot");
			if (occupant != null)
			{
				view.AddPortrait(button, occupant.FighterKey);
				button.AddToClassList("wm-league-formation__slot--taken");
				button.EnableInClassList("wm-league-button--current", occupant.FighterKey == selectedKey);
			}
		}

		private void BuildPlan(VisualElement panel, LeagueMember member, LeagueFighter fighter)
		{
			VisualElement profile = LeagueUI.Part(panel, "wm-league-profile");
			view.AddPortrait(profile, member.FighterKey, "wm-league-portrait--large");
			VisualElement about = LeagueUI.Part(profile, "wm-league-training__about");
			LeagueUI.Text(about, LeagueText.Stats(fighter), "wm-league-line");
			foreach (LeagueSkill skill in fighter.Skills)
			{
				LeagueUI.Text(about, $"{skill.Name}: {LeagueText.Describe(skill, fighter)}", "wm-league-hint");
			}

			LeagueUI.Text(panel, "위 줄부터 살펴 조건이 맞는 첫 줄을 씁니다. 칸을 누르면 다음 값으로 바뀝니다", "wm-league-plan__guide");
			VisualElement heads = LeagueUI.Part(panel, "wm-league-plan__heads");
			LeagueUI.Text(heads, "언제", "wm-league-plan__head--condition");
			LeagueUI.Text(heads, "무엇을", "wm-league-plan__head--skill");
			LeagueUI.Text(heads, "누구에게", "wm-league-plan__head--target");

			LeaguePlan plan = member.Plan;
			for (int i = 0; i < plan.Rows.Count; i++)
			{
				BuildPlanRow(panel, plan, i, fighter);
			}

			VisualElement basic = LeagueUI.Part(panel, "wm-league-plan");
			LeagueUI.Text(basic, "맞는 줄이 없으면 기본 공격", "wm-league-plan__basic");
			AddCycle(basic, "basic-target", LeagueText.OfEnemy(plan.BasicTarget), () => plan.BasicTarget = Next(plan.BasicTarget), "wm-league-plan__target");

			VisualElement buttons = LeagueUI.Part(panel, "wm-league-buttons");
			bool canAdd = plan.Rows.Count < club.Catalog.MatchRules.MaxPlanRows;
			view.AddAction(buttons, "add-row", "줄 더하기", () => plan.Rows.Add(new LeaguePlanRow()), canAdd);
			view.AddAction(buttons, "default-plan", "처음 작전으로", () => club.SetPlan(member.FighterKey, club.Catalog.Find(member.FighterKey).DefaultPlan));
			if (club.IsCompetitionOver == false)
			{
				view.AddLink(buttons, "practice", "연습 경기", view.RequestPractice, "wm-league-button--main");
			}
		}

		private void BuildPlanRow(VisualElement panel, LeaguePlan plan, int index, LeagueFighter fighter)
		{
			LeaguePlanRow row = plan.Rows[index];
			VisualElement line = LeagueUI.Part(panel, "wm-league-plan");
			LeagueUI.Text(line, (index + 1).ToString(), "wm-league-plan__number");
			AddCycle(line, $"condition-{index}", LeagueText.Of(row.Condition), () => row.Condition = Next(row.Condition), "wm-league-plan__condition");

			bool usesThreshold = LeagueText.UsesThreshold(row.Condition);
			VisualElement threshold = LeagueUI.Part(line, "wm-league-plan__threshold");
			threshold.style.visibility = usesThreshold ? Visibility.Visible : Visibility.Hidden;
			view.AddAction(threshold, $"less-{index}", "-", () => row.Threshold = Math.Max(0, row.Threshold - thresholdStep), usesThreshold, "wm-league-button--small");
			LeagueUI.Text(threshold, $"{row.Threshold}%", "wm-league-plan__percent");
			view.AddAction(threshold, $"more-{index}", "+", () => row.Threshold = Math.Min(MAX_PERCENT, row.Threshold + thresholdStep), usesThreshold, "wm-league-button--small");

			AddCycle(line, $"skill-{index}", fighter.Skills[row.SkillIndex].Name, () => row.SkillIndex = (row.SkillIndex + 1) % fighter.Skills.Count, "wm-league-plan__skill");
			AddCycle(line, $"target-{index}", LeagueText.Of(row.Target, fighter.Skills[row.SkillIndex]), () => row.Target = Next(row.Target), "wm-league-plan__target");
			view.AddAction(line, $"up-{index}", "위로", () => Swap(plan.Rows, index, index - 1), index > 0, "wm-league-button--small");
			view.AddAction(line, $"remove-{index}", "지우기", () => plan.Rows.RemoveAt(index), true, "wm-league-button--small");
		}

		private void AddCycle(VisualElement parent, string id, string text, Action next, string widthClass) =>
			view.AddAction(parent, id, text, next, true, "wm-league-button--cycle", widthClass);

		private static TValue Next<TValue>(TValue value) where TValue : struct, Enum
		{
			TValue[] values = (TValue[])Enum.GetValues(typeof(TValue));
			return values[(Array.IndexOf(values, value) + 1) % values.Length];
		}

		private static void Swap(List<LeaguePlanRow> rows, int first, int second) =>
			(rows[first], rows[second]) = (rows[second], rows[first]);
	}
}
