using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>대화 선택지 줄. 포커스가 곧 고른 줄 (노란색). 누르기, Enter, F, 패드 확인으로 실행</summary>
	public sealed class TalkOptionRow : VisualElement
	{
		private const string USS_CLASS = "wm-talk-option";

		public TalkOption Option { get; }

		public TalkOptionRow(TalkOption option)
		{
			Option = option;
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(MenuWindow.ROW_CLASS);
			AddToClassList(USS_CLASS);
			focusable = true;

			MenuWindow.Text(this, USS_CLASS + "__label").text = option.Label;
			if (string.IsNullOrEmpty(option.Note) == false)
				MenuWindow.Text(this, USS_CLASS + "__note").text = option.Note;

			RegisterCallback<FocusInEvent>(_ => AddToClassList(MenuWindow.ROW_SELECTED_CLASS));
			RegisterCallback<FocusOutEvent>(_ => RemoveFromClassList(MenuWindow.ROW_SELECTED_CLASS));
			RegisterCallback<ClickEvent>(evt =>
			{
				evt.StopPropagation();
				Select();
			});
			RegisterCallback<NavigationSubmitEvent>(evt =>
			{
				evt.StopPropagation();
				Select();
			});
		}

		private void Select()
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			Option.Selected();
		}
	}
}
