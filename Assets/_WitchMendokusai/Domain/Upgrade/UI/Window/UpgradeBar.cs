using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>강화 단계 칸. 한 칸이 한 단계, 다 차면 색이 바뀜</summary>
	public class UpgradeBar : VisualElement
	{
		private const string USS_CLASS = "wm-upgrade-bar";
		private const string USS_FULL = "wm-upgrade-bar--full";
		private const string USS_FILLED = "wm-upgrade-bar__step--filled";

		private readonly List<VisualElement> steps = new();

		public UpgradeBar()
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_CLASS);
		}

		public void Show(UpgradeData upgrade)
		{
			for (int i = steps.Count; i < upgrade.MaxLevel; i++)
				steps.Add(MenuWindow.Part(this, "wm-upgrade-bar__step"));
			for (int i = 0; i < steps.Count; i++)
			{
				steps[i].style.display = i < upgrade.MaxLevel ? DisplayStyle.Flex : DisplayStyle.None;
				steps[i].EnableInClassList(USS_FILLED, i < upgrade.CurLevel);
			}
			EnableInClassList(USS_FULL, upgrade.IsMaxLevel);
		}
	}
}
