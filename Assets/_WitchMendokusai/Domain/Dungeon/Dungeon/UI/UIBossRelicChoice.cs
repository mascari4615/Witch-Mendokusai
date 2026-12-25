using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 보스 처치 시 미보유 유물 3종 중 1종을 고르는 선택. 정지, 숫자 키, 고른 뒤 처리. 그림은 BossRelicScreen
	public static class UIBossRelicChoice
	{
		private const string TITLE = "보스 유물";

		private static BossRelicScreen screen;
		private static GameObject activePauseOwner;
		private static Action hotkey1;
		private static Action hotkey2;
		private static Action hotkey3;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatic()
		{
			screen = null;
			activePauseOwner = null;
			hotkey1 = null;
			hotkey2 = null;
			hotkey3 = null;
		}

		public static bool IsOpen => screen != null && screen.IsShown;

		public static void Close()
		{
			UnregisterHotkeys();
			screen?.Hide();
			if (activePauseOwner != null)
			{
				if (TimeManager.Instance != null)
					TimeManager.Instance.Resume(activePauseOwner);
				activePauseOwner = null;
			}
		}

		public static void Show(GameObject pauseOwner, IReadOnlyList<RunRelicId> options, Action<RunRelicId> onSelected)
		{
			if (options == null || options.Count == 0 || onSelected == null)
				return;

			if (UIRoot.Instance == null || UIRoot.Instance.ScreenLayer == null)
			{
				onSelected(options[0]);
				return;
			}

			Close();
			activePauseOwner = pauseOwner;
			if (TimeManager.Instance != null && pauseOwner != null)
				TimeManager.Instance.Pause(pauseOwner);

			List<Action> pickActions = new(options.Count);
			foreach (RunRelicId relicId in options)
			{
				pickActions.Add(() =>
				{
					UiSfx.Play(UiSfxEvent.Confirm);
					Close();
					onSelected(relicId);
				});
			}

			if (screen == null || screen.IsAttached == false)
				screen = new BossRelicScreen(UIRoot.Instance, TITLE);
			screen.Show(options, pickActions);
			RegisterHotkeys(pickActions);
		}

		private static void RegisterHotkeys(List<Action> pickActions)
		{
			if (InputManager.Instance == null)
				return;
			if (pickActions.Count > 0)
			{
				hotkey1 = pickActions[0];
				InputManager.Instance.RegisterInputEvent(InputEventType.HotbarSlot1, InputEventResponseType.Performed, hotkey1);
			}
			if (pickActions.Count > 1)
			{
				hotkey2 = pickActions[1];
				InputManager.Instance.RegisterInputEvent(InputEventType.HotbarSlot2, InputEventResponseType.Performed, hotkey2);
			}
			if (pickActions.Count > 2)
			{
				hotkey3 = pickActions[2];
				InputManager.Instance.RegisterInputEvent(InputEventType.HotbarSlot3, InputEventResponseType.Performed, hotkey3);
			}
		}

		private static void UnregisterHotkeys()
		{
			if (InputManager.Instance != null)
			{
				if (hotkey1 != null) InputManager.Instance.UnregisterInputEvent(InputEventType.HotbarSlot1, InputEventResponseType.Performed, hotkey1);
				if (hotkey2 != null) InputManager.Instance.UnregisterInputEvent(InputEventType.HotbarSlot2, InputEventResponseType.Performed, hotkey2);
				if (hotkey3 != null) InputManager.Instance.UnregisterInputEvent(InputEventType.HotbarSlot3, InputEventResponseType.Performed, hotkey3);
			}
			hotkey1 = null;
			hotkey2 = null;
			hotkey3 = null;
		}

		public static string FormatStatDelta(RunRelicSpec spec)
		{
			System.Text.StringBuilder sb = new();
			if (spec.DamageBonus > 0) sb.Append($"공격 +{spec.DamageBonus}  ");
			if (spec.AttackSpeedBonus > 0) sb.Append($"공속 +{spec.AttackSpeedBonus}  ");
			if (spec.CriticalChance > 0) sb.Append($"치명 +{spec.CriticalChance}%  ");
			if (spec.MovementSpeed > 0) sb.Append($"이속 +{spec.MovementSpeed}  ");
			return sb.ToString().TrimEnd();
		}
	}
}
