using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 던전 입장창 확장 패널 (4B: 일일 시드 챌린지, 3슬롯 프리셋, 캐릭터 패시브, 마을 식사/연마 버프)
	public partial class UIDungeonEntranceToolkit
	{
		private Label dollPassiveLabel;
		private Label preRunBuffLabel;
		private Label dailyChallengeLabel;
		private Label presetStatusLabel;

		private void BuildEntranceExpansionSection(VisualElement detail)
		{
			VisualElement section = AddSection(detail, "__section--expansion");
			AddHeader(section, "출정 준비");

			dollPassiveLabel = new Label();
			dollPassiveLabel.style.fontSize = 13;
			dollPassiveLabel.style.color = new Color(0.95f, 0.88f, 0.55f, 1f);
			section.Add(dollPassiveLabel);

			preRunBuffLabel = new Label();
			preRunBuffLabel.style.fontSize = 12;
			preRunBuffLabel.style.color = new Color(0.75f, 0.92f, 0.82f, 1f);
			section.Add(preRunBuffLabel);

			VisualElement dailyRow = new();
			dailyRow.style.flexDirection = FlexDirection.Row;
			dailyRow.style.alignItems = Align.Center;
			dailyRow.style.marginTop = 4;

			dailyChallengeLabel = new Label();
			dailyChallengeLabel.style.fontSize = 12;
			dailyChallengeLabel.style.flexGrow = 1;
			dailyChallengeLabel.style.color = Color.white;
			dailyRow.Add(dailyChallengeLabel);

			Button dailyEnterBtn = new(EnterDailyChallenge) { text = "일일 챌린지" };
			StyleExpansionButton(dailyEnterBtn, accent: true);
			dailyRow.Add(dailyEnterBtn);
			horizontalFocusOrder.Add(dailyEnterBtn);
			section.Add(dailyRow);

			VisualElement presetRow = new();
			presetRow.style.flexDirection = FlexDirection.Row;
			presetRow.style.flexWrap = Wrap.Wrap;
			presetRow.style.alignItems = Align.Center;
			presetRow.style.marginTop = 6;

			for (int i = 0; i < RunLoadoutPresetBook.SLOT_COUNT; i++)
			{
				int slotIdx = i;
				Button saveBtn = new(() => SavePresetSlot(slotIdx)) { text = $"P{slotIdx + 1} 저장" };
				StyleExpansionButton(saveBtn, accent: false);
				presetRow.Add(saveBtn);
				horizontalFocusOrder.Add(saveBtn);

				Button loadBtn = new(() => LoadPresetSlot(slotIdx)) { text = $"P{slotIdx + 1} 불러오기" };
				StyleExpansionButton(loadBtn, accent: false);
				presetRow.Add(loadBtn);
				horizontalFocusOrder.Add(loadBtn);
			}
			section.Add(presetRow);

			presetStatusLabel = new Label();
			presetStatusLabel.style.fontSize = 11;
			presetStatusLabel.style.color = new Color(0.82f, 0.85f, 0.92f, 1f);
			section.Add(presetStatusLabel);
		}

		private void RefreshEntranceExpansion()
		{
			if (dollPassiveLabel == null || dataManager == null)
				return;

			DollTraitPassiveSpec passive = DollTraitPassiveRules.ResolveForDollId(dataManager.CurDollID);
			dollPassiveLabel.text = $"고유 패시브: {passive.Name} ({passive.Description})";

			string buffSummary = OrePolishBuffStorage.PeekPreRunBuffSummary();
			preRunBuffLabel.text = string.IsNullOrEmpty(buffSummary) ? "마을 준비 버프: 없음" : $"마을 준비 버프: {buffSummary}";

			DailyChallengeSpec daily = DailyChallengeRules.SpecForDate(DateTime.UtcNow);
			dailyChallengeLabel.text = $"오늘의 시드: {daily.Title} ({daily.Summary})";
			dailyChallengeLabel.tooltip = $"날짜 시드 #{daily.Seed}\n{daily.Title}: {daily.Summary}";

			RefreshPresetSummary();
		}

		private void RefreshPresetSummary()
		{
			if (presetStatusLabel == null)
				return;
			RunLoadoutPresetBook book = RunLoadoutPresetStorage.LoadBook();
			System.Text.StringBuilder sb = new();
			for (int i = 0; i < RunLoadoutPresetBook.SLOT_COUNT; i++)
			{
				if (i > 0)
					sb.Append("  |  ");
				if (book.TryLoadSlot(i, out LoadoutPresetSlot slot))
				{
					int cCount = slot.ConstraintIds != null ? slot.ConstraintIds.Length : 0;
					sb.Append($"P{i + 1}: 위협{slot.ThreatLevel}/제약{cCount}");
				}
				else
				{
					sb.Append($"P{i + 1}: 비어 있음");
				}
			}
			presetStatusLabel.text = sb.ToString();
		}

		private void EnterDailyChallenge()
		{
			if (CurDungeon == null)
				return;
			UiSfx.Play(UiSfxEvent.Confirm);
			PanelGroup.ClosePanel();
			dungeonManager.StartDailyChallenge(CurDungeon);
		}

		private void SavePresetSlot(int slotIndex)
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			bool ok = RunLoadoutPresetStorage.SaveCurrentRunLoadout(slotIndex, $"프리셋 {slotIndex + 1}", dataManager, CurDungeon, selectedThreatLevel);
			if (presetStatusLabel != null)
				presetStatusLabel.text = ok ? $"프리셋 {slotIndex + 1} 저장 완료 (위협 {selectedThreatLevel})" : "프리셋 저장 실패";
		}

		private void LoadPresetSlot(int slotIndex)
		{
			RunLoadoutPresetBook book = RunLoadoutPresetStorage.LoadBook();
			if (book.TryLoadSlot(slotIndex, out LoadoutPresetSlot slot) == false)
			{
				if (presetStatusLabel != null)
					presetStatusLabel.text = $"프리셋 {slotIndex + 1} 비어 있음";
				return;
			}
			UiSfx.Play(UiSfxEvent.Confirm);
			selectedThreatLevel = Mathf.Clamp(slot.ThreatLevel, 0, dungeonManager.GetMaxThreatLevel(CurDungeon));
			RestorePresetConstraints(slot.ConstraintIds);
			UpdateThreatRow();
			constraintUI.UpdateUI();
			if (presetStatusLabel != null)
				presetStatusLabel.text = $"프리셋 {slotIndex + 1} 적용 완료 (위협 {selectedThreatLevel}, 제약 {CurDungeon.SelectedConstraints().Count}개)";
		}

		private void RestorePresetConstraints(int[] constraintIds)
		{
			if (CurDungeon == null || CurDungeon.Constraints == null)
				return;
			System.Collections.Generic.HashSet<int> wanted = new();
			if (constraintIds != null)
			{
				for (int i = 0; i < constraintIds.Length; i++)
					wanted.Add(constraintIds[i]);
			}
			for (int i = 0; i < CurDungeon.Constraints.Count; i++)
			{
				DungeonConstraint c = CurDungeon.Constraints[i];
				if (c == null)
					continue;
				bool shouldEnable = wanted.Contains(c.ID) && CurDungeon.IsConstraintUnlocked(c);
				CurDungeon.ConstraintSelected[c.ID] = shouldEnable;
			}
		}

		private static void StyleExpansionButton(Button button, bool accent)
		{
			button.style.fontSize = accent ? 12 : 11;
			button.style.paddingTop = 4;
			button.style.paddingBottom = 4;
			button.style.paddingLeft = 8;
			button.style.paddingRight = 8;
			button.style.marginRight = 4;
			button.style.marginBottom = 3;
			button.style.borderTopLeftRadius = 6;
			button.style.borderTopRightRadius = 6;
			button.style.borderBottomLeftRadius = 6;
			button.style.borderBottomRightRadius = 6;
			button.style.borderTopWidth = 1;
			button.style.borderBottomWidth = 1;
			button.style.borderLeftWidth = 1;
			button.style.borderRightWidth = 1;
			Color borderColor = accent ? new Color(0.95f, 0.78f, 0.30f, 0.9f) : new Color(0.55f, 0.58f, 0.68f, 0.6f);
			button.style.borderTopColor = borderColor;
			button.style.borderBottomColor = borderColor;
			button.style.borderLeftColor = borderColor;
			button.style.borderRightColor = borderColor;
			button.style.backgroundColor = accent ? new Color(0.24f, 0.19f, 0.08f, 0.92f) : new Color(0.14f, 0.15f, 0.22f, 0.85f);
			button.style.color = accent ? new Color(1f, 0.92f, 0.62f, 1f) : Color.white;
		}
	}
}
