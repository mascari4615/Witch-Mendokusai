using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>방 놀이 화면이 같이 쓰는 부품. 모양은 RoomGames.uss 와 각 놀이의 uss 가 정하고 여기는 이름만 붙임</summary>
	public static class RoomHudKit
	{
		/// <summary>배치용 상자. 손끝을 가리지 않음</summary>
		public static VisualElement Box(VisualElement parent, string className)
		{
			VisualElement box = new() { pickingMode = PickingMode.Ignore };
			box.AddToClassList(className);
			parent.Add(box);
			return box;
		}

		/// <summary>바탕이 있는 판. 위에서 누른 것이 방으로 새지 않음</summary>
		public static VisualElement Panel(VisualElement parent, string className)
		{
			VisualElement panel = Box(parent, className);
			panel.pickingMode = PickingMode.Position;
			return panel;
		}

		public static Label Text(VisualElement parent, string className, string text = "")
		{
			Label label = new(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("rg-text");
			label.AddToClassList(className);
			parent.Add(label);
			return label;
		}

		public static VisualElement Image(VisualElement parent, string className, Sprite sprite)
		{
			VisualElement image = Box(parent, className);
			image.AddToClassList("rg-image");
			image.style.backgroundImage = new StyleBackground(sprite);
			return image;
		}

		/// <summary>방을 만지는 동안 누르는 버튼. 초점을 안 받아 스페이스가 두 번 먹지 않음</summary>
		public static Button Button(VisualElement parent, string className, Action clicked)
		{
			Button button = new(clicked) { focusable = false };
			button.AddToClassList("rg-button");
			button.AddToClassList(className);
			parent.Add(button);
			return button;
		}

		public static Button TextButton(VisualElement parent, string className, string text, Action clicked)
		{
			Button button = Button(parent, className, clicked);
			Text(button, "rg-button__label", text);
			return button;
		}

		public static ScrollView Scroll(VisualElement parent, string className)
		{
			ScrollView scroll = new(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
			scroll.AddToClassList("rg-scroll");
			scroll.AddToClassList(className);
			parent.Add(scroll);
			return scroll;
		}

		public static void Show(VisualElement element, bool isShown) =>
			element.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;

		/// <summary>월드 자리를 그 요소 안의 좌표로</summary>
		public static Vector2 PanelPoint(VisualElement layer, Vector3 world, Camera camera) =>
			layer.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, world, camera));

		/// <summary>화면 전체를 덮은 요소 안의 자리에서 나가는 시선</summary>
		public static Ray RayFrom(VisualElement fullScreen, Vector2 panelPosition, Camera camera)
		{
			Vector2 local = fullScreen.WorldToLocal(panelPosition);
			return camera.ViewportPointToRay(new Vector3(local.x / fullScreen.layout.width, 1f - (local.y / fullScreen.layout.height)));
		}
	}
}
