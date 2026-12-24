using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>사람과 고양이의 말풍선. 머리를 따라다니고 화면 안에 머묾</summary>
	public sealed class NoWorkBubble
	{
		private const float SECONDS = 2.8f;
		private const float EDGE = 8f;
		private const float LIFT = 44f;

		private readonly VisualElement layer;
		private readonly Label bubble;
		private float left;

		public NoWorkBubble(VisualElement parent)
		{
			layer = RoomHudKit.Box(parent, "nw-layer");
			bubble = RoomHudKit.Text(layer, "nw-bubble");
		}

		public bool IsCat { get; private set; }

		public void Say(string text, bool isCat)
		{
			bubble.text = text;
			IsCat = isCat;
			left = SECONDS;
		}

		public void Tick(float seconds, Vector3 head, Camera camera)
		{
			left -= seconds;
			bubble.EnableInClassList("nw-bubble--shown", left > 0f);
			if (left <= 0f || float.IsNaN(bubble.layout.width))
				return;
			Vector2 point = RoomHudKit.PanelPoint(layer, head, camera);
			float width = bubble.layout.width;
			float right = Mathf.Max(EDGE, layer.layout.width - width - EDGE);
			bubble.style.translate = new Translate(Mathf.Clamp(point.x - (width / 2f), EDGE, right), Mathf.Max(EDGE, point.y - LIFT));
		}
	}
}
