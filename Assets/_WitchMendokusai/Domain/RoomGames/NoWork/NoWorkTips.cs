using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>가게 물건의 설명과, 방 물건 위에서 뜨는 짧은 이름표</summary>
	public sealed class NoWorkTips
	{
		private const float EDGE = 8f;
		private const float GAP = 10f;
		private static readonly Vector2 POINTER_GAP = new(16f, 14f);

		private readonly VisualElement root;
		private readonly NoWorkCaptions captions;
		private readonly VisualElement shopTip;
		private readonly Label shopName;
		private readonly Label shopBody;
		private readonly Label thingTip;
		private NoWorkUpgradeKind shown;
		private VisualElement anchor;
		private bool isAbove;
		private float left;

		public NoWorkTips(VisualElement parent, NoWorkCaptions captions)
		{
			this.captions = captions;
			root = RoomHudKit.Box(parent, "nw-layer");
			shopTip = RoomHudKit.Box(root, "nw-tip");
			shopName = RoomHudKit.Text(shopTip, "nw-tip__name");
			shopBody = RoomHudKit.Text(shopTip, "nw-tip__body");
			thingTip = RoomHudKit.Text(root, "nw-thing");
			Hide();
			HideThing();
		}

		public void BringToFront() => root.BringToFront();

		/// <summary>seconds 를 주면 그동안만 (못 사는 것을 눌렀을 때)</summary>
		public void ShowShop(NoWorkUpgradeKind kind, VisualElement row, bool isAbove, float seconds = float.PositiveInfinity)
		{
			shown = kind;
			anchor = row;
			this.isAbove = isAbove;
			left = seconds;
			shopName.text = captions.ShopName(kind);
			shopBody.text = captions.ShopTip(kind);
			RoomHudKit.Show(shopTip, true);
			Place();
		}

		public void LeaveShop(NoWorkUpgradeKind kind)
		{
			if (shown == kind)
				Hide();
		}

		public void Hide()
		{
			anchor = null;
			RoomHudKit.Show(shopTip, false);
		}

		public void ShowThing(string text, Vector2 pointer)
		{
			thingTip.text = text;
			RoomHudKit.Show(thingTip, true);
			Vector2 local = root.WorldToLocal(pointer) + POINTER_GAP;
			Move(thingTip, local);
		}

		public void HideThing() => RoomHudKit.Show(thingTip, false);

		public void Tick(float seconds)
		{
			if (anchor == null)
				return;
			left -= seconds;
			if (left < 0f)
				Hide();
			else
				Place();
		}

		// 글 길이에 따라 높이가 달라 자리는 매번 다시
		private void Place()
		{
			Rect row = root.WorldToLocal(anchor.worldBound);
			Vector2 size = shopTip.layout.size;
			Move(shopTip, isAbove
				? new Vector2(row.center.x - (size.x / 2f), row.yMin - size.y - (GAP / 2f))
				: new Vector2(row.xMin - size.x - GAP, row.yMin + GAP));
		}

		/// <summary>화면 밖으로 안 나가게</summary>
		private void Move(VisualElement tip, Vector2 position)
		{
			// 막 켠 첫 프레임에는 크기를 아직 모름
			if (float.IsNaN(tip.layout.width) || float.IsNaN(root.layout.width))
				return;
			float right = Mathf.Max(EDGE, root.layout.width - tip.layout.width - EDGE);
			float bottom = Mathf.Max(EDGE, root.layout.height - tip.layout.height - EDGE);
			tip.style.translate = new Translate(Mathf.Clamp(position.x, EDGE, right), Mathf.Clamp(position.y, EDGE, bottom));
		}
	}
}
