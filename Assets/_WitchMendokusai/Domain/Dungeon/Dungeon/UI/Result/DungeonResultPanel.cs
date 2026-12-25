using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 판이 끝난 뒤의 결과 화면. 왼쪽 마름모에 승패, 오른쪽 판에 시간, 처치, 보상, 이번 판의 장비.
	/// 값은 차례로 세어 올라가고, 그동안의 확인 키와 취소 키는 연출만 끝냄. 취소 키는 돌아가기
	/// </summary>
	public class DungeonResultPanel : MenuWindowPanel
	{
		public const string USS_DEFEAT = "wm-result--defeat";
		public const string USS_VALUE_HIDDEN = "wm-result__value--hidden";
		public const string USS_CELL_HIDDEN = "wm-result__cell--hidden";

		private const string BATTLE_HUD_NAME = "[Block] Lower";
		private const string CLEAR_TITLE = "승리";
		private const string DEFEAT_TITLE = "패배";
		private const string COPY_LABEL = "빌드 복사";
		private const string COPIED_LABEL = "복사됨";
		private const float COPIED_SECONDS = 2f;
		private const float ITEM_PICTURE_SIZE = 52f;
		private const float EQUIPMENT_PICTURE_SIZE = 48f;

		private SurvivalUITheme theme;
		private GameObject pauseKey;
		private bool isHolding;
		private CanvasGroup battleHudGroup;

		private Label titleLabel;
		private ResultValue timeValue;
		private ResultValue killValue;
		private ResultValue nyangValue;
		private ScrollView itemList;
		private VisualElement equipmentList;
		private Label copyLabel;
		private Button retryButton;
		private readonly List<VisualElement> cells = new();
		private Sequence reveal;

		private DungeonManager dungeonManager;
		private SOManager soManager;
		private TimeManager timeManager;
		private CardManager cardManager;

		public override string Name => "던전 결과";
		protected override string WindowId => "DungeonResult";
		public string LastBuildSnapshot { get; private set; } = string.Empty;
		public bool IsRevealing => reveal != null && reveal.IsActive();

		[Inject]
		public void Construct(DungeonManager dungeonManager, SOManager soManager, TimeManager timeManager, CardManager cardManager)
		{
			this.dungeonManager = dungeonManager;
			this.soManager = soManager;
			this.timeManager = timeManager;
			this.cardManager = cardManager;
		}

		/// <summary>패널 묶음이 Init 을 부르기 전에</summary>
		/// <param name="newPauseKey">정지 열쇠. 이 컴포넌트가 붙는 UIRoot 오브젝트를 쓰면 다른 화면의 정지를 풀어 버림</param>
		public void SetSettings(SurvivalUITheme newTheme, GameObject newPauseKey)
		{
			theme = newTheme;
			pauseKey = newPauseKey;
		}

		protected override void Build()
		{
			VisualElement emblem = MenuWindow.Part(Window.Stage, "wm-result__emblem");
			MenuWindow.Part(emblem, "wm-result__diamond-line");
			MenuWindow.Part(emblem, "wm-result__diamond");
			titleLabel = MenuWindow.Text(emblem, "wm-result__title");

			VisualElement board = MenuWindow.Part(Window.Stage, "wm-menu-detail");
			board.AddToClassList(MenuWindow.TILE_CLASS);
			board.AddToClassList("wm-result__board");

			VisualElement scores = MenuWindow.Part(board, "wm-result__scores");
			timeValue = new ResultValue(scores, "시간", FormatTime);
			killValue = new ResultValue(scores, "처치", FormatNumber);

			MenuWindow.Part(board, "wm-result__line");
			nyangValue = new ResultValue(board, "보상", FormatNumber);
			nyangValue.AddCoin();
			itemList = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
			itemList.AddToClassList("wm-result__items");
			itemList.contentContainer.AddToClassList("wm-result__cells");
			board.Add(itemList);

			MenuWindow.Part(board, "wm-result__line");
			VisualElement equipmentHead = MenuWindow.Part(board, "wm-result__equipment-head");
			MenuWindow.Text(equipmentHead, "wm-result__name").text = "장비";
			Button copyButton = AddButton(equipmentHead, CopyBuildSnapshot, "wm-menu-sub-action", "wm-result__copy");
			copyLabel = MenuWindow.Text(copyButton, "wm-result__copy-label");
			equipmentList = MenuWindow.Part(board, "wm-result__cells");

			Button returnButton = AddButton(board, Continue, "wm-menu-sub-action", "wm-result__return");
			MenuWindow.Text(returnButton, "wm-menu-sub-action__label").text = "돌아가기";
			KeyHint.KeyOnly(MenuWindow.Text(returnButton, "wm-result__key")).text = "ESC";
			retryButton = AddButton(board, Retry, MenuWindow.TILE_CLASS, "wm-menu-action");
			MenuWindow.Text(retryButton, "wm-menu-action__label").text = "다시 도전";

			Window.InitialFocus = () => retryButton;
			Window.CancelHandler = HandleCancel;
			Window.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
			Window.OnOpened += Hold;
			Window.OnClosed += Release;
		}

		private static Button AddButton(VisualElement parent, Action onClick, params string[] classNames)
		{
			Button button = new(onClick);
			foreach (string className in classNames)
				button.AddToClassList(className);
			button.AddToClassList(WMWindow.NAV_CLASS);
			parent.Add(button);
			return button;
		}

		protected override void OnDestroy()
		{
			Release();
			base.OnDestroy();
		}

		private void Hold()
		{
			isHolding = true;
			timeManager.Pause(pauseKey);
			UIHideWhileChatting.Request(this, true);
			SetBattleHudVisible(false);
		}

		// 열린 채 씬이 바뀌면 닫힘 없이 파괴만 옴
		private void Release()
		{
			DOTween.Kill(this);
			if (isHolding == false)
				return;
			isHolding = false;
			if (TimeManager.TryGetExistingInstance(out TimeManager existingTimeManager))
				existingTimeManager.Resume(pauseKey);
			UIHideWhileChatting.Request(this, false);
			SetBattleHudVisible(true);
		}

		private void SetBattleHudVisible(bool isVisible)
		{
			if (battleHudGroup == null)
			{
				GameObject battleHud = GameObject.Find(BATTLE_HUD_NAME);
				if (battleHud == null)
					return;
				if (battleHud.TryGetComponent(out battleHudGroup) == false)
					battleHudGroup = battleHud.AddComponent<CanvasGroup>();
			}
			battleHudGroup.alpha = isVisible ? 1f : 0f;
			battleHudGroup.blocksRaycasts = isVisible;
			battleHudGroup.interactable = isVisible;
		}

		// 두 번 눌러도 DungeonManager 가 전환 중에는 무시
		public void Retry()
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			dungeonManager.Retry();
		}

		public void Continue()
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			dungeonManager.Continue();
		}

		public void CopyBuildSnapshot()
		{
			GUIUtility.systemCopyBuffer = LastBuildSnapshot;
			UiSfx.Play(UiSfxEvent.Confirm);
			copyLabel.text = COPIED_LABEL;
			DOVirtual.DelayedCall(COPIED_SECONDS, () => copyLabel.text = COPY_LABEL).SetUpdate(true).SetTarget(this);
		}

		public void FinishReveal() => reveal.Complete(true);

		// 창은 전환이 닫음. 그냥 닫히면 끝난 판에 갇힘
		private bool HandleCancel()
		{
			if (IsRevealing)
				FinishReveal();
			else
				Continue();
			return true;
		}

		private void OnSubmit(NavigationSubmitEvent evt)
		{
			if (IsRevealing == false)
				return;
			evt.StopImmediatePropagation();
			FinishReveal();
		}

		public override void UpdateUI()
		{
			DungeonRecord record = dungeonManager.Result;
			titleLabel.text = record.IsCleared ? CLEAR_TITLE : DEFEAT_TITLE;
			Window.EnableInClassList(USS_DEFEAT, record.IsCleared == false);

			cells.Clear();
			ShowItems();
			ShowEquipments();

			string dungeonName = dungeonManager.CurDungeon != null ? dungeonManager.CurDungeon.Name : "던전";
			LastBuildSnapshot = BuildSnapshotFormatter.Format(dungeonName, string.Empty, record, soManager.SelectedCardBuffer.Data, ResolveEquipmentName);
			copyLabel.text = COPY_LABEL;
			Play(record);
		}

		private void ShowItems()
		{
			ItemDataBuffer buffer = soManager.DungeonItemBuffer;
			itemList.Clear();
			itemList.scrollOffset = Vector2.zero;
			itemList.style.display = buffer.Data.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
			foreach (ItemData item in buffer.Data)
			{
				int count = buffer.itemCountDic[item.ID];
				AddCell(itemList, item.Sprite, ITEM_PICTURE_SIZE, count > 1 ? FormatNumber(count) : string.Empty);
			}
		}

		// 빈 칸은 뺌. 이번 판에 실제로 쓴 것만
		private void ShowEquipments()
		{
			equipmentList.Clear();
			foreach (EquipmentData equipment in dungeonManager.RunLoadout.Equipments())
			{
				if (equipment == null)
					continue;
				VisualElement cell = AddCell(equipmentList, equipment.Sprite, EQUIPMENT_PICTURE_SIZE, "Lv." + cardManager.EquipmentLevel(equipment));
				cell.AddToClassList("wm-result__cell--equipment");
			}
		}

		private VisualElement AddCell(VisualElement parent, Sprite sprite, float pictureSize, string text)
		{
			VisualElement cell = MenuWindow.Part(parent, "wm-result__cell");
			MenuWindow.SetPicture(MenuWindow.Part(cell, "wm-result__cell-picture"), sprite, pictureSize);
			MenuWindow.Text(cell, "wm-result__cell-text").text = text;
			cells.Add(cell);
			return cell;
		}

		private static string ResolveEquipmentName(int equipmentId)
		{
			if (equipmentId == DamageInfo.NO_DATA_ID)
				return "스킬";
			SOHelper.TryGet(equipmentId, out EquipmentData data);
			return data != null && string.IsNullOrEmpty(data.Name) == false ? data.Name : "기타";
		}

		// 한 시간을 넘기면 분이 계속 늘어남
		public static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

		private static string FormatNumber(int value) => value.ToString("N0");

		// 시간, 처치, 냥, 칸 순서. 연출이 꺼져 있으면 바로 끝 상태
		private void Play(DungeonRecord record)
		{
			DOTween.Kill(this);
			float speed = record.IsCleared ? 1f : theme.DefeatSpeedScale;
			reveal = DOTween.Sequence().SetUpdate(true).SetTarget(this);

			timeValue.AppendTo(reveal, (int)record.PlayTime.TotalSeconds, (record.NewRecords & DungeonNewRecords.PlayTime) != 0, 0f, theme.ResultTimeDuration * speed);
			float start = theme.ResultRowStart * speed;
			killValue.AppendTo(reveal, record.KillCount, (record.NewRecords & DungeonNewRecords.Kills) != 0, start, theme.ResultRowCountDuration * speed);
			start += theme.ResultRowInterval * speed;
			float nyangDuration = theme.ResultTotalDuration * speed;
			nyangValue.AppendTo(reveal, record.Nyang, (record.NewRecords & DungeonNewRecords.Nyang) != 0, start, nyangDuration);
			start += nyangDuration;
			if (record.IsCleared && UIEffects.Enabled)
				reveal.InsertCallback(start, () => nyangValue.Celebrate(theme.PunchAmount, theme.PunchDuration, this));

			foreach (VisualElement cell in cells)
			{
				cell.AddToClassList(USS_CELL_HIDDEN);
				reveal.InsertCallback(start, () => cell.RemoveFromClassList(USS_CELL_HIDDEN));
				start += theme.ResultEntryInterval * speed;
			}
			if (UIEffects.Enabled == false)
				FinishReveal();
		}
	}
}
