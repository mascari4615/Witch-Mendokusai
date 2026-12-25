using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 「지금 모드에서 무엇을 고를까」 바 — 건설 모드의 건물 바, 개척의 포탑·채집 바가 *같은 물건*이다.
	///
	/// ★ 왜 공용인가: 개척이 자기 전용 툴바를 따로 만들어 두 벌이 됐다(사용자 지적: "굳이 다른 식의
	///   툴바를 따로 만들 필요가 있을까"). 두 벌이면 칸 하나 늘릴 때 두 곳을 고쳐야 하고 생김새도 따로 논다.
	///   고르는 규칙(무엇이 있고 무엇이 골렸나)은 모드마다 다르지만, *고르는 행위*는 하나다.
	///
	/// 칸은 게임 공용 <see cref="Slot"/> — 인벤토리·핫바와 같은 USS 를 타므로 나중에 진짜 아이콘이
	/// 나오면 이 자리만 갈아끼우면 되고, 스킨을 바꾸면 전부 같이 바뀐다.
	/// </summary>
	public sealed class ModeSelectionBar
	{
		/// <summary> 칸 하나에 들어갈 내용. Icon 이 있으면 그림, 없으면 Tint 색으로 채운다. </summary>
		public readonly struct Entry
		{
			public readonly Sprite Icon;
			public readonly Color Tint;
			public readonly string Name;
			public readonly int Cost;
			public readonly object Tooltip;
			/// <summary>재료 그림. 있으면 값 자리에 그림과 "가진 수/드는 수"</summary>
			public readonly Sprite CostIcon;
			/// <summary>있으면 Cost 대신 보임</summary>
			public readonly string CostText;
			public readonly bool IsShort;

			public Entry(string name, int cost, Color tint, Sprite icon = null, object tooltip = null, Sprite costIcon = null, string costText = null, bool isShort = false)
			{
				CostIcon = costIcon;
				CostText = costText;
				IsShort = isShort;
				Name = name;
				Cost = cost;
				Tint = tint;
				Icon = icon;
				Tooltip = tooltip;
			}
		}

		private const string USS_CELL = "wm-mode-bar__cell";
		private const string USS_CARD = USS_CELL + "--card";
		private const string USS_SELECTED = USS_CELL + "--selected";
		private const string USS_KEY = "wm-mode-bar__key";
		private const string USS_NAME = "wm-mode-bar__name";
		private const string USS_COST = "wm-mode-bar__cost";
		private const string USS_COST_NONE = USS_COST + "--none";
		private const string USS_COST_SHORT = USS_COST + "--short";
		private const string USS_COST_ROW = "wm-mode-bar__cost-row";
		private const string USS_COST_ICON = "wm-mode-bar__cost-icon";
		private const string USS_NAMED = USS_CELL + "--named";
		// 칸을 고르는 숫자 키는 1 부터 9 까지
		private const int KEY_COUNT = 9;

		private readonly VisualElement container;
		private readonly List<VisualElement> cells = new();
		private readonly List<Slot> slots = new();
		private int selectedIndex;

		/// <summary> 칸을 골랐다(숫자키든 클릭이든 결과는 하나). </summary>
		public event System.Action<int> Selected = delegate { };

		/// <summary> 바닥에서 띄운 높이 / 카드 한 장 높이 — 위에 무엇을 얹을 때 이 둘을 읽어야 안 겹친다. </summary>
		public const int BOTTOM_OFFSET = 24;
		// ★ 84 였을 때 칸 안이 딱 맞아떨어져서, 남는 자리가 없자 *아이콘 상자가 먼저 찌그러졌다*
		//   (사용자 실증: "핫바 슬롯 아이콘 뭐 보이지도 않음"). 글자·그림·값이 다 들어가고도 남게 둔다.
		public const int CARD_HEIGHT = 100;

		/// <summary> 이 바가 차지한 맨 윗선(바닥 기준) — 위쪽 요소가 「얼마나 띄워야 하나」의 답. </summary>
		public static int TopFromBottom => BOTTOM_OFFSET + CARD_HEIGHT;

		public VisualElement Root => container;

		public ModeSelectionBar(string name)
		{
			container = new VisualElement { name = name };
			container.style.position = Position.Absolute;
			container.style.bottom = BOTTOM_OFFSET;
			container.style.left = 0;
			container.style.right = 0;
			container.style.flexDirection = FlexDirection.Row;
			container.style.justifyContent = Justify.Center;
			// 칸이 많으면 화면 밖으로 나가지 않고 위로 한 줄 더
			container.style.flexWrap = Wrap.Wrap;
			container.pickingMode = PickingMode.Ignore;
		}

		public void SetVisible(bool visible)
		{
			container.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
		}

		/// <summary> 내용을 통째로 다시 채운다 — 모드 진입·재시작처럼 목록이 바뀌는 시점에만 부른다. </summary>
		public void SetEntries(IReadOnlyList<Entry> entries)
		{
			container.Clear();
			cells.Clear();
			slots.Clear();

			for (int index = 0; index < entries.Count; index++)
				container.Add(BuildCell(entries[index], index));

			SetSelected(selectedIndex);
		}

		public void SetSelected(int index)
		{
			selectedIndex = index;
			for (int slotIndex = 0; slotIndex < slots.Count; slotIndex++)
			{
				slots[slotIndex].SetSelected(slotIndex == index);
				cells[slotIndex].EnableInClassList(USS_SELECTED, slotIndex == index);
			}
		}

		/// <summary>
		/// 세로 카드 배치. 이름 없이 *그림과 값*만 있는 세로 카드 배치 칸(사용자 지시).
		///
		/// ★ 왜 이름을 빼나: 이름은 길이가 제각각이라 칸이 들쭉날쭉해지고, 배치 중에는 어차피 그림으로 고른다.
		///   무엇인지 자세히 알고 싶을 때는 칸에 마우스를 얹으면 툴팁이 말해준다.
		/// ★ 왜 세로로 기나: 손이 가는 곳(화면 아래)에 칸이 여럿 늘어서야 하는데, 가로로 긴 칸은 여덟 개만
		///   넘어가도 화면 폭을 다 먹는다. 세로 카드는 폭을 아껴 칸 수가 늘어도 버틴다.
		///
		/// <code>
		/// ┌──────┐
		/// │①     │ ← 숫자키
		/// │ [그림] │ ← 건물 모습
		/// │  40  │ ← 값
		/// └──────┘
		/// </code>
		/// </summary>
		public bool CardLayout { get; set; }

		private VisualElement BuildCardCell(Entry entry, int index)
		{
			VisualElement card = CreateCell(entry, index);
			card.AddToClassList(USS_CARD);
			card.style.height = CARD_HEIGHT;

			MenuWindow.Text(card, USS_KEY).text = (index + 1).ToString();
			card.Add(CreateSlot(entry, index));
			Label costLabel = MenuWindow.Text(card, USS_COST);
			costLabel.text = entry.Cost > 0 ? entry.Cost.ToString() : "-";
			costLabel.EnableInClassList(USS_COST_NONE, entry.Cost <= 0);
			return card;
		}

		private VisualElement BuildCell(Entry entry, int index)
		{
			if (CardLayout)
				return BuildCardCell(entry, index);

			VisualElement cell = CreateCell(entry, index);
			cell.AddToClassList(USS_NAMED);
			cell.Add(CreateSlot(entry, index));
			if (index < KEY_COUNT)
				MenuWindow.Text(cell, USS_KEY).text = (index + 1).ToString();
			MenuWindow.Text(cell, USS_NAME).text = entry.Name;
			if (entry.Cost > 0)
				AddCost(cell, entry);
			return cell;
		}

		private static void AddCost(VisualElement cell, Entry entry)
		{
			VisualElement row = MenuWindow.Part(cell, USS_COST_ROW);
			if (entry.CostIcon != null)
				MenuWindow.Part(row, USS_COST_ICON).style.backgroundImage = new StyleBackground(entry.CostIcon);
			Label cost = MenuWindow.Text(row, USS_COST);
			cost.text = entry.CostText ?? entry.Cost.ToString();
			cost.EnableInClassList(USS_COST_SHORT, entry.IsShort);
		}

		// 툴팁은 칸이 띄움. 안쪽 슬롯은 포인터를 안 받아 (칸 어디를 눌러도 골리게) 슬롯의 툴팁 콜백은 불리지 않음
		private VisualElement CreateCell(Entry entry, int index)
		{
			VisualElement cell = new() { pickingMode = PickingMode.Position };
			cell.AddToClassList(MenuWindow.TILE_CLASS);
			cell.AddToClassList(USS_CELL);
			cell.RegisterCallback<PointerDownEvent>(_ => Selected(index));
			if (entry.Tooltip != null)
			{
				object tooltipData = entry.Tooltip;
				cell.RegisterCallback<PointerEnterEvent>(_ => cell.GetUIServices()?.Tooltip?.Show(tooltipData, owner: cell));
				cell.RegisterCallback<PointerLeaveEvent>(_ => cell.GetUIServices()?.Tooltip?.Hide());
			}
			cells.Add(cell);
			return cell;
		}

		private Slot CreateSlot(Entry entry, int index)
		{
			Slot slot = new() { pickingMode = PickingMode.Ignore };
			slot.SetIndex(index);
			if (entry.Icon != null)
				slot.SetIcon(entry.Icon);
			else
				slot.SetTint(entry.Tint);
			if (entry.Tooltip != null)
				slot.SetTooltipData(entry.Tooltip);
			slots.Add(slot);
			return slot;
		}
	}
}
