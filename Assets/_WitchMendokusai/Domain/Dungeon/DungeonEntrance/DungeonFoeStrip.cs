using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 입장 창의 나오는 적 한 줄. 그림만, 이름과 시각은 툴팁.
	/// 줄보다 많으면 휠, 끌기, 방향 키로 넘기고, 더 있는 쪽 옆에 화살표
	/// </summary>
	public class DungeonFoeStrip : VisualElement
	{
		private const string USS_CLASS = "wm-entrance-foes";
		private const string USS_MORE_LEFT = USS_CLASS + "--more-left";
		private const string USS_MORE_RIGHT = USS_CLASS + "--more-right";
		private const string USS_FOE = "wm-entrance-foe";
		private const float PICTURE_SIZE = 60f;
		private const float SECONDS_PER_MINUTE = 60f;
		private const float DRAG_THRESHOLD = 6f;
		private const float EDGE_TOLERANCE = 1f;
		private const int NO_POINTER = -1;

		private readonly ScrollView scroll;
		private readonly List<VisualElement> tiles = new();
		private int dragPointer = NO_POINTER;
		private float dragX;

		public IReadOnlyList<VisualElement> Tiles => tiles;

		public DungeonFoeStrip()
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_CLASS);
			scroll = new ScrollView(ScrollViewMode.Horizontal)
			{
				horizontalScrollerVisibility = ScrollerVisibility.Hidden,
				verticalScrollerVisibility = ScrollerVisibility.Hidden,
			};
			scroll.AddToClassList(USS_CLASS + "__scroll");
			Add(scroll);
			AddArrow("--left");
			AddArrow("--right");

			scroll.horizontalScroller.valueChanged += _ => RefreshArrows();
			scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => RefreshArrows());
			scroll.RegisterCallback<PointerDownEvent>(OnPointerDown);
			scroll.RegisterCallback<PointerMoveEvent>(OnPointerMove);
			scroll.RegisterCallback<PointerUpEvent>(evt => EndDrag(evt.pointerId));
			scroll.RegisterCallback<PointerCaptureOutEvent>(_ => dragPointer = NO_POINTER);
		}

		private void AddArrow(string side)
		{
			VisualElement arrow = MenuWindow.Part(this, "wm-menu-arrow");
			arrow.AddToClassList(USS_CLASS + "__arrow");
			arrow.AddToClassList(USS_CLASS + "__arrow" + side);
		}

		public void SetFoes(IReadOnlyList<DungeonFoe> foes)
		{
			scroll.Clear();
			tiles.Clear();
			scroll.scrollOffset = Vector2.zero;
			foreach (DungeonFoe foe in foes)
			{
				VisualElement tile = new() { focusable = true };
				tile.AddToClassList(MenuWindow.TILE_CLASS);
				tile.AddToClassList(USS_FOE);
				tile.AddToClassList(WMWindow.NAV_CLASS);
				VisualElement picture = MenuWindow.Part(tile, USS_FOE + "__picture");
				MenuWindow.SetPicture(picture, foe.Monster.Sprite, PICTURE_SIZE);
				// 전장 (MonsterObject) 이 그림에 곱하는 색과 맞춤
				picture.style.unityBackgroundImageTintColor = foe.Monster.Tint;
				if (foe.IsBoss)
					MenuWindow.Part(tile, USS_FOE + "__boss");
				else if (foe.IsElite)
					MenuWindow.Part(tile, USS_FOE + "__elite");
				// 툴팁이 칸 자리를 재기 전에 먼저 보이는 곳으로
				tile.RegisterCallback<FocusInEvent>(_ => scroll.Reveal(tile));
				DungeonEntranceTip.Attach(tile, () => DungeonEntranceTip.Create(foe.Monster.DisplayName, Describe(foe)));
				scroll.Add(tile);
				tiles.Add(tile);
			}
			// 적 수가 같은 던전으로 바뀌면 줄 크기는 그대로라 새 칸이 자리 잡는 때를 봄
			if (tiles.Count > 0)
				tiles[^1].RegisterCallback<GeometryChangedEvent>(_ => RefreshArrows());
			RefreshArrows();
		}

		private void RefreshArrows()
		{
			EnableInClassList(USS_MORE_LEFT, scroll.scrollOffset.x > EDGE_TOLERANCE);
			EnableInClassList(USS_MORE_RIGHT, tiles.Count > 0 && tiles[^1].worldBound.xMax > scroll.contentViewport.worldBound.xMax + EDGE_TOLERANCE);
		}

		// 손가락 끌기는 ScrollView 가 함. 마우스 끌기만 여기서
		private void OnPointerDown(PointerDownEvent evt)
		{
			if (evt.pointerType != UnityEngine.UIElements.PointerType.mouse || evt.button != 0)
				return;
			dragPointer = evt.pointerId;
			dragX = evt.position.x;
		}

		private void OnPointerMove(PointerMoveEvent evt)
		{
			if (evt.pointerId != dragPointer)
				return;
			// 줄 밖에서 버튼을 뗀 경우
			if ((evt.pressedButtons & 1) == 0)
			{
				EndDrag(evt.pointerId);
				return;
			}
			float delta = evt.position.x - dragX;
			if (scroll.HasPointerCapture(evt.pointerId) == false)
			{
				if (Mathf.Abs(delta) < DRAG_THRESHOLD)
					return;
				scroll.CapturePointer(evt.pointerId);
			}
			dragX = evt.position.x;
			// 무대가 화면에 맞춰 줄어든 만큼 되돌림
			scroll.scrollOffset -= new Vector2(delta / scroll.worldTransform.lossyScale.x, 0f);
		}

		private void EndDrag(int pointerId)
		{
			dragPointer = NO_POINTER;
			if (scroll.HasPointerCapture(pointerId))
				scroll.ReleasePointer(pointerId);
		}

		private static string Describe(DungeonFoe foe)
		{
			string time = foe.FirstSeconds <= 0f ? "처음부터" : Mathf.RoundToInt(foe.FirstSeconds / SECONDS_PER_MINUTE) + "분부터";
			string line = foe.IsBoss ? "보스, " + time : foe.IsElite ? "정예, " + time : time;
			return string.IsNullOrEmpty(foe.Monster.Description) ? line : line + "\n" + foe.Monster.Description;
		}
	}
}
