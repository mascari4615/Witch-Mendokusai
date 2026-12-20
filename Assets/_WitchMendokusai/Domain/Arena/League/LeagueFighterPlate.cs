using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>선수 머리 위 이름표. 체력, 충전, 걸린 상태</summary>
	public sealed class LeagueFighterPlate : VisualElement
	{
		private readonly Label health;
		private readonly VisualElement healthFill;
		private readonly List<VisualElement> charges = new();
		private readonly VisualElement statuses;
		private readonly int maxHealth;

		public LeagueFighterPlate(LeagueFighter fighter, bool isHome, int maxCharge)
		{
			maxHealth = fighter.MaxHealth;
			pickingMode = PickingMode.Ignore;
			AddToClassList("wm-league-plate");
			AddToClassList(isHome ? "wm-league--home" : "wm-league--away");

			VisualElement top = LeagueUI.Part(this, "wm-league-plate__top");
			LeagueUI.Text(top, fighter.Name, "wm-league-plate__name");
			LeagueUI.Text(top, LeagueText.Of(fighter.Element), "wm-league-element", LeagueUI.ElementClass(fighter.Element));

			VisualElement bar = LeagueUI.Part(this, "wm-league-plate__bar");
			healthFill = LeagueUI.Part(bar, "wm-league-plate__fill");
			health = LeagueUI.Text(bar, string.Empty, "wm-league-plate__health");

			VisualElement bottom = LeagueUI.Part(this, "wm-league-plate__bottom");
			for (int i = 0; i < maxCharge; i++)
			{
				charges.Add(LeagueUI.Part(bottom, "wm-league-charge"));
			}
			statuses = LeagueUI.Part(bottom, "wm-league-plate__statuses");
		}

		public void Show(LeagueFighterSnapshot snapshot)
		{
			health.text = $"{snapshot.Health} / {maxHealth}";
			healthFill.style.width = Length.Percent(100f * snapshot.Health / maxHealth);
			EnableInClassList("wm-league-plate--down", snapshot.Health <= 0);
			for (int i = 0; i < charges.Count; i++)
			{
				charges[i].EnableInClassList("wm-league-charge--on", i < snapshot.Charge);
			}

			statuses.Clear();
			if (snapshot.IsShielded)
			{
				LeagueUI.Text(statuses, "보호", "wm-league-status", "wm-league-status--shield");
			}
			foreach (LeagueStatusTurns status in snapshot.Statuses)
			{
				LeagueUI.Text(statuses, $"{LeagueText.Of(status.Kind)} {status.Turns}", "wm-league-status", LeagueUI.StatusClass(status.Kind));
			}
		}
	}
}
