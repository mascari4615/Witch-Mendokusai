using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>고른 유닛이나 지형의 내용과 할 수 있는 일</summary>
	public sealed class AugmentDefenseInspectPanel
	{
		private readonly AugmentDefenseHudContext context;
		private readonly VisualElement root;
		private object shown;
		private int shownLevel;
		private Button move;
		private Button merge;
		private Label price;
		private Button sell;

		public AugmentDefenseInspectPanel(VisualElement parent, AugmentDefenseHudContext context)
		{
			this.context = context;
			root = AugmentDefenseHudKit.Panel(parent, "ad-inspect");
		}

		public void Refresh()
		{
			AugmentDefenseSession session = context.Session;
			AugmentDefenseRun run = context.Run;
			object target = (object)session.SelectedUnit ?? session.SelectedTerrain;
			AugmentDefenseHudKit.Show(root, target != null);
			int level = session.SelectedUnit?.Level ?? 0;
			if (shown != target || shownLevel != level)
			{
				shown = target;
				shownLevel = level;
				root.Clear();
				if (session.SelectedUnit != null)
					BuildUnit(session.SelectedUnit);
				else if (session.SelectedTerrain != null)
					BuildTerrain(session.SelectedTerrain);
			}

			bool isBuild = run.Phase == AugmentDefensePhase.Build;
			if (session.SelectedUnit != null)
			{
				bool canMove = isBuild || (run.Phase == AugmentDefensePhase.Wave && run.RepositionsLeft > 0);
				move.EnableInClassList("ad-button--off", canMove == false);
				AugmentDefenseHudKit.Show(merge, session.MergePartner(session.SelectedUnit) != null);
				sell.EnableInClassList("ad-button--off", isBuild == false);
				price.text = run.SellPrice(session.SelectedUnit).ToString();
			}
			else if (session.SelectedTerrain != null)
			{
				sell.EnableInClassList("ad-button--off", isBuild == false);
			}
		}

		private void BuildUnit(AugmentDefenseUnit unit)
		{
			AugmentDefenseUnitDefinition definition = unit.Definition;
			Color family = context.Settings.Family(definition.Family);
			VisualElement head = AugmentDefenseHudKit.Box(root, "ad-inspect__head");
			VisualElement portrait = AugmentDefenseHudKit.Box(head, "ad-inspect__portrait");
			portrait.style.backgroundImage = new StyleBackground(context.Settings.UnitSprite(definition.Id));
			portrait.style.borderBottomColor = family;
			VisualElement names = AugmentDefenseHudKit.Box(head, "ad-inspect__names");
			AugmentDefenseHudKit.Text(names, "ad-inspect__name", definition.Name);
			AugmentDefenseHudKit.Text(names, "ad-inspect__stars", AugmentDefenseHudKit.Stars(unit.Level));

			VisualElement skill = AugmentDefenseHudKit.Box(root, "ad-inspect__skill");
			AugmentDefenseHudKit.SkillArt(skill, definition.Id);
			VisualElement words = AugmentDefenseHudKit.Box(skill, "ad-inspect__words");
			AugmentDefenseHudKit.Text(words, "ad-inspect__skill-name", definition.Skill.Name);
			AugmentDefenseHudKit.Text(words, "ad-inspect__description", definition.Skill.Description);

			VisualElement actions = AugmentDefenseHudKit.Box(root, "ad-inspect__actions");
			move = AugmentDefenseHudKit.IconButton(actions, "move", () => context.Session.TryPickUp(unit));
			context.Card.Attach(move, () => new AugmentDefenseInfoCard.Content
			{
				Title = "옮기기",
				Description = context.Run.Phase == AugmentDefensePhase.Wave ? $"전투 중에는 {context.Run.RepositionsLeft}번 남음" : "",
			});
			merge = AugmentDefenseHudKit.IconButton(actions, "merge", () => context.Session.TryMergeIntoSelected());
			context.Card.Attach(merge, () => new AugmentDefenseInfoCard.Content { Title = "합치기", Description = "같은 유닛 하나를 이 자리로 합쳐 2성으로" });
			sell = AugmentDefenseHudKit.Button(actions, "ad-button--sell", () => context.Session.TrySellSelected());
			AugmentDefenseHudKit.Icon(sell, "sell");
			price = AugmentDefenseHudKit.Text(sell, "ad-button__label");
			context.Card.Attach(sell, () => new AugmentDefenseInfoCard.Content { Title = "내보내기", Description = "골드를 돌려받음" });
		}

		private void BuildTerrain(AugmentDefenseTerrain terrain)
		{
			AugmentDefenseHudKit.Text(root, "ad-inspect__name", terrain.Definition.Name);
			VisualElement actions = AugmentDefenseHudKit.Box(root, "ad-inspect__actions");
			sell = AugmentDefenseHudKit.IconButton(actions, "trash", () => context.Session.TryRemoveSelectedTerrain());
			context.Card.Attach(sell, () => new AugmentDefenseInfoCard.Content { Title = "치우기" });
		}
	}
}
