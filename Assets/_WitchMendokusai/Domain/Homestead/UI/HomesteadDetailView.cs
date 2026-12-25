using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	/// <summary>생활 화면 오른쪽 상세. 이름과 그림, 막대, 글, 드는 것, 아래에 할 일 버튼</summary>
	public class HomesteadDetailView : VisualElement
	{
		private const string USS_HIDDEN = "wm-menu-detail--hidden";
		private const string USS_UNKNOWN = "wm-hsm-detail--unknown";
		private const string USS_SHORT = "wm-hsm-cost--short";
		private const string USS_BLOCKED = "wm-hsm-action--blocked";
		private const string USS_POP_VISIBLE = "wm-hsm-detail__pop--visible";
		private const float PICTURE_SIZE = 104f;
		private const float COST_PICTURE_SIZE = 48f;

		public event Action<int> ActionClicked = delegate { };

		private readonly Label nameLabel;
		private readonly Label noteLabel;
		private readonly VisualElement picture;
		private readonly VisualElement bar;
		private readonly VisualElement barFill;
		private readonly Label barLabel;
		private readonly VisualElement lines;
		private readonly VisualElement costs;
		private readonly ScrollView subActions = new();
		private readonly VisualElement primaryHolder;
		private readonly Label popLabel;
		private readonly IVisualElementScheduledItem popTimer;
		private readonly List<Button> buttons = new();

		public HomesteadDetailView()
		{
			AddToClassList("wm-menu-detail");
			AddToClassList("wm-hsm-detail");
			AddToClassList(MenuWindow.TILE_CLASS);

			VisualElement header = MenuWindow.Part(this, "wm-hsm-detail__header");
			VisualElement titles = MenuWindow.Part(header, "wm-hsm-detail__titles");
			nameLabel = MenuWindow.Text(titles, "wm-menu-detail__name");
			noteLabel = MenuWindow.Text(titles, "wm-hsm-detail__note");
			VisualElement frame = MenuWindow.Part(header, "wm-hsm-detail__frame");
			MenuWindow.Part(frame, "wm-hsm-detail__diamond");
			picture = MenuWindow.Part(frame, "wm-hsm-picture");

			ScrollView body = new();
			body.AddToClassList("wm-hsm-scroll");
			body.AddToClassList("wm-hsm-detail__body");
			Add(body);
			bar = MenuWindow.Part(body, "wm-hsm-detail__bar");
			barFill = MenuWindow.Part(MenuWindow.Part(bar, "wm-hsm-detail__bar-track"), "wm-hsm-detail__bar-fill");
			barLabel = MenuWindow.Text(bar, "wm-hsm-detail__bar-text");
			lines = MenuWindow.Part(body, "wm-hsm-detail__lines");
			costs = MenuWindow.Part(body, "wm-hsm-detail__costs");

			popLabel = MenuWindow.Text(this, "wm-hsm-detail__pop");
			popTimer = popLabel.schedule.Execute(HidePop);
			popTimer.Pause();

			VisualElement footer = MenuWindow.Part(this, "wm-hsm-detail__footer");
			subActions.AddToClassList("wm-hsm-scroll");
			subActions.AddToClassList("wm-hsm-detail__subs");
			footer.Add(subActions);
			primaryHolder = MenuWindow.Part(footer, "wm-hsm-detail__primary");
		}

		public IReadOnlyList<Button> Buttons => buttons;
		public int IndexOfAction(VisualElement element) => element is Button button ? buttons.IndexOf(button) : -1;

		/// <param name="detail">null 이면 숨김</param>
		public void Show(HomesteadDetail detail, bool isUnknown, HomesteadCatalog catalog)
		{
			EnableInClassList(USS_HIDDEN, detail == null);
			ShowActions(detail, catalog);
			if (detail == null)
				return;

			EnableInClassList(USS_UNKNOWN, isUnknown);
			nameLabel.text = detail.Title;
			noteLabel.text = detail.Note;
			MenuWindow.SetPicture(picture, detail.Icon, PICTURE_SIZE);
			ShowBar(detail);

			lines.Clear();
			foreach (string line in detail.Lines)
				MenuWindow.Text(lines, "wm-hsm-detail__line").text = line;
			costs.Clear();
			foreach (HomesteadCostLine cost in detail.Costs)
				AddCost(cost);
		}

		private void ShowBar(HomesteadDetail detail)
		{
			bool hasBar = detail.Bar >= 0f;
			bar.style.display = hasBar ? DisplayStyle.Flex : DisplayStyle.None;
			if (hasBar == false)
				return;
			barFill.style.width = Length.Percent(Mathf.Clamp01(detail.Bar) * 100f);
			barLabel.text = detail.BarText;
		}

		private void AddCost(HomesteadCostLine cost)
		{
			VisualElement tile = MenuWindow.Part(costs, "wm-hsm-cost");
			tile.EnableInClassList(USS_SHORT, cost.IsEnough == false);
			VisualElement frame = MenuWindow.Part(tile, "wm-hsm-cost__frame");
			MenuWindow.SetPicture(MenuWindow.Part(frame, "wm-hsm-picture"), cost.Icon, COST_PICTURE_SIZE);
			MenuWindow.Text(tile, "wm-hsm-cost__name").text = cost.Name;
			MenuWindow.Text(tile, "wm-hsm-cost__count").text = $"{cost.Have:N0} / {cost.Need:N0}";
		}

		// ---- 할 일

		// 버튼은 다시 쓰고 글만 갈아 끼움. 다시 그려도 누르던 버튼의 포커스가 남게
		private void ShowActions(HomesteadDetail detail, HomesteadCatalog catalog)
		{
			int count = detail == null ? 0 : detail.Actions.Count;
			while (buttons.Count > count)
			{
				Button last = buttons[^1];
				buttons.RemoveAt(buttons.Count - 1);
				last.RemoveFromHierarchy();
			}
			while (buttons.Count < count)
				buttons.Add(CreateButton(buttons.Count));

			bool hasSubs = false;
			for (int i = 0; i < count; i++)
			{
				bool isPrimary = i == 0 && detail.HasPrimary;
				hasSubs |= isPrimary == false;
				VisualElement holder = isPrimary ? primaryHolder : subActions.contentContainer;
				if (buttons[i].parent != holder)
					holder.Insert(0, buttons[i]);
				ShowButton(buttons[i], detail.Actions[i], isPrimary, catalog);
			}
			subActions.EnableInClassList("wm-hsm-detail__subs--hidden", hasSubs == false);
		}

		private Button CreateButton(int index)
		{
			Button button = new(() => ActionClicked(index));
			button.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(button, "wm-hsm-action__label");
			MenuWindow.Part(button, "wm-menu-coin");
			MenuWindow.Text(button, "wm-hsm-action__price");
			subActions.Add(button);
			return button;
		}

		private static void ShowButton(Button button, HomesteadAction action, bool isPrimary, HomesteadCatalog catalog)
		{
			button.EnableInClassList(MenuWindow.TILE_CLASS, isPrimary);
			button.EnableInClassList("wm-menu-action", isPrimary);
			button.EnableInClassList("wm-hsm-action--primary", isPrimary);
			button.EnableInClassList("wm-menu-sub-action", isPrimary == false);
			button.EnableInClassList("wm-hsm-action--sub", isPrimary == false);
			// 막혀도 포커스는 받음. 누르면 이유가 뜸
			button.EnableInClassList(USS_BLOCKED, action.Can.Ok == false);
			button.Q<Label>(className: "wm-hsm-action__label").text = isPrimary && action.Can.Ok == false ? BlockedLabel(action, catalog) : action.Label;
			bool hasPrice = action.Nyang > 0;
			button.Q(className: "wm-menu-coin").style.display = hasPrice ? DisplayStyle.Flex : DisplayStyle.None;
			button.Q<Label>(className: "wm-hsm-action__price").text = hasPrice ? action.Nyang.ToString("N0") : string.Empty;
		}

		// 버튼에는 짧게. 무엇이 모자란지는 드는 것의 붉은 수와 눌렀을 때의 글이 말함
		private static string BlockedLabel(HomesteadAction action, HomesteadCatalog catalog)
		{
			if (action.BlockedText.Length > 0)
				return action.BlockedText;
			switch (action.Can.Failure)
			{
				case HomesteadFailure.NotEnoughGoods:
					return "재료 부족";
				case HomesteadFailure.NotEnoughNyang:
					return "냥 부족";
				default:
					string reason = HomesteadText.Reason(action.Can, catalog).TrimEnd('.');
					return reason.Length > 0 ? reason : action.Label;
			}
		}

		// ---- 안 되는 이유

		public void Pop(string text, long visibleMilliseconds)
		{
			popLabel.text = text;
			popLabel.AddToClassList(USS_POP_VISIBLE);
			popTimer.ExecuteLater(visibleMilliseconds);
		}

		public void HidePop() => popLabel.RemoveFromClassList(USS_POP_VISIBLE);
	}
}
