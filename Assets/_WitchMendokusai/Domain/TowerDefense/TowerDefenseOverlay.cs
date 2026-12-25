using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 개척 화면을 덮는 판 (메뉴, 지도, 연구, 결과). 여닫기와 방향 키는 옆 판 (고른 건물) 도 같이 씀. 열리면 첫 버튼에 포커스, 방향 키는 판 안에서만 돎
	/// </summary>
	public static class TowerDefenseOverlay
	{
		public const string USS_CLASS = "wm-td-overlay";

		private const long FOCUS_DELAY_MS = 50;

		/// <summary>닫힌 채로 만듦. 뒤를 못 누르게 화면을 다 덮음</summary>
		public static VisualElement Create(string name)
		{
			VisualElement overlay = new() { name = name, pickingMode = PickingMode.Position };
			overlay.AddToClassList(USS_CLASS);
			overlay.style.display = DisplayStyle.None;
			KeepNavigationInside(overlay);
			return overlay;
		}

		/// <summary>매 프레임 불러도 여닫힐 때만 일함</summary>
		public static void SetOpen(VisualElement overlay, bool isOpen, VisualElement firstFocus)
		{
			DisplayStyle display = isOpen ? DisplayStyle.Flex : DisplayStyle.None;
			if (overlay.style.display == display)
				return;
			overlay.style.display = display;
			if (isOpen)
			{
				// 켠 프레임에는 자리가 없어 포커스가 버려짐
				overlay.schedule.Execute(() =>
				{
					if (overlay.style.display == DisplayStyle.Flex)
						firstFocus.Focus();
				}).ExecuteLater(FOCUS_DELAY_MS);
			}
			else if (overlay.focusController?.focusedElement is VisualElement focused && overlay.Contains(focused))
			{
				focused.Blur();
			}
		}

		public static void KeepNavigationInside(VisualElement overlay)
		{
			overlay.RegisterCallback<NavigationMoveEvent>(evt =>
			{
				evt.StopPropagation();
				overlay.focusController.IgnoreEvent(evt);
				List<VisualElement> targets = overlay.Query<VisualElement>()
					.Where(element => element.focusable && element.enabledInHierarchy
						&& element.resolvedStyle.display != DisplayStyle.None && element.worldBound.width > 0f)
					.ToList();
				MenuWindowSettings settings = MenuWindowSettings.Load();
				VisualElement next = WMFocusNavigation.FindNext(evt.target as VisualElement, targets, evt.direction, settings.OverlayNavOverlapTolerance, settings.OverlayNavAcrossWeight);
				if (next != null)
					WMFocusNavigation.MoveFocus(next);
			});
		}
	}
}
