using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// NPC 대화 화면. 아래 어둠 위 가운데에 이름과 대사, 오른쪽에 선택지 줄. 말풍선 틀과 초상 없음.
	/// 보이는 일만 맡고 진행은 UIChat, 선택지 내용은 UINPCMenu. 모양은 TalkMenu.uss
	/// </summary>
	public sealed class TalkView
	{
		private const string NAV_CLASS = "wm-talk-nav";
		private const string HIDDEN_TEXT_OPEN = "<color=#00000000>";
		private const long MILLISECONDS_PER_SECOND = 1000;

		private readonly TalkSettings settings;
		private readonly string lineHeightOpen;
		private readonly FullScreenFrame frame;
		private readonly Texture2D fadeTexture;
		private readonly Label nameLabel;
		private readonly Label lineLabel;
		private readonly VisualElement nextMark;
		private readonly ScrollView optionScroll;
		private readonly MenuFocus focus;
		private readonly List<TalkOptionRow> rows = new();
		private readonly StringBuilder lineBuilder = new();
		private IVisualElementScheduledItem pendingFocus;
		private TalkOptionRow lastFocused;
		private string line = string.Empty;

		public bool IsOpen { get; private set; }
		public bool HasOptions => rows.Count > 0;

		public TalkView(UIRoot uiRoot, TalkSettings settings)
		{
			this.settings = settings;
			lineHeightOpen = "<line-height=" + settings.LineHeight.ToString(CultureInfo.InvariantCulture) + "em>";
			frame = uiRoot.CreateFullScreenFrame(uiRoot.WindowsLayer, "Talk");
			VisualElement root = frame.Root;
			root.AddToClassList(MenuWindow.MENU_CLASS);
			root.AddToClassList("wm-talk");
			root.focusable = true;
			root.tabIndex = -1;

			fadeTexture = CreateFadeTexture(settings);
			VisualElement fade = MenuWindow.Part(root, "wm-talk__fade");
			fade.style.backgroundImage = fadeTexture;
			fade.SendToBack();

			FullMenuSettings menuSettings = uiRoot.FullMenuView.Settings;
			VisualElement stage = MenuWindow.Part(frame.Content, "wm-menu__stage");
			frame.Content.RegisterCallback<GeometryChangedEvent>(_ => MenuStage.Fit(frame.Content, stage, menuSettings.ReferenceHeight, menuSettings.MinimumWidth));

			VisualElement say = MenuWindow.Part(stage, "wm-talk__say");
			nameLabel = MenuWindow.Text(say, "wm-talk__name");
			lineLabel = MenuWindow.Text(say, "wm-talk__line");
			nextMark = MenuWindow.Part(stage, "wm-talk__next");
			say.RegisterCallback<GeometryChangedEvent>(_ => FitFade(fade, say));

			VisualElement optionArea = MenuWindow.Part(stage, "wm-talk__options");
			MenuWindow.Part(optionArea, "wm-talk__options-space");
			optionScroll = new ScrollView(ScrollViewMode.Vertical);
			optionScroll.AddToClassList("wm-talk__options-list");
			optionArea.Add(optionScroll);

			focus = new MenuFocus(root, NAV_CLASS, () => IsOpen && HasOptions, () => menuSettings.NavOverlapTolerance, () => menuSettings.NavAcrossWeight)
			{
				FocusFirst = FocusFirst,
				Step = Step,
			};
			root.RegisterCallback<FocusInEvent>(OnFocusIn);
			UIMotion.SetInstant(root, false);
		}

		public void Dispose()
		{
			frame.Root.RemoveFromHierarchy();
			Object.Destroy(fadeTexture);
		}

		public void Open()
		{
			if (IsOpen)
				return;
			IsOpen = true;
			SetLine(string.Empty, string.Empty);
			ClearOptions();
			UIMotion.Show(frame.Root);
		}

		public void Close()
		{
			if (IsOpen == false)
				return;
			IsOpen = false;
			pendingFocus?.Pause();
			UIMotion.Hide(frame.Root);
		}

		/// <summary>새 대사. 글자는 SetShownCharacters 로 드러냄</summary>
		public void SetLine(string speakerName, string newLine)
		{
			nameLabel.text = speakerName;
			nameLabel.style.display = string.IsNullOrEmpty(speakerName) ? DisplayStyle.None : DisplayStyle.Flex;
			line = newLine;
			SetShownCharacters(0);
			SetNextMark(false);
		}

		// 안 나온 글자도 투명하게 자리를 잡아 줄바꿈과 가운데 정렬이 흔들리지 않게. 낱말은 줄 끝에서 쪼개지지 않게 묶음
		public void SetShownCharacters(int count)
		{
			lineBuilder.Clear();
			lineBuilder.Append(lineHeightOpen).Append("<nobr>");
			for (int index = 0; index < line.Length; index++)
			{
				if (index == count)
					lineBuilder.Append(HIDDEN_TEXT_OPEN);
				if (line[index] == ' ')
					lineBuilder.Append("</nobr> <nobr>");
				else
					lineBuilder.Append(line[index]);
			}
			lineBuilder.Append("</nobr>");
			lineLabel.text = lineBuilder.ToString();
		}

		public void ShowWholeLine() => SetShownCharacters(line.Length);

		public void SetNextMark(bool isVisible) => nextMark.style.visibility = isVisible ? Visibility.Visible : Visibility.Hidden;

		/// <summary>선택지를 바꿔 띄움. 이름과 대사는 그대로 남음</summary>
		public void ShowOptions(IReadOnlyList<TalkOption> options)
		{
			ClearOptions();
			foreach (TalkOption option in options)
			{
				TalkOptionRow row = new(option);
				focus.Register(row);
				optionScroll.Add(row);
				rows.Add(row);
			}
			optionScroll.scrollOffset = Vector2.zero;
			pendingFocus = frame.Root.schedule.Execute(focus.FocusWhenReady).StartingIn((long)(settings.OptionFocusDelay * MILLISECONDS_PER_SECOND));
		}

		public void ClearOptions()
		{
			pendingFocus?.Pause();
			lastFocused = null;
			rows.Clear();
			optionScroll.Clear();
			// 뒤 화면의 버튼에 포커스가 남아 확인 키를 받지 않게
			frame.Root.Focus();
		}

		private bool FocusFirst()
		{
			if (HasOptions == false || rows[0].worldBound.width <= 0f)
				return false;
			if (lastFocused == null)
				rows[0].Focus();
			return true;
		}

		// 스크롤 밖의 줄도 위아래로 닿게 목록 순서로 옮김
		private VisualElement Step(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			int index = rows.IndexOf((TalkOptionRow)current);
			if (direction == NavigationMoveEvent.Direction.Up && index > 0)
				return rows[index - 1];
			if (direction == NavigationMoveEvent.Direction.Down && index < rows.Count - 1)
				return rows[index + 1];
			return null;
		}

		// 빈 곳을 누르면 화면 자신이 포커스를 받음. 고르던 줄로 되돌림
		private void OnFocusIn(FocusInEvent evt)
		{
			if (evt.target is TalkOptionRow row)
			{
				lastFocused = row;
				optionScroll.Reveal(row);
			}
			else if (evt.target == frame.Root && lastFocused != null)
			{
				lastFocused.Focus();
			}
		}

		// 어둠이 이름 위까지 덮게 대사 높이를 따라감
		private void FitFade(VisualElement fade, VisualElement say)
		{
			Rect screen = frame.Root.worldBound;
			if (screen.height <= 0f)
				return;
			float sayRatio = (screen.yMax - say.worldBound.yMin) / screen.height;
			fade.style.height = Length.Percent(sayRatio * settings.FadeHeightRatio * 100f);
		}

		// UI Toolkit 스타일에 그라데이션이 없어 세로 한 줄 그림으로
		private static Texture2D CreateFadeTexture(TalkSettings settings)
		{
			int height = settings.FadeTextureHeight;
			Texture2D texture = new(1, height, TextureFormat.RGBA32, false)
			{
				name = "TalkFade",
				wrapMode = TextureWrapMode.Clamp,
				hideFlags = HideFlags.HideAndDontSave,
			};
			for (int y = 0; y < height; y++)
			{
				Color color = settings.FadeColor;
				color.a = settings.FadeOpacity.Evaluate(1f - (y / (float)(height - 1)));
				texture.SetPixel(0, y, color);
			}
			texture.Apply(false, true);
			return texture;
		}
	}
}
