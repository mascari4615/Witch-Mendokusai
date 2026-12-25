using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>화면 위 가운데의 얇은 알림 띠. 양 끝이 사라지는 검은 띠에 그림, 이름, 작은 글 한 줄. 모양은 NoticeBand.uss</summary>
	public class NoticeBand : VisualElement
	{
		public const string USS_CLASS = "wm-notice";
		public const string USS_ACTIVE = USS_CLASS + "--active";
		/// <summary>스테이지 이름. 더 위, 더 큰 글자, 그림 없음</summary>
		public const string USS_STAGE = USS_CLASS + "--stage";

		private readonly VisualElement icon;
		private readonly SoftShadowLabel nameLabel = new();
		private readonly SoftShadowLabel subLabel = new();

		public NoticeBand()
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_CLASS);
			AddFade(this);
			icon = MenuWindow.Part(this, USS_CLASS + "__icon");
			VisualElement texts = MenuWindow.Part(this, USS_CLASS + "__texts");
			nameLabel.AddToClassList(USS_CLASS + "__name");
			subLabel.AddToClassList(USS_CLASS + "__sub");
			texts.Add(nameLabel);
			texts.Add(subLabel);
		}

		/// <summary>가운데에서 양 끝으로 옅어지는 어두운 띠. 부모를 채움</summary>
		public static void AddFade(VisualElement parent)
		{
			MenuWindow.Part(parent, USS_CLASS + "__fade").AddToClassList(USS_CLASS + "__fade--left");
			MenuWindow.Part(parent, USS_CLASS + "__fade").AddToClassList(USS_CLASS + "__fade--right");
		}

		public void SetData(Sprite sprite, string mainText, string subText)
		{
			icon.style.backgroundImage = new StyleBackground(sprite);
			icon.style.display = sprite == null ? DisplayStyle.None : StyleKeyword.Null;
			nameLabel.Text = mainText;
			subLabel.Text = subText;
			subLabel.style.display = string.IsNullOrEmpty(subText) ? DisplayStyle.None : DisplayStyle.Flex;
		}

		public void SetActive(bool active) => EnableInClassList(USS_ACTIVE, active);
	}
}
