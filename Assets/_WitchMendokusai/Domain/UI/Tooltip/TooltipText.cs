using UnityEngine.UIElements;
using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	/// <summary>툴팁의 이름과 설명. 그림은 마우스를 올린 칸이 이미 보여 줘서 없음. 모양은 Tooltip.uss</summary>
	public static class TooltipText
	{
		public static void AddNameAndDescription(TooltipView view, string displayName, string description)
		{
			MenuWindow.Text(view, "wm-tooltip__name").text = displayName;
			if (string.IsNullOrEmpty(description) == false)
				MenuWindow.Text(view, "wm-tooltip__description").text = description;
		}
	}
}
