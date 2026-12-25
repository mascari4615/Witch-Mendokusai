using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 장비 고르기, 상자 보상, 보스 유물의 공통 틀. 흐린 게임 화면 위에 머리, 카드 줄, 버튼 줄. 문법은 강화 카드 고르기 (CardChoiceScreen)
	public abstract class RewardScreen : IDisposable
	{
		private const string CHOICE = "wm-cardchoice";

		private readonly FullScreenFrame frame;
		private readonly BlurPanel blur;
		private VisualElement lastFocused;

		protected VisualElement Root => frame.Root;
		protected VisualElement Content => frame.Content;
		protected VisualElement Head { get; }
		protected RewardCardRow Row { get; }
		protected VisualElement Actions { get; }
		protected RewardReveal Reveal { get; }

		public bool IsShown { get; private set; }
		public bool IsRevealing => Reveal.IsRevealing;

		protected RewardScreen(UIRoot root, string name)
		{
			frame = root.CreateFullScreenFrame(root.ScreenLayer, name);
			Root.AddToClassList(CHOICE);
			Root.AddToClassList("wm-reward");
			blur = BlurPanel.AttachBehind(Root);
			Content.AddToClassList($"{CHOICE}__content");
			Head = AddPart(Content, new VisualElement(), "head");
			Row = new RewardCardRow();
			Content.Add(Row);
			Actions = AddPart(Content, new VisualElement(), "actions");
			// 불꽃과 번쩍임은 카드 위
			Reveal = new RewardReveal(Root, Content);
			Root.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
			SetShown(false);
		}

		public virtual void Hide()
		{
			Reveal.Cancel();
			SetShown(false);
		}

		public void Dispose()
		{
			Hide();
			Root.RemoveFromHierarchy();
		}

		protected void Open()
		{
			SetShown(true);
			Root.BringToFront();
		}

		// 배치 계산 전에는 포커스가 안 잡혀 다음 프레임에
		protected void FocusNextFrame(VisualElement element) => Root.schedule.Execute(() =>
		{
			if (IsShown)
				element.Focus();
		});

		// 여는 순간의 첫 포커스는 소리 없음
		protected void FocusFirst(VisualElement element)
		{
			lastFocused = element;
			FocusNextFrame(element);
		}

		protected void RegisterFocusSound(VisualElement element) => element.RegisterCallback<FocusInEvent>(_ =>
		{
			if (element == lastFocused)
				return;
			lastFocused = element;
			if (IsRevealing == false)
				UiSfx.Play(UiSfxEvent.FocusMove);
		});

		protected abstract VisualElement Step(VisualElement focused, NavigationMoveEvent.Direction direction);

		// 기본 이동은 화면 밖 HUD 로 나가므로 여기서 끝냄
		private void OnNavigationMove(NavigationMoveEvent evt)
		{
			if (IsRevealing == false)
				Step(Root.focusController?.focusedElement as VisualElement, evt.direction)?.Focus();
			evt.StopPropagation();
			Root.focusController?.IgnoreEvent(evt);
		}

		private void SetShown(bool isShown)
		{
			IsShown = isShown;
			Root.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
			blur.SetActive(isShown);
		}

		protected static VisualElement AddBadge(VisualElement head, Sprite icon)
		{
			VisualElement badge = AddPart(head, new VisualElement(), "badge");
			AddPart(badge, new VisualElement(), "badge-ring");
			AddPart(badge, new VisualElement(), "badge-diamond");
			AddPart(badge, new VisualElement(), "badge-icon").style.backgroundImage = new StyleBackground(icon);
			return badge;
		}

		protected static T AddPart<T>(VisualElement parent, T child, string part) where T : VisualElement
		{
			child.AddToClassList($"{CHOICE}__{part}");
			parent.Add(child);
			return child;
		}
	}
}
