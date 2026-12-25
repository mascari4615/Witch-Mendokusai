using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>입장 창 칸의 툴팁. 마우스를 올리면 마우스 옆, 방향 키로 고르면 칸 옆</summary>
	public static class DungeonEntranceTip
	{
		/// <param name="createData">보일 때마다 부름. null 이면 툴팁 없음</param>
		public static void Attach(VisualElement element, Func<SlotData> createData)
		{
			element.RegisterCallback<PointerEnterEvent>(_ => element.GetUIServices()?.Tooltip?.Show(createData(), owner: element));
			element.RegisterCallback<PointerLeaveEvent>(_ => element.GetUIServices()?.Tooltip?.Hide());
			element.RegisterCallback<FocusInEvent>(_ => element.GetUIServices()?.Tooltip?.ShowAnchoredOutsideRect(createData(), ScreenRectOf(element)));
			element.RegisterCallback<FocusOutEvent>(_ => element.GetUIServices()?.Tooltip?.Hide());
		}

		public static SlotData Create(string title, string description)
		{
			SlotData data = new();
			data.SetData(null, title, description);
			return data;
		}

		// 화면 좌표는 왼쪽 아래가 원점
		private static Rect ScreenRectOf(VisualElement element)
		{
			Rect bound = element.worldBound;
			float scale = Screen.height / element.panel.visualTree.layout.height;
			return new Rect(bound.x * scale, Screen.height - bound.yMax * scale, bound.width * scale, bound.height * scale);
		}
	}
}
