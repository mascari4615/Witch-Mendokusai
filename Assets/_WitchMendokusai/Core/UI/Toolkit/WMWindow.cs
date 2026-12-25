using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	public enum WindowSize
	{
		Small,
		Large
	}

	[UxmlElement]
	public partial class WMWindow : VisualElement
	{
		public const string USS_CLASS = "wm-window";
		public const string USS_HEADER = "wm-window__header";
		public const string USS_TITLE = "wm-window__title";
		public const string USS_CLOSE = "wm-window__close";
		public const string USS_CONTENT = "wm-window__content";
		public const string USS_SIZE_TOGGLE = "wm-window__size-toggle";
		public const string USS_SIZE_SMALL = "wm-window--small";
		public const string USS_SIZE_LARGE = "wm-window--large";
		public const string USS_LINE = "wm-window__line";
		public const string USS_CORNER = "wm-window__corner";
		public const string NAV_CLASS = "wm-nav";

		[UxmlAttribute] public string WindowId { get; set; }
		[UxmlAttribute] public string Title { get; set; }

		// 닫힘 애니메이션 중에도 display 켜짐, 열림 여부는 별도 값
		public bool IsOpen { get; private set; }
		public VisualElement Content { get; private set; }
		public WindowSize CurrentSize { get; private set; } = WindowSize.Small;
		public bool IsSizeToggleEnabled { get; private set; }

		/// <summary>창이 열릴 때 키 선택을 줄 칸. 없으면 머리 줄 밖 첫 NAV_CLASS 칸.</summary>
		public Func<VisualElement> InitialFocus { get; set; }

		/// <summary>이 창의 연출 묶음. null 이면 UIFxSettings.windowProfile</summary>
		public UIFxProfile Profile { get; set; }

		/// <summary>화면 전체를 덮는 창 (MenuWindow). 저장된 자리와 크기, 떠 있는 창의 연출을 쓰지 않음</summary>
		public virtual bool IsFullScreen => false;

		/// <summary>취소 키가 창을 닫기 전에 먼저 할 일 (집은 물건 내려놓기). 처리했으면 true, 창은 그대로</summary>
		public Func<bool> CancelHandler { get; set; } = () => false;

		/// <summary>방향 키의 다음 칸을 창이 먼저 정함. null 이면 화면 자리로 찾음</summary>
		public Func<VisualElement, NavigationMoveEvent.Direction, VisualElement> NavigationStep { get; set; } = (_, _) => null;

		private UIFxProfile CurrentProfile => IsFullScreen ? null : (Profile != null ? Profile : UIFxSettings.Instance.windowProfile);

		private UIPanelMotion CurrentMotion => CurrentProfile != null ? CurrentProfile.panelMotion : null;

		/// <summary>열기를 부른 칸. 자식 화면 확대 같은 움직임의 출발점</summary>
		public VisualElement OpenSource { get; set; }

		public event Action OnOpened = delegate { };
		public event Action OnClosed = delegate { };
		public event Action<WindowSize> OnSizeChanged = delegate { };

		private readonly VisualElement header;
		private readonly Label titleLabel;
		private readonly Button closeButton;
		private Button sizeToggleButton;
		private WindowManager windowManager;

		[UxmlAttribute] public float NavOverlapTolerance { get; set; } = 4f;
		[UxmlAttribute] public float NavAcrossWeight { get; set; } = 2f;
		[UxmlAttribute] public long FocusDelayMs { get; set; } = 50;

		public WMWindow()
		{
			AddToClassList(USS_CLASS);
			AddToClassList(UIMotion.POP);
			focusable = true;
			pickingMode = PickingMode.Position;

			header = new VisualElement();
			header.AddToClassList(USS_HEADER);
			Add(header);

			titleLabel = new Label();
			titleLabel.AddToClassList(USS_TITLE);
			titleLabel.pickingMode = PickingMode.Ignore;
			header.Add(titleLabel);

			closeButton = new Button(Close)
			{
				text = "X"
			};
			closeButton.AddToClassList(USS_CLOSE);
			header.Add(closeButton);

			Content = new VisualElement();
			Content.AddToClassList(USS_CONTENT);
			Add(Content);

			VisualElement line = new() { pickingMode = PickingMode.Ignore };
			line.AddToClassList(USS_LINE);
			Add(line);
			VisualElement corner = new() { pickingMode = PickingMode.Ignore };
			corner.AddToClassList(USS_CORNER);
			Add(corner);

			closeButton.AddToClassList(NAV_CLASS);
			RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
			RegisterCallback<FocusInEvent>(evt => windowManager?.SetNavigating(evt.target is VisualElement element && element.ClassListContains(NAV_CLASS)));
			RegisterCallback<FocusOutEvent>(_ => windowManager?.SetNavigating(false));

			header.AddManipulator(new WMWindowDragManipulator(this));

			RegisterCallback<PointerDownEvent>(_ => BringToFront());
			RegisterCallback<AttachToPanelEvent>(OnAttached);
			RegisterCallback<DetachFromPanelEvent>(OnDetached);

			IsOpen = false;
			UIMotion.SetInstant(this, false);
			UIIdleFx.Attach(Content, () => CurrentProfile != null ? CurrentProfile.idleEffect : null);
			UIFocusFx.Attach(Content, () => CurrentProfile);
		}

		private void OnAttached(AttachToPanelEvent evt)
		{
			titleLabel.text = string.IsNullOrEmpty(Title) ? string.Empty : $"< {Title} >";
			// TASK-WM-133 — panel-root owner-push 된 WindowManager 를 attach 시
			// 1회 해결·캐싱(Core IUIWindowServices facet). detach 시 조상 walk
			// 불가 타이밍 안전. static Instance reach 제거.
			windowManager = this.GetUIWindowServices()?.WindowManager;
			windowManager?.Register(this);
			RestorePosition();
			RestoreSize();
		}

		private void OnDetached(DetachFromPanelEvent evt)
		{
			windowManager?.SetNavigating(false);
			windowManager?.NotifyClosed(this);
			windowManager?.Unregister(this);
			windowManager = null;
		}

		public void Open()
		{
			bool wasOpen = IsOpen;
			if (wasOpen == false && IsFullScreen == false && CurrentMotion == null)
				UIMotion.UseStyle(this, UIFxSettings.Instance.windowMotion);
			windowManager?.CloseOverlapping(this);
			SetVisibleInternal(true);
			BringToFront();
			if (wasOpen == false && IsFullScreen == false)
			{
				UIShine.Sweep(this);
				UISparkle.Burst(this);
				UIShine.StaggerGrid(Content);
			}
			UiSfx.Play(UiSfxEvent.WindowOpen);
			OnOpened.Invoke();
			schedule.Execute(FocusInitial).ExecuteLater(FocusDelayMs);
		}

		public void Close()
		{
			if (focusController?.focusedElement is VisualElement focused && Contains(focused))
				focused.Blur();
			SavePosition();
			UIFocusFx.Reset(Content);
			SetVisibleInternal(false);
			UiSfx.Play(UiSfxEvent.WindowClose);
			windowManager?.NotifyClosed(this);
			OnClosed.Invoke();
		}

		public void Toggle()
		{
			if (IsOpen)
				Close();
			else
				Open();
		}

		public void OnDragEnd() => SavePosition();

		/// <summary>지금 방향 키가 닿을 수 있는 칸</summary>
		public List<VisualElement> CollectNavigable()
		{
			List<VisualElement> result = new();
			this.Query<VisualElement>(className: NAV_CLASS).ForEach(element =>
			{
				if (element.enabledInHierarchy && IsShown(element) && element.worldBound.width > 0f)
					result.Add(element);
			});
			return result;
		}

		// 닫힌 판 안의 칸은 자기 display 가 켜져 있고 크기도 남으므로 부모까지 확인
		private bool IsShown(VisualElement element)
		{
			for (VisualElement current = element; current != null && current != this; current = current.parent)
			{
				if (current.resolvedStyle.display == DisplayStyle.None)
					return false;
			}
			return true;
		}

		protected void FocusInitial()
		{
			if (IsOpen == false)
				return;
			VisualElement target = InitialFocus?.Invoke();
			if (target != null)
			{
				target.Focus();
				return;
			}
			foreach (VisualElement candidate in CollectNavigable())
			{
				if (header.Contains(candidate) == false)
				{
					candidate.Focus();
					return;
				}
			}
		}

		// 표시된 칸이 없는 창은 기본 이동 유지. 칸이 있으면 창 밖으로 포커스가 나가지 않음
		private void OnNavigationMove(NavigationMoveEvent evt)
		{
			List<VisualElement> candidates = CollectNavigable();
			if (candidates.Count == 0)
				return;

			evt.StopPropagation();
			focusController?.IgnoreEvent(evt);

			VisualElement current = focusController?.focusedElement as VisualElement;
			if (current == null || candidates.Contains(current) == false)
			{
				FocusInitial();
				return;
			}

			VisualElement next = NavigationStep(current, evt.direction) ?? WMFocusNavigation.FindNext(current, candidates, evt.direction, NavOverlapTolerance, NavAcrossWeight);
			if (next == null)
				return;
			WMFocusNavigation.MoveFocus(next);
			next.GetFirstAncestorOfType<ScrollView>()?.Reveal(next);
		}

		private void SetVisibleInternal(bool visible)
		{
			IsOpen = visible;
			UIPanelMotion motion = CurrentMotion;
			if (motion != null)
				motion.Play(this, visible, OpenSource);
			else if (visible)
				UIMotion.Show(this);
			else
				UIMotion.Hide(this);
		}

		private void RestorePosition()
		{
			if (string.IsNullOrEmpty(WindowId) || IsFullScreen)
				return;

			Vector2? saved = WindowLayoutBridge.GetPosition(WindowId);
			if (saved.HasValue == false)
				return;

			Vector2 position = saved.Value;

			// 화면 밖 위치 clamp — 헤더가 보이도록 최소 일부는 화면 안에 유지
			float screenWidth = Screen.width;
			float screenHeight = Screen.height;
			position.x = Mathf.Clamp(position.x, 0, Mathf.Max(0, screenWidth - 60));
			position.y = Mathf.Clamp(position.y, 0, Mathf.Max(0, screenHeight - 30));

			style.left = position.x;
			style.top = position.y;
		}

		private void SavePosition()
		{
			if (string.IsNullOrEmpty(WindowId) || IsFullScreen)
				return;

			Vector2 position = new(resolvedStyle.left, resolvedStyle.top);
			WindowLayoutBridge.SetPosition(WindowId, position);
		}

		public void EnableSizeToggle()
		{
			if (IsSizeToggleEnabled)
				return;

			IsSizeToggleEnabled = true;

			sizeToggleButton = new Button(ToggleSize);
			sizeToggleButton.AddToClassList(USS_SIZE_TOGGLE);

			// closeButton 직전에 삽입 (header 우측, X 왼쪽)
			int closeIndex = header.IndexOf(closeButton);
			header.Insert(closeIndex, sizeToggleButton);

			ApplySizeClass();
		}

		public void SetSize(WindowSize size)
		{
			if (CurrentSize == size && IsSizeToggleEnabled)
				return;

			CurrentSize = size;
			ApplySizeClass();
			SaveSize();
			OnSizeChanged.Invoke(size);
		}

		private void ToggleSize()
		{
			SetSize(CurrentSize == WindowSize.Small ? WindowSize.Large : WindowSize.Small);
		}

		private void ApplySizeClass()
		{
			EnableInClassList(USS_SIZE_SMALL, CurrentSize == WindowSize.Small);
			EnableInClassList(USS_SIZE_LARGE, CurrentSize == WindowSize.Large);

			if (sizeToggleButton != null)
			{
				// Small 일 때 → 클릭하면 large (▣). Large 일 때 → small 로 (▢).
				sizeToggleButton.text = CurrentSize == WindowSize.Small ? "▣" : "▢";
			}
		}

		private void SaveSize()
		{
			if (string.IsNullOrEmpty(WindowId) || IsSizeToggleEnabled == false)
				return;

			WindowLayoutBridge.SetExpanded(WindowId, CurrentSize == WindowSize.Large);
		}

		private void RestoreSize()
		{
			if (string.IsNullOrEmpty(WindowId) || IsSizeToggleEnabled == false)
				return;

			bool? saved = WindowLayoutBridge.GetExpanded(WindowId);
			if (saved.HasValue == false)
				return;

			CurrentSize = saved.Value ? WindowSize.Large : WindowSize.Small;
			ApplySizeClass();
		}
	}
}
