using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>생활 화면 왼쪽 분류. 하나뿐인 화면은 만들지 않음</summary>
	public class HomesteadTabBar : VisualElement
	{
		private const string USS_ACTIVE = "wm-menu-tab--active";
		private const float PICTURE_SIZE = 48f;

		private readonly List<Button> buttons = new();
		private int current;

		public HomesteadTabBar(IHomesteadPage page, Action<int> onClick)
		{
			AddToClassList("wm-hsm-tabs");
			for (int i = 0; i < page.Tabs.Count; i++)
			{
				int index = i;
				Button button = new(() => onClick(index));
				button.AddToClassList("wm-menu-tab");
				button.AddToClassList("wm-hsm-tab");
				button.AddToClassList(WMWindow.NAV_CLASS);
				MenuWindow.Part(button, "wm-menu-tab__mark");
				VisualElement frame = MenuWindow.Part(button, "wm-hsm-tab__frame");
				MenuWindow.SetPicture(MenuWindow.Part(frame, "wm-hsm-picture"), page.TabIcon(i), PICTURE_SIZE);
				MenuWindow.Text(button, "wm-menu-tab__label").text = page.Tabs[i];
				Add(button);
				buttons.Add(button);
			}
		}

		public Button ActiveButton => buttons[current];

		public void SetCurrent(int index)
		{
			current = index;
			for (int i = 0; i < buttons.Count; i++)
				buttons[i].EnableInClassList(USS_ACTIVE, i == index);
		}
	}
}
