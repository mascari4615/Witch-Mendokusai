using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>HUD 조각이 같이 쓰는 부품. 모양은 전부 AugmentDefense.uss 가 정하고 여기는 이름만 붙임</summary>
	public static class AugmentDefenseHudKit
	{
		/// <summary>배치용 상자. 손끝을 가리지 않아 뒤의 전장이 눌림</summary>
		public static VisualElement Box(VisualElement parent, string className)
		{
			VisualElement box = new() { pickingMode = PickingMode.Ignore };
			box.AddToClassList(className);
			parent.Add(box);
			return box;
		}

		/// <summary>바탕이 있는 판. 위에서 누른 것이 전장으로 새지 않음</summary>
		public static VisualElement Panel(VisualElement parent, string className)
		{
			VisualElement panel = Box(parent, className);
			panel.pickingMode = PickingMode.Position;
			return panel;
		}

		public static Label Text(VisualElement parent, string className, string text = "")
		{
			Label label = new(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("ad-text");
			label.AddToClassList(className);
			parent.Add(label);
			return label;
		}

		public static VisualElement Icon(VisualElement parent, string name)
		{
			VisualElement icon = Box(parent, "ad-icon");
			icon.AddToClassList($"ad-icon--{name}");
			return icon;
		}

		/// <summary>전장을 조작하는 동안 누르는 버튼. 초점을 안 받아 스페이스가 두 번 먹지 않음</summary>
		public static Button Button(VisualElement parent, string className, Action clicked)
		{
			Button button = new(clicked) { focusable = false };
			button.AddToClassList("ad-button");
			button.AddToClassList(className);
			parent.Add(button);
			return button;
		}

		public static Button IconButton(VisualElement parent, string icon, Action clicked)
		{
			Button button = Button(parent, "ad-button--icon", clicked);
			Icon(button, icon);
			return button;
		}

		/// <summary>창 안의 글 버튼. 키보드와 패드로도 옮겨 다님</summary>
		public static Button TextButton(VisualElement parent, string text, bool isPrimary, Action clicked)
		{
			Button button = Button(parent, isPrimary ? "ad-button--primary" : "ad-button--plain", clicked);
			button.focusable = true;
			Text(button, "ad-button__label", text);
			return button;
		}

		public static void Show(VisualElement element, bool isShown) =>
			element.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;

		public static string FamilyIcon(AugmentDefenseFamily family) => family.ToString().ToLowerInvariant();

		public static VisualElement AugmentArt(VisualElement parent, AugmentDefenseAugmentKind kind)
		{
			VisualElement art = Box(parent, "ad-augment-art");
			art.AddToClassList($"ad-augment-art--{kind.ToString().ToLowerInvariant()}");
			return art;
		}

		public static VisualElement SkillArt(VisualElement parent, string unitId)
		{
			VisualElement art = Box(parent, "ad-augment-art");
			art.AddToClassList($"ad-skill--{unitId}");
			return art;
		}

		/// <summary>바닥에서 차지하는 모양을 점 네모로</summary>
		public static void DrawFootprint(VisualElement parent, IReadOnlyList<AugmentDefenseCell> cells, Color color, float cellSize)
		{
			const float GAP = 1f;
			float step = cellSize + GAP;
			parent.Clear();
			int columns = 0;
			int rows = 0;
			foreach (AugmentDefenseCell cell in cells)
			{
				VisualElement dot = Box(parent, "ad-footprint__cell");
				dot.style.left = cell.Column * step;
				dot.style.top = cell.Row * step;
				dot.style.width = cellSize;
				dot.style.height = cellSize;
				dot.style.backgroundColor = color;
				columns = Mathf.Max(columns, cell.Column + 1);
				rows = Mathf.Max(rows, cell.Row + 1);
			}
			parent.style.width = columns * step;
			parent.style.height = rows * step;
		}

		public static string Stars(int level) => new('★', level);
	}
}
