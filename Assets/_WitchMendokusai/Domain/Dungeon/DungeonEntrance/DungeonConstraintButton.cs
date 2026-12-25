using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 입장 창의 제약 줄. 켠 제약의 그림과 위험도 합. 누르면 제약 층. 하나도 안 열렸으면 자물쇠
	/// 판에는 켜지고 해금된 제약만 적용 (DungeonContext.Constraints)
	/// </summary>
	public class DungeonConstraintButton : Button
	{
		private const string USS_CLASS = "wm-entrance-constraint";
		private const string USS_LOCKED = USS_CLASS + "--locked";
		private const string USS_WARNING = USS_CLASS + "--warning";
		private const int ICON_MAX = 5;

		private readonly VisualElement icons;
		private readonly Label moreLabel;
		private readonly Label riskLabel;
		private List<DungeonConstraint> selected = new();

		public DungeonConstraintButton(Action onOpen) : base(onOpen)
		{
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList("wm-menu-sub-action");
			AddToClassList(USS_CLASS);
			AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(this, USS_CLASS + "__name").text = "제약";
			icons = MenuWindow.Part(this, USS_CLASS + "__icons");
			moreLabel = MenuWindow.Text(this, USS_CLASS + "__more");
			riskLabel = MenuWindow.Text(this, USS_CLASS + "__risk");
			MenuWindow.Part(this, "wm-entrance__lock");
			MenuWindow.Part(this, "wm-menu-arrow").AddToClassList(USS_CLASS + "__arrow");
			DungeonEntranceTip.Attach(this, () => selected.Count == 0 ? null : DungeonEntranceTip.Create("켠 제약", DungeonConstraintSummary.Describe(selected)));
		}

		/// <summary>제약 없는 던전은 자리를 두고 감춤</summary>
		public void SetDungeon(Dungeon dungeon)
		{
			bool isUsed = dungeon.Constraints.Count > 0;
			style.visibility = isUsed ? Visibility.Visible : Visibility.Hidden;
			SetEnabled(isUsed);

			selected = dungeon.SelectedConstraints();
			icons.Clear();
			for (int i = 0; i < selected.Count && i < ICON_MAX; i++)
				MenuWindow.Part(icons, USS_CLASS + "__icon").style.backgroundImage = new StyleBackground(selected[i].Sprite);
			moreLabel.text = selected.Count > ICON_MAX ? "+" + (selected.Count - ICON_MAX) : string.Empty;

			int risk = DungeonConstraintRules.TotalRisk(selected);
			DungeonConstraintRewardRule rule = dungeon.ConstraintRewardRule;
			riskLabel.text = risk > 0 ? "위험도 " + risk : string.Empty;
			EnableInClassList(USS_WARNING, rule != null && rule.IsWarning(risk));
			EnableInClassList(USS_LOCKED, dungeon.UnlockedConstraints.Count == 0);
		}
	}
}
