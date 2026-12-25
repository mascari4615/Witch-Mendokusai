using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>제약 표의 한 칸 (묶음 한 줄의 한 단계). 켜지면 밝은 판, 잠기면 자물쇠, 켜고 깬 적 있으면 체크</summary>
	public class DungeonConstraintCell : Button
	{
		private const string USS_CLASS = "wm-constraints-cell";

		public DungeonConstraint Constraint { get; }

		public DungeonConstraintCell(DungeonConstraint constraint, Action<DungeonConstraintCell> onToggle)
		{
			Constraint = constraint;
			clicked += () => onToggle(this);
			AddToClassList("wm-menu-sub-action");
			AddToClassList(USS_CLASS);
			AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Part(this, "wm-entrance__lock");
			string effect = DungeonConstraintEffectText.Compact(constraint);
			MenuWindow.Text(this, USS_CLASS + "__effect").text = string.IsNullOrEmpty(effect) ? constraint.Name : effect;
			MenuWindow.Part(this, USS_CLASS + "__check");
		}

		public void Refresh(bool isOn, bool isUnlocked, bool isCleared)
		{
			EnableInClassList(DungeonEntrancePanel.CHOSEN_CLASS, isOn);
			EnableInClassList(USS_CLASS + "--locked", isUnlocked == false);
			EnableInClassList(USS_CLASS + "--cleared", isCleared);
		}
	}
}
