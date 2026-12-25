using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 시작 화면 첫 상태. 풍경과 로고, 깜빡이는 안내 한 줄만 보이고 아무 키를 누르면 메뉴가 떠오름
	public class TitleIntro : MonoBehaviour
	{
		[SerializeField] private LobbyManager lobbyManager;
		[SerializeField] private string pressText = "PRESS ANY KEY";
		[SerializeField] private float blinkPeriod = 2.4f;
		[SerializeField, Range(0f, 1f)] private float blinkMinAlpha = 0.6f;
		[Tooltip("안내 줄이 사라지는 시간. 메뉴가 떠오르는 시간은 LobbyMenu.uss")]
		[SerializeField] private float revealDuration = 0.45f;

		private SoftShadowLabel pressLabel;
		private IDisposable anyButtonListener;
		private bool revealed;
		private float revealStartTime;

		private void Start()
		{
			BuildPressLabel();
			anyButtonListener = InputManager.Instance.ListenAnyButtonOnce(Reveal);
		}

		// 모양과 자리는 LobbyMenu.uss. 씬 소속이라 로비를 떠나면 UIRoot 가 떼어 냄
		private void BuildPressLabel()
		{
			UIRoot uiRoot = UIRoot.Instance;
			FullMenuSettings settings = uiRoot.FullMenuView.Settings;
			FullScreenFrame frame = uiRoot.CreateFullScreenFrame(uiRoot.HudLayer, nameof(TitleIntro));
			frame.Root.pickingMode = PickingMode.Ignore;
			VisualElement stage = MenuWindow.Part(frame.Content, "wm-menu__stage");
			frame.Content.RegisterCallback<GeometryChangedEvent>(_ => MenuStage.Fit(frame.Content, stage, settings.ReferenceHeight, settings.MinimumWidth));
			pressLabel = new SoftShadowLabel { Text = pressText };
			pressLabel.AddToClassList("wm-title-press");
			stage.Add(pressLabel);
		}

		private void OnDestroy() => anyButtonListener?.Dispose();

		private void Update()
		{
			if (revealed == false)
			{
				float wave = (Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / blinkPeriod) + 1f) * 0.5f;
				pressLabel.style.opacity = Mathf.Lerp(blinkMinAlpha, 1f, wave);
				return;
			}
			float progress = revealDuration <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - revealStartTime) / revealDuration);
			float eased = 1f - (1f - progress) * (1f - progress);
			pressLabel.style.opacity = 1f - eased;
			if (progress >= 1f)
				enabled = false;
		}

		private void Reveal()
		{
			if (revealed)
				return;
			revealed = true;
			UiSfx.Play(UiSfxEvent.Confirm);
			revealStartTime = Time.unscaledTime;
			lobbyManager.ShowMenu();
		}
	}
}
