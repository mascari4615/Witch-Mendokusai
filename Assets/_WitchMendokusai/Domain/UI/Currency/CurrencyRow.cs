using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 오른쪽 아래 재화 한 줄: 아이콘과 숫자. 무엇인지는 아이콘이 말하므로 이름 글자 없음
	// 그리기만 맡고 값과 숨는 때는 CurrencyRowView 가 넘김. 자리, 크기, 아이콘은 CurrencyRow.uss
	public class CurrencyRow : VisualElement
	{
		public const string USS_ROOT = "wm-currency";
		public const string USS_NYANG = USS_ROOT + "--nyang";
		public const string USS_DOLLS = USS_ROOT + "--dolls";
		public const string USS_HIDDEN = USS_ROOT + "--hidden";
		public const string USS_ICON = USS_ROOT + "__icon";
		public const string USS_VALUE = USS_ROOT + "__value";

		private readonly SoftShadowLabel valueLabel = new();

		/// <param name="kindClass">재화 종류 (USS_NYANG, USS_DOLLS). 자리와 아이콘을 정함</param>
		public CurrencyRow(string kindClass)
		{
			name = "CurrencyRow";
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_ROOT);
			AddToClassList(kindClass);

			VisualElement icon = new() { pickingMode = PickingMode.Ignore };
			icon.AddToClassList(USS_ICON);
			valueLabel.AddToClassList(USS_VALUE);
			Add(icon);
			Add(valueLabel);
		}

		public string Value
		{
			get => valueLabel.Text;
			set => valueLabel.Text = value;
		}

		public void SetVisible(bool isVisible) => EnableInClassList(USS_HIDDEN, isVisible == false);
	}
}
