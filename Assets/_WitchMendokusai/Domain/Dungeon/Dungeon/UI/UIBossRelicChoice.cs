using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 보스 처치 시 미보유 유물 3종 중 1종을 고르는 UI Toolkit 선택 오버레이 (DungeonHudOverlays.uss)
	public static class UIBossRelicChoice
	{
		private static VisualElement activeOverlay;
		private static GameObject activePauseOwner;
		private static Action hotkey1;
		private static Action hotkey2;
		private static Action hotkey3;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatic()
		{
			activeOverlay = null;
			activePauseOwner = null;
			hotkey1 = null;
			hotkey2 = null;
			hotkey3 = null;
		}

		public static bool IsOpen => activeOverlay != null;

		public static void Close()
		{
			UnregisterHotkeys();
			if (activeOverlay != null)
			{
				activeOverlay.RemoveFromHierarchy();
				activeOverlay = null;
			}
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

			VisualElement targetLayer = UIRoot.Instance != null ? (UIRoot.Instance.ScreenLayer ?? UIRoot.Instance.HudLayer) : null;
			if (targetLayer == null)
			{
				onSelected(options[0]);
				return;
			}

			Close();
			activePauseOwner = pauseOwner;
			if (TimeManager.Instance != null && pauseOwner != null)
				TimeManager.Instance.Pause(pauseOwner);

			VisualElement overlay = new() { name = "BossRelicChoiceOverlay" };
			overlay.AddToClassList("wm-relic-choice");
			BlurPanel.AttachBehind(overlay);
			overlay.RegisterCallback<NavigationCancelEvent>(evt => evt.StopPropagation(), TrickleDown.TrickleDown);

			// 머리글: 마름모 장식 + 영문 라벨 + 제목 + 금빛 구분선
			VisualElement header = new();
			header.AddToClassList("wm-relic-choice__header");
			VisualElement eyebrowRow = new();
			eyebrowRow.AddToClassList("wm-relic-choice__eyebrow-row");
			VisualElement leftCrest = new();
			leftCrest.AddToClassList("wm-relic-choice__crest");
			Label eyebrow = new("BOSS RELIC");
			eyebrow.AddToClassList("wm-relic-choice__eyebrow");
			VisualElement rightCrest = new();
			rightCrest.AddToClassList("wm-relic-choice__crest");
			eyebrowRow.Add(leftCrest);
			eyebrowRow.Add(eyebrow);
			eyebrowRow.Add(rightCrest);
			header.Add(eyebrowRow);

			Label title = new("보스 토벌 유물 선택");
			title.AddToClassList("wm-relic-choice__title");
			header.Add(title);

			VisualElement divider = new();
			divider.AddToClassList("wm-relic-choice__divider");
			header.Add(divider);
			overlay.Add(header);

			VisualElement row = new();
			row.AddToClassList("wm-relic-choice__row");
			overlay.Add(row);

			Button firstCard = null;
			List<Action> pickActions = new(options.Count);
			for (int i = 0; i < options.Count; i++)
			{
				RunRelicId relicId = options[i];
				RunRelicSpec spec = RunRelicInventory.SpecOf(relicId);
				Action pick = () =>
				{
					UiSfx.Play(UiSfxEvent.Confirm);
					Close();
					onSelected(relicId);
				};
				pickActions.Add(pick);

				Button card = new(pick);
				card.AddToClassList("wm-relic-card");
				if (firstCard == null)
					firstCard = card;

				// 상단 키 배지 + 등급 태그
				VisualElement top = new();
				top.AddToClassList("wm-relic-card__top");
				Label keyBadge = new($"{i + 1}");
				keyBadge.AddToClassList("wm-relic-card__key");
				Label tagLabel = new("RELIC");
				tagLabel.AddToClassList("wm-relic-card__tag");
				top.Add(keyBadge);
				top.Add(tagLabel);
				card.Add(top);

				// 본문: 마름모 문장 + 이름 + 스탯 칩 + 효과 설명
				VisualElement body = new();
				body.AddToClassList("wm-relic-card__body");

				VisualElement emblem = new();
				emblem.AddToClassList("wm-relic-card__emblem");
				VisualElement emblemCore = new();
				emblemCore.AddToClassList("wm-relic-card__emblem-core");
				emblem.Add(emblemCore);
				body.Add(emblem);

				Label nameLabel = new(spec.Name);
				nameLabel.AddToClassList("wm-relic-card__name");
				body.Add(nameLabel);

				List<string> statTokens = BuildStatChips(spec);
				if (statTokens.Count > 0)
				{
					VisualElement statsWrap = new();
					statsWrap.AddToClassList("wm-relic-card__stats");
					for (int s = 0; s < statTokens.Count; s++)
					{
						Label chip = new(statTokens[s]);
						chip.AddToClassList("wm-relic-card__stat-chip");
						statsWrap.Add(chip);
					}
					body.Add(statsWrap);
				}

				Label descLabel = new(spec.EffectText);
				descLabel.AddToClassList("wm-relic-card__desc");
				body.Add(descLabel);
				card.Add(body);

				// 하단 선택 안내 띠
				VisualElement footer = new();
				footer.AddToClassList("wm-relic-card__footer");
				Label cta = new("선택하기");
				cta.AddToClassList("wm-relic-card__cta");
				footer.Add(cta);
				card.Add(footer);

				row.Add(card);
			}

			Label hint = new("[1~3] 빠른 선택   |   [방향키 / 클릭] 선택");
			hint.AddToClassList("wm-relic-choice__hint");
			overlay.Add(hint);

			activeOverlay = overlay;
			RegisterHotkeys(pickActions);
			targetLayer.Add(overlay);
			if (firstCard != null)
				overlay.schedule.Execute(() => firstCard.Focus());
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

		public static List<string> BuildStatChips(RunRelicSpec spec)
		{
			List<string> chips = new(4);
			if (spec.DamageBonus > 0) chips.Add($"공격 +{spec.DamageBonus}");
			if (spec.AttackSpeedBonus > 0) chips.Add($"공속 +{spec.AttackSpeedBonus}");
			if (spec.CriticalChance > 0) chips.Add($"치명 +{spec.CriticalChance}%");
			if (spec.MovementSpeed > 0) chips.Add($"이속 +{spec.MovementSpeed}");
			return chips;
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
