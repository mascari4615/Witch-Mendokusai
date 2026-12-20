using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>리그 화면 조각 만들기. 모양은 League.uss</summary>
	public static class LeagueUI
	{
		public static VisualElement Part(VisualElement parent, params string[] classes)
		{
			VisualElement element = new() { pickingMode = PickingMode.Ignore };
			AddClasses(element, classes);
			parent.Add(element);
			return element;
		}

		public static Label Text(VisualElement parent, string text, params string[] classes)
		{
			Label label = new(text) { pickingMode = PickingMode.Ignore };
			AddClasses(label, classes);
			parent.Add(label);
			return label;
		}

		public static Button Button(VisualElement parent, string text, Action clicked, params string[] classes)
		{
			Button button = new(clicked) { text = text };
			button.AddToClassList("wm-league-button");
			AddClasses(button, classes);
			parent.Add(button);
			return button;
		}

		/// <summary>세로 스크롤. 포커스가 옮겨 가면 그 칸이 보이게 따라 움직임</summary>
		public static ScrollView Scroll(VisualElement parent, params string[] classes)
		{
			ScrollView scroll = new(ScrollViewMode.Vertical) { focusable = false };
			scroll.RegisterCallback<FocusInEvent>(evt => scroll.ScrollTo((VisualElement)evt.target));
			AddClasses(scroll, classes);
			parent.Add(scroll);
			return scroll;
		}

		public static string ElementClass(LeagueElement element) => element switch
		{
			LeagueElement.Fire => "wm-league-element--fire",
			LeagueElement.Nature => "wm-league-element--nature",
			_ => "wm-league-element--ice",
		};

		public static string StatusClass(LeagueStatusKind status) => status switch
		{
			LeagueStatusKind.Burn => "wm-league-status--burn",
			LeagueStatusKind.Poison => "wm-league-status--poison",
			_ => "wm-league-status--slow",
		};

		private static void AddClasses(VisualElement element, string[] classes)
		{
			foreach (string className in classes)
			{
				element.AddToClassList(className);
			}
		}
	}
}
