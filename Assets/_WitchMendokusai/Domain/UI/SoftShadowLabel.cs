using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 글자 모양을 따라 부드럽게 번지는 그림자가 붙은 글자. 밝은 배경 위의 HUD 글자용
	// USS text-shadow 는 흐림을 주면 가는 글자에서 사라져서, 같은 글자를 뒤에 한 번 더 그려 흐림
	// 글꼴, 크기, 색, 정렬은 이 요소에 주면 두 글자가 물려받음. 그림자 모양은 SoftShadowLabel.uss
	public class SoftShadowLabel : VisualElement
	{
		public const string USS_ROOT = "wm-soft-shadow";
		public const string USS_SHADOW = USS_ROOT + "__shadow";
		public const string USS_TEXT = USS_ROOT + "__text";

		private readonly Label shadow = new() { pickingMode = PickingMode.Ignore };
		private readonly Label front = new() { pickingMode = PickingMode.Ignore };

		public SoftShadowLabel()
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_ROOT);
			shadow.AddToClassList(USS_SHADOW);
			front.AddToClassList(USS_TEXT);
			Add(shadow);
			Add(front);
		}

		public string Text
		{
			get => front.text;
			set
			{
				front.text = value;
				shadow.text = value;
			}
		}
	}
}
