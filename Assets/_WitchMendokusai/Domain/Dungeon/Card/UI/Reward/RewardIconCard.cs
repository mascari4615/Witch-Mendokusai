using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 그림이 주인공인 카드. 장비 고르기와 상자의 냥. 바탕, 테두리, 고른 표시는 강화 카드 (wm-cardtip) 와 같은 것
	public class RewardIconCard : VisualElement
	{
		private const string BASE = "wm-cardtip";
		private const string ROOT = "wm-iconcard";
		private static readonly CustomStyleProperty<float> IconSizeProperty = new("--wm-iconcard-icon");

		private readonly VisualElement icon;
		private readonly Sprite sprite;

		// caption 은 마름모 아래 한 줄. 장비 이름이나 냥 수
		public RewardIconCard(Sprite sprite, SurvivalUITheme.KindStyle style, bool isNew, string caption)
		{
			this.sprite = sprite;
			AddToClassList(BASE);
			AddToClassList(isNew ? $"{BASE}--rare" : $"{BASE}--common");
			AddToClassList(ROOT);

			VisualElement face = new CardTooltipBackdrop();
			face.AddToClassList($"{BASE}__face");
			Add(face);
			VisualElement art = AddPart(face, new VisualElement(), "art");
			VisualElement ring = AddPart(art, new VisualElement(), "ring");
			UIFxTween.SetBorder(ring, 1f, style.Main);
			VisualElement diamond = AddPart(art, new VisualElement(), "diamond");
			UIFxTween.SetBorder(diamond, 1.5f, style.Main);
			diamond.style.backgroundColor = style.Dark;
			icon = AddPart(art, new VisualElement(), "icon");
			icon.style.backgroundImage = new StyleBackground(sprite);
			if (isNew)
			{
				VisualElement tag = new CardChoiceShape(false);
				tag.AddToClassList($"{BASE}__tag");
				AddPart(tag, new VisualElement(), "new");
				face.Add(tag);
			}
			AddPart(face, new Label(caption), "caption");

			// 눌림과 가리킴은 카드 뿌리 하나가 받음
			this.Query<VisualElement>().ForEach(element => element.pickingMode = element == this ? PickingMode.Position : PickingMode.Ignore);
			RegisterCallback<GeometryChangedEvent>(_ => FitIcon());
			RegisterCallback<CustomStyleResolvedEvent>(_ => FitIcon());
		}

		// 도트 그림이 뭉개지지 않게 화면 픽셀 기준 정수배로
		private void FitIcon()
		{
			if (panel == null || customStyle.TryGetValue(IconSizeProperty, out float largest) == false)
				return;
			float panelWidth = panel.visualTree.layout.width;
			if (panelWidth > 0f == false)
				return;
			float pixelsPerPoint = Screen.width / panelWidth;
			float longest = Mathf.Max(sprite.rect.width, sprite.rect.height);
			float multiple = Mathf.Floor(largest * pixelsPerPoint / longest);
			float size = multiple >= 1f ? multiple * longest / pixelsPerPoint : largest;
			icon.style.width = size;
			icon.style.height = size;
		}

		private static T AddPart<T>(VisualElement parent, T child, string part) where T : VisualElement
		{
			child.AddToClassList($"{ROOT}__{part}");
			parent.Add(child);
			return child;
		}
	}
}
