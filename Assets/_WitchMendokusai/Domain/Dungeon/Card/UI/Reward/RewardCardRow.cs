using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 카드 한 줄. 카드 크기는 강화 카드 (CardTooltip.uss) 그대로 두고, 줄이 화면보다 넓으면 모든 카드를 같은 비율로 줄임
	public class RewardCardRow : VisualElement
	{
		private const string SLOT_CLASS = "wm-reward__slot";
		// 화소 반올림으로 흔들리는 폭. 이보다 작은 변화에 다시 맞추면 배치가 끝없이 되풀이됨
		private const float LAYOUT_JITTER = 1f;
		private static readonly CustomStyleProperty<float> GapProperty = new("--wm-reward-gap");

		private readonly List<VisualElement> slots = new();
		private readonly List<VisualElement> cards = new();
		private float gap;
		// 마지막으로 맞춘 값 (줄 너비, 카드 너비, 카드 높이, 간격)
		private Vector4 fitted;

		public IReadOnlyList<VisualElement> Slots => slots;

		public RewardCardRow()
		{
			AddToClassList("wm-reward__row");
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				evt.customStyle.TryGetValue(GapProperty, out gap);
				Fit();
			});
			RegisterCallback<GeometryChangedEvent>(_ => Fit());
		}

		public void SetCards(IEnumerable<VisualElement> newCards)
		{
			Clear();
			slots.Clear();
			cards.Clear();
			fitted = default;
			foreach (VisualElement card in newCards)
			{
				VisualElement slot = new() { pickingMode = PickingMode.Ignore };
				slot.AddToClassList(SLOT_CLASS);
				slot.Add(card);
				Add(slot);
				slots.Add(slot);
				cards.Add(card);
				card.RegisterCallback<GeometryChangedEvent>(_ => Fit());
			}
		}

		private void Fit()
		{
			if (cards.Count == 0)
				return;
			float available = contentRect.width;
			Vector2 size = cards[0].layout.size;
			if (available > 0f == false || size.x > 0f == false)
				return;

			Vector4 target = new(available, size.x, size.y, gap);
			Vector4 change = target - fitted;
			if (Mathf.Abs(change.x) < LAYOUT_JITTER && Mathf.Abs(change.y) < LAYOUT_JITTER && Mathf.Abs(change.z) < LAYOUT_JITTER && Mathf.Abs(change.w) < LAYOUT_JITTER)
				return;
			fitted = target;

			float scale = Mathf.Min(1f, available / (cards.Count * (size.x + gap)));
			for (int i = 0; i < cards.Count; i++)
			{
				cards[i].style.scale = new Scale(new Vector3(scale, scale, 1f));
				slots[i].style.width = size.x * scale;
				slots[i].style.height = size.y * scale;
				slots[i].style.marginLeft = gap * scale * 0.5f;
				slots[i].style.marginRight = gap * scale * 0.5f;
			}
		}
	}
}
