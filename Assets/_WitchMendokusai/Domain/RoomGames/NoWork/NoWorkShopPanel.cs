using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>지르기. 가로 화면은 오른쪽에 세로로, 폰은 카드 위에 가로로</summary>
	public sealed class NoWorkShopPanel
	{
		private const float REFRESH_SECONDS = 0.25f;
		private const float REFUSED_TIP_SECONDS = 1.8f;
		private const long POP_MILLISECONDS = 140;

		private sealed class Row
		{
			public Button Root;
			public VisualElement Icon;
			public Label Name;
			public Label Count;
			public Label Effect;
			public Label Price;
		}

		private readonly NoWorkSession session;
		private readonly RoomIcons icons;
		private readonly NoWorkTips tips;
		private readonly INoWorkControls controls;
		private readonly ScrollView scroll;
		private readonly Dictionary<NoWorkUpgradeKind, Row> rows = new();
		private List<NoWorkUpgradeKind> shelf = new();
		private float wait;
		private bool isTall;

		public NoWorkShopPanel(VisualElement parent, NoWorkSession session, RoomIcons icons, NoWorkTips tips, INoWorkControls controls)
		{
			this.session = session;
			this.icons = icons;
			this.tips = tips;
			this.controls = controls;
			scroll = RoomHudKit.Scroll(parent, "nw-shop");
			// 진열이 짧을 때 아래 빈 곳이 방을 가리지 않게 줄만 눌림
			scroll.pickingMode = PickingMode.Ignore;
			scroll.contentViewport.pickingMode = PickingMode.Ignore;
			scroll.contentViewport.parent.pickingMode = PickingMode.Ignore;
			scroll.contentContainer.pickingMode = PickingMode.Ignore;
			Refresh();
		}

		public void Arrange(bool isTall, VisualElement parent)
		{
			if (scroll.parent == parent && this.isTall == isTall)
				return;
			this.isTall = isTall;
			if (isTall)
				parent.Insert(0, scroll);
			else
				parent.Add(scroll);
			scroll.mode = isTall ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical;
			scroll.verticalScrollerVisibility = isTall ? ScrollerVisibility.Hidden : ScrollerVisibility.Auto;
			tips.Hide();
		}

		public void Tick(float seconds)
		{
			wait -= seconds;
			if (wait < 0f)
				Refresh();
		}

		public void Refresh()
		{
			wait = REFRESH_SECONDS;
			List<NoWorkUpgradeKind> next = session.Shop.Shelf();
			if (next.SequenceEqual(shelf) == false)
			{
				shelf = next;
				scroll.contentContainer.Clear();
				foreach (NoWorkUpgradeKind kind in shelf)
					scroll.contentContainer.Add(RowOf(kind).Root);
			}
			foreach (NoWorkUpgradeKind kind in shelf)
				Fill(kind, rows[kind]);
		}

		private void Fill(NoWorkUpgradeKind kind, Row row)
		{
			bool isLocked = session.Shop.IsLocked(kind);
			bool isSoldOut = isLocked == false && session.Shop.IsSoldOut(kind);
			row.Name.text = session.Captions.ShopName(kind);
			row.Count.text = session.Captions.ShopCount(kind);
			row.Effect.text = session.Captions.ShopEffect(kind);
			row.Price.text = session.Captions.ShopPrice(kind);
			row.Root.EnableInClassList("nw-shop__row--lock", isLocked);
			row.Root.EnableInClassList("nw-shop__row--full", isSoldOut);
			row.Root.EnableInClassList("nw-shop__row--on", session.Shop.CanBuy(kind));
		}

		private Row RowOf(NoWorkUpgradeKind kind)
		{
			if (rows.TryGetValue(kind, out Row row))
				return row;
			row = new Row { Root = RoomHudKit.Button(scroll.contentContainer, "nw-shop__row", () => Buy(kind)) };
			row.Icon = RoomHudKit.Image(row.Root, "nw-shop__icon", icons.Get(NoWorkArt.ShopIcon(kind)));
			VisualElement words = RoomHudKit.Box(row.Root, "nw-shop__words");
			VisualElement head = RoomHudKit.Box(words, "nw-shop__head");
			row.Name = RoomHudKit.Text(head, "nw-shop__name");
			row.Count = RoomHudKit.Text(head, "nw-shop__count");
			row.Effect = RoomHudKit.Text(words, "nw-shop__effect");
			row.Price = RoomHudKit.Text(row.Root, "nw-shop__price");
			VisualElement root = row.Root;
			root.RegisterCallback<PointerEnterEvent>(input =>
			{
				if (input.pointerType == UnityEngine.UIElements.PointerType.mouse)
					tips.ShowShop(kind, root, isTall);
			});
			root.RegisterCallback<PointerLeaveEvent>(_ => tips.LeaveShop(kind));
			rows.Add(kind, row);
			return row;
		}

		private void Buy(NoWorkUpgradeKind kind)
		{
			Row row = rows[kind];
			if (controls.Buy(kind) == false)
			{
				tips.ShowShop(kind, row.Root, isTall, REFUSED_TIP_SECONDS);
				return;
			}
			row.Icon.AddToClassList("nw-shop__icon--pop");
			row.Icon.schedule.Execute(() => row.Icon.RemoveFromClassList("nw-shop__icon--pop")).StartingIn(POP_MILLISECONDS);
			Refresh();
		}
	}
}
