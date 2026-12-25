using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>강화 한 칸. 그림, 이름, 단계. 지금 살 수 있으면 오른쪽 위에 금색 세모</summary>
	public class UpgradeCell : VisualElement
	{
		private const string USS_CLASS = "wm-upgrade-cell";
		private const string USS_SELECTED = "wm-upgrade-cell--selected";
		private const string USS_BUYABLE = "wm-upgrade-cell--buyable";
		private const string USS_UNAFFORDABLE = "wm-upgrade-cell--unaffordable";

		private readonly UpgradeBar bar = new();

		public UpgradeData Upgrade { get; }

		public UpgradeCell(UpgradeData upgrade)
		{
			Upgrade = upgrade;
			AddToClassList(USS_CLASS);
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(WMWindow.NAV_CLASS);
			focusable = true;

			MenuWindow.Part(this, "wm-upgrade-cell__icon").style.backgroundImage = new StyleBackground(upgrade.Sprite);
			MenuWindow.Text(this, "wm-upgrade-cell__name").text = upgrade.DisplayName;
			Add(bar);
			MenuWindow.Part(this, "wm-upgrade-cell__mark");
		}

		public void Refresh(int nyang)
		{
			bar.Show(Upgrade);
			bool isAffordable = Upgrade.IsMaxLevel == false && Upgrade.PricePerLevel[Upgrade.CurLevel] <= nyang;
			EnableInClassList(USS_BUYABLE, isAffordable);
			EnableInClassList(USS_UNAFFORDABLE, isAffordable == false && Upgrade.IsMaxLevel == false);
		}

		public void SetSelected(bool selected) => EnableInClassList(USS_SELECTED, selected);
	}
}
