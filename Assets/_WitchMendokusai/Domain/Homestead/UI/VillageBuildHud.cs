using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 하는 일 버튼이 부를 것. 키 (R F 우클릭 U F6) 와 같은 일
	public readonly struct VillageBuildActions
	{
		public readonly Action<PlaceableDef> Take;
		public readonly Action Turn;
		public readonly Action Remove;
		public readonly Action Drop;
		public readonly Action Undo;
		public readonly Action Leave;

		public VillageBuildActions(Action<PlaceableDef> take, Action turn, Action remove, Action drop, Action undo, Action leave)
		{
			Take = take;
			Turn = turn;
			Remove = remove;
			Drop = drop;
			Undo = undo;
			Leave = leave;
		}
	}

	// 건설 중 아래 막대. 놓을 것과 하는 일 안내
	// 하는 일 버튼은 손가락 몫이지만 마우스로도 누름. 키 글자는 KeyHint 로 따로 두어 손가락 모드에서 숨김
	public sealed class VillageBuildHud
	{
		private const string BLOCK = "wm-hs-build";
		private const int REASON_MILLISECONDS = 1800;

		private readonly VisualElement root;
		private readonly KeyHintBar hint;
		private readonly KeyHintBar touchHint;
		private readonly List<(PlaceableDef Def, VisualElement Slot, VisualElement Costs)> slots = new();
		private readonly VisualElement undoButton;
		private readonly VisualElement dropButton;
		private IVisualElementScheduledItem reasonTimer;
		private string heldName = string.Empty;

		public VillageBuildHud(VisualElement parent, IReadOnlyList<PlaceableDef> palette, int keyCount, VillageBuildActions actions)
		{
			root = Make("root", parent);
			hint = KeyHint.KeyOnly(new KeyHintBar());
			hint.AddToClassList(BLOCK + "__hint");
			root.Add(hint);
			touchHint = KeyHint.TouchOnly(new KeyHintBar());
			touchHint.AddToClassList(BLOCK + "__hint");
			root.Add(touchHint);
			VisualElement tools = Make("tools", root);
			tools.AddToClassList(MenuWindow.TILE_CLASS);
			AddTool(tools, "돌리기", KeybindRegistry.GetCurrentPath(InputEventType.VillageTurn), actions.Turn);
			AddTool(tools, "거두기", KeybindRegistry.GetCurrentPath(InputEventType.VillageRemove), actions.Remove);
			dropButton = AddTool(tools, "그만두기", KeybindRegistry.GetCurrentPath(InputEventType.Click1), actions.Drop);
			undoButton = AddTool(tools, "되돌리기", KeybindRegistry.GetCurrentPath(InputEventType.VillageUndo), actions.Undo);
			AddTool(tools, "마치기", KeybindRegistry.GetCurrentPath(InputEventType.CameraViewCycle), actions.Leave);
			VisualElement bar = Make("bar", root);
			bar.AddToClassList(MenuWindow.TILE_CLASS);
			for (int i = 0; i < palette.Count; i++)
			{
				PlaceableDef placeable = palette[i];
				Button slot = AddButton(bar, "slot", () => actions.Take(placeable));
				VisualElement icon = Make("icon", slot);
				icon.style.backgroundImage = new StyleBackground(HomesteadArt.Instance.Icon(placeable.Id));
				KeyHint.KeyOnly(MakeLabel("number", slot, i < keyCount ? (i + 1).ToString() : string.Empty));
				MakeLabel("name", slot, placeable.Name);
				slots.Add((placeable, slot, Make("costs", slot)));
			}
		}

		private static Button AddTool(VisualElement parent, string text, string key, Action onClick)
		{
			Button button = AddButton(parent, "tool", onClick);
			MakeLabel("tool-name", button, text);
			VisualElement keys = KeyHint.KeyOnly(KeyHintBar.CreateKeys(key));
			keys.AddToClassList(BLOCK + "__key");
			button.Add(keys);
			return button;
		}

		public void Remove() => root.RemoveFromHierarchy();

		private static VisualElement Make(string element, VisualElement parent)
		{
			VisualElement made = new() { pickingMode = PickingMode.Ignore };
			made.AddToClassList($"{BLOCK}__{element}");
			parent.Add(made);
			return made;
		}

		private static Label MakeLabel(string element, VisualElement parent, string text)
		{
			Label label = new(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList(HomesteadHud.LABEL_CLASS);
			label.AddToClassList($"{BLOCK}__{element}");
			parent.Add(label);
			return label;
		}

		private static Button AddButton(VisualElement parent, string element, Action onClick)
		{
			Button button = new(onClick) { focusable = false };
			button.ClearClassList();
			button.AddToClassList($"{BLOCK}__{element}");
			parent.Add(button);
			return button;
		}

		public void Refresh(HomesteadSim sim, PlaceableDef held, bool isMoving, bool canUndo)
		{
			foreach ((PlaceableDef placeable, VisualElement slot, VisualElement costs) in slots)
			{
				slot.EnableInClassList(BLOCK + "__slot--held", placeable == held && isMoving == false);
				slot.EnableInClassList(BLOCK + "__slot--poor", sim.CanMakeDecor(placeable.Id).Ok == false);
				ShowCosts(sim, placeable, costs);
			}
			undoButton.SetEnabled(canUndo);
			dropButton.SetEnabled(held != null);
			heldName = held == null ? string.Empty : held.Name;
			reasonTimer?.Pause();
			ShowIdleHint();
		}

		// 드는 수만. 가진 수까지 쓰면 분수처럼 읽힘. 모자라면 색으로
		private static void ShowCosts(HomesteadSim sim, PlaceableDef placeable, VisualElement costs)
		{
			costs.Clear();
			foreach (KeyValuePair<string, int> pair in placeable.Cost.Goods)
			{
				Label cost = MakeLabel("cost", costs, BuildSlotText.Cost(sim.Catalog.Get<GoodsDef>(pair.Key).Name, pair.Value));
				cost.EnableInClassList(BLOCK + "__cost--short", sim.Count(pair.Key) < pair.Value);
			}
		}

		public void ShowReason(string reason)
		{
			hint.Show(reason);
			touchHint.Show(reason);
			MarkRefusal(true);
			reasonTimer?.Pause();
			reasonTimer = root.schedule.Execute(ShowIdleHint);
			reasonTimer.ExecuteLater(REASON_MILLISECONDS);
		}

		// 거두기, 돌리기, 그만두기의 키는 버튼에 있음
		private void ShowIdleHint()
		{
			string click = KeybindRegistry.GetCurrentPath(InputEventType.Click0);
			string submit = KeybindRegistry.GetCurrentPath(InputEventType.Submit);
			if (heldName.Length > 0)
			{
				hint.Show(heldName, new KeyHintItem("놓기", click, submit));
				touchHint.Show(heldName, new KeyHintItem("자리 보기", "톡"), new KeyHintItem("놓기", "한 번 더 톡"));
			}
			else
			{
				hint.Show(string.Empty, new KeyHintItem("집기", click, submit), new KeyHintItem("움직이기", "WASD"), new KeyHintItem("돌아보기", "Q", "E"));
				touchHint.Show(string.Empty, new KeyHintItem("집기", "톡"), new KeyHintItem("시점", "두 손가락"));
			}
			MarkRefusal(false);
		}

		private void MarkRefusal(bool isRefusal)
		{
			hint.EnableInClassList(BLOCK + "__hint--no", isRefusal);
			touchHint.EnableInClassList(BLOCK + "__hint--no", isRefusal);
		}
	}
}
