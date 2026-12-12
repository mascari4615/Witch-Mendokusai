using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 보스 처치 시 미보유 유물 3종 중 1종을 고르는 UI Toolkit 선택 오버레이
	public static class UIBossRelicChoice
	{
		private static VisualElement activeOverlay;
		private static GameObject activePauseOwner;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatic()
		{
			activeOverlay = null;
			activePauseOwner = null;
		}

		public static bool IsOpen => activeOverlay != null;

		public static void Close()
		{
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

			if (UIRoot.Instance == null || UIRoot.Instance.HudLayer == null)
			{
				onSelected(options[0]);
				return;
			}

			Close();
			activePauseOwner = pauseOwner;
			if (TimeManager.Instance != null && pauseOwner != null)
				TimeManager.Instance.Pause(pauseOwner);

			VisualElement overlay = new() { name = "BossRelicChoiceOverlay" };
			overlay.RegisterCallback<NavigationCancelEvent>(evt => evt.StopPropagation(), TrickleDown.TrickleDown);
			overlay.style.position = Position.Absolute;
			overlay.style.left = 0;
			overlay.style.right = 0;
			overlay.style.top = 0;
			overlay.style.bottom = 0;
			overlay.style.backgroundColor = new Color(0.04f, 0.04f, 0.08f, 0.72f);
			overlay.style.alignItems = Align.Center;
			overlay.style.justifyContent = Justify.Center;
			overlay.style.flexDirection = FlexDirection.Column;

			Label title = new("보스 토벌 유물 선택");
			title.style.fontSize = 28;
			title.style.color = new Color(1f, 0.88f, 0.42f, 1f);
			title.style.unityFontStyleAndWeight = FontStyle.Bold;
			title.style.marginBottom = 18;
			overlay.Add(title);

			VisualElement row = new();
			row.style.flexDirection = FlexDirection.Row;
			row.style.justifyContent = Justify.Center;
			row.style.alignItems = Align.Stretch;
			overlay.Add(row);

			Button firstCard = null;
			for (int i = 0; i < options.Count; i++)
			{
				RunRelicId relicId = options[i];
				RunRelicSpec spec = RunRelicInventory.SpecOf(relicId);
				Button card = new(() =>
				{
					UiSfx.Play(UiSfxEvent.Confirm);
					Close();
					onSelected(relicId);
				});
				if (firstCard == null)
					firstCard = card;
				card.style.width = 220;
				card.style.minHeight = 140;
				card.style.marginLeft = 8;
				card.style.marginRight = 8;
				card.style.paddingTop = 16;
				card.style.paddingBottom = 16;
				card.style.paddingLeft = 14;
				card.style.paddingRight = 14;
				card.style.backgroundColor = new Color(0.12f, 0.12f, 0.18f, 0.96f);
				card.style.borderTopWidth = 2;
				card.style.borderBottomWidth = 2;
				card.style.borderLeftWidth = 2;
				card.style.borderRightWidth = 2;
				card.style.borderTopColor = new Color(0.95f, 0.78f, 0.30f, 0.9f);
				card.style.borderBottomColor = new Color(0.95f, 0.78f, 0.30f, 0.9f);
				card.style.borderLeftColor = new Color(0.95f, 0.78f, 0.30f, 0.9f);
				card.style.borderRightColor = new Color(0.95f, 0.78f, 0.30f, 0.9f);
				card.style.flexDirection = FlexDirection.Column;
				card.style.justifyContent = Justify.Center;
				card.style.alignItems = Align.Center;

				Label nameLabel = new($"[{i + 1}] {spec.Name}");
				nameLabel.style.fontSize = 18;
				nameLabel.style.color = Color.white;
				nameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
				nameLabel.style.marginBottom = 6;
				card.Add(nameLabel);

				string statDelta = FormatStatDelta(spec);
				if (string.IsNullOrEmpty(statDelta) == false)
				{
					Label statLabel = new(statDelta);
					statLabel.style.fontSize = 12;
					statLabel.style.color = new Color(0.55f, 0.96f, 0.68f, 1f);
					statLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
					statLabel.style.marginBottom = 6;
					card.Add(statLabel);
				}

				Label descLabel = new(spec.EffectText);
				descLabel.style.fontSize = 14;
				descLabel.style.color = new Color(0.85f, 0.88f, 0.95f, 1f);
				descLabel.style.whiteSpace = WhiteSpace.Normal;
				card.Add(descLabel);

				row.Add(card);
			}

			activeOverlay = overlay;
			UIRoot.Instance.HudLayer.Add(overlay);
			if (firstCard != null)
				overlay.schedule.Execute(() => firstCard.Focus());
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
