using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 상자 보상 패널. 보상은 이벤트 발행 전 지급 완료, 그림은 ChestRewardScreen (UI Toolkit)
	public class UIChestReward : MonoBehaviour
	{
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField] private Sprite nyangSprite;
		[SerializeField] private SurvivalUIKind nyangKind = SurvivalUIKind.Speed;
		[SerializeField] private string closeText = "확인";
		[SerializeField, Tooltip("처음 여는 상자의 긴 연출. 횟수는 공개 스킨의 FullPlays")] private RewardRevealTiming fullTiming = new();
		[SerializeField, Tooltip("그 뒤의 짧은 연출")] private RewardRevealTiming shortTiming = new();

		private CardManager cardManager;
		private ChestRewardScreen screen;
		private float autoCloseSeconds;
		private float openedAt;

		public bool IsOpen => screen != null && screen.IsShown;
		// 상자 개봉 공개 중. 자동 닫기 대기 기준
		public bool IsRevealing => screen != null && screen.IsRevealing;

		public void Bind(CardManager manager) => cardManager = manager;

		private void OnEnable()
		{
			EventBusBridge.Subscribe<ChestOpenedEvent>(OnChestOpened);
			EventBusBridge.Subscribe<ChestClosedEvent>(OnChestClosed);
		}

		private void OnDisable()
		{
			EventBusBridge.Unsubscribe<ChestOpenedEvent>(OnChestOpened);
			EventBusBridge.Unsubscribe<ChestClosedEvent>(OnChestClosed);
			Hide();
		}

		private void OnDestroy() => screen?.Dispose();

		private void Update()
		{
			if (IsOpen == false || autoCloseSeconds <= 0f)
				return;
			// 자동 닫기 시간은 연출이 끝난 뒤부터
			if (IsRevealing)
				openedAt = Time.unscaledTime;
			screen.SetTimer(Mathf.Clamp01(1f - (Time.unscaledTime - openedAt) / autoCloseSeconds));
		}

		private void OnChestOpened(ChestOpenedEvent openedEvent)
		{
			screen ??= new ChestRewardScreen(UIRoot.Instance, theme, nyangSprite, nyangKind, closeText, () => cardManager.CloseChest());
			UIHideWhileChatting.Request(this, true);
			autoCloseSeconds = openedEvent.AutoCloseSeconds;
			openedAt = Time.unscaledTime;
			screen.SetTimerVisible(autoCloseSeconds > 0f);
			if (screen.Show(openedEvent.Rewards, SOManagerBridge.SelectedCardBuffer.Data, fullTiming, shortTiming))
				return;

			// 연출을 끈 설정이나 공개 스킨 없음
			foreach (ChestReward reward in openedEvent.Rewards)
			{
				if (reward.IsEvolution == false)
					continue;
				UiSfx.Play(UiSfxEvent.Evolve);
				break;
			}
		}

		private void OnChestClosed(ChestClosedEvent closedEvent) => Hide();

		private void Hide()
		{
			screen?.Hide();
			UIHideWhileChatting.Request(this, false);
		}
	}
}
