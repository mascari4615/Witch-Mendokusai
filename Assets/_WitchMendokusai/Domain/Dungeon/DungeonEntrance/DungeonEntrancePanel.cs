using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	/// <summary>
	/// 던전 입장 화면. 왼쪽 던전 목록, 배경에 던전 그림, 오른쪽에 정보와 출발 설정.
	/// 목록은 포커스가 곧 고르기, 확인 키로 입장. 제약 설정은 같은 창의 두 번째 층 (DungeonConstraintLayer)
	/// </summary>
	public partial class DungeonEntrancePanel : MenuWindowPanel
	{
		/// <summary>여러 칸 중 고른 것 (위협 단계, 진행 방식)</summary>
		public const string CHOSEN_CLASS = "wm-entrance-choice--on";
		private const string USS_CONSTRAINTS = "wm-entrance--constraints";
		private const string USS_KEY_ART = "wm-entrance--key-art";
		private const float HERO_SIZE = 260f;
		private const float DOLL_SIZE = 52f;

		private readonly List<DungeonEntranceRow> rows = new();
		private List<Dungeon> dungeons = new();
		private int curDungeonIndex;
		private DungeonRunMode selectedRunMode = DungeonRunMode.Equipped;
		private int selectedThreatLevel;

		private VisualElement art;
		private VisualElement hero;
		private ScrollView list;
		private VisualElement trait;
		private VisualElement traitPicture;
		private Label traitName;
		private Label buffLabel;
		private Button dailyButton;
		private Label dailyTitle;
		private DungeonEntranceDetail detail;
		private DungeonConstraintLayer constraintLayer;
		private UIConfirmDialog confirm;
		private Button closeButton;

		private DungeonManager dungeonManager;
		private DataManager dataManager;

		public override string Name => "던전 입장";
		protected override string WindowId => "DungeonEntrance";

		private Dungeon CurDungeon => dungeons[curDungeonIndex];
		private DungeonEntranceRow SelectedRow => rows[curDungeonIndex];

		// 제약 해금 판정과 조건 문장용. 쓸 때마다 새로 (퀘스트 쪽 공급 지점 하나)
		private CriteriaContext CriteriaContext => dataManager.QuestManager.CreateCriteriaContext();

		[Inject]
		public void Construct(DungeonManager dungeonManager, DataManager dataManager)
		{
			this.dungeonManager = dungeonManager;
			this.dataManager = dataManager;
		}

		public static Button AddChoice(VisualElement parent, string text, Action onClick)
		{
			Button button = new(onClick);
			button.AddToClassList("wm-menu-sub-action");
			button.AddToClassList("wm-entrance-choice");
			button.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(button, "wm-entrance-choice__label").text = text;
			parent.Add(button);
			return button;
		}

		protected override void Build()
		{
			Window.AddToClassList("wm-entrance");
			// 그림은 화면 끝까지. 안전 영역 칸보다 뒤
			art = new VisualElement { pickingMode = PickingMode.Ignore };
			art.AddToClassList("wm-entrance__art");
			Window.Insert(Window.IndexOf(Window.Content), art);

			VisualElement main = MenuWindow.Part(Window.Stage, "wm-entrance__main");
			VisualElement header = MenuWindow.Part(main, "wm-menu-title");
			header.AddToClassList("wm-entrance__title");
			MenuWindow.Text(header, "wm-menu-title__name").text = "던전";

			VisualElement heroArea = MenuWindow.Part(main, "wm-entrance__hero");
			MenuWindow.Part(heroArea, "wm-entrance__hero-diamond");
			hero = MenuWindow.Part(heroArea, "wm-entrance__hero-picture");

			BuildLeft(main);
			detail = new DungeonEntranceDetail(PickThreat, OpenConstraints, PickRunMode, LoadPreset, SavePreset, EnterTheDungeon);
			main.Add(detail);
			detail.SetMode(selectedRunMode);

			confirm = new UIConfirmDialog();
			constraintLayer = new DungeonConstraintLayer(confirm);
			constraintLayer.OnClosed += OnConstraintsClosed;
			Window.Stage.Add(constraintLayer);
			closeButton = Window.AddCloseButton();
			// 닫기도 취소 키처럼 한 층씩
			closeButton.clickable = new Clickable(() =>
			{
				if (StepBack() == false)
					Window.Close();
			});
			Window.Add(confirm);

			Window.InitialFocus = () => constraintLayer.IsOpen ? constraintLayer.FocusTarget : SelectedRow;
			Window.NavigationStep = Step;
			Window.CancelHandler = StepBack;
			Window.OnOpened += OnOpened;
			Window.OnClosed += OnClosed;
		}

		private void BuildLeft(VisualElement main)
		{
			VisualElement left = MenuWindow.Part(main, "wm-entrance__left");
			list = new ScrollView(ScrollViewMode.Vertical);
			list.AddToClassList("wm-entrance__list");
			left.Add(list);

			trait = new VisualElement { focusable = true };
			trait.AddToClassList(MenuWindow.TILE_CLASS);
			trait.AddToClassList("wm-entrance-trait");
			trait.AddToClassList(WMWindow.NAV_CLASS);
			traitPicture = MenuWindow.Part(MenuWindow.Part(trait, "wm-entrance-trait__frame"), "wm-entrance-trait__picture");
			VisualElement texts = MenuWindow.Part(trait, "wm-entrance-trait__texts");
			traitName = MenuWindow.Text(texts, "wm-entrance-trait__name");
			buffLabel = MenuWindow.Text(texts, "wm-entrance-trait__buff");
			DungeonEntranceTip.Attach(trait, () =>
			{
				DollTraitPassiveSpec passive = DollTraitPassiveRules.ResolveForDollId(dataManager.CurDollID);
				return DungeonEntranceTip.Create(passive.Name, passive.Description);
			});
			left.Add(trait);

			dailyButton = new Button(EnterDailyChallenge);
			dailyButton.AddToClassList(MenuWindow.TILE_CLASS);
			dailyButton.AddToClassList("wm-menu-sub-action");
			dailyButton.AddToClassList("wm-entrance-daily");
			dailyButton.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(dailyButton, "wm-entrance-daily__name").text = "일일 챌린지";
			dailyTitle = MenuWindow.Text(dailyButton, "wm-entrance-daily__title");
			DungeonEntranceTip.Attach(dailyButton, () =>
			{
				DailyChallengeSpec daily = DailyChallengeRules.SpecForDate(DateTime.UtcNow);
				return DungeonEntranceTip.Create(daily.Title, daily.Summary);
			});
			left.Add(dailyButton);
		}

		// NPC 없이 열면 (마을 시련소) UINPC.OpenDungeonEntrance 가 UseDungeonsOf 로 이미 채운 목록을 씀
		public override void SetNPC(NPCObject npc)
		{
			if (npc != null)
				UseDungeonsOf(npc.Data);
		}

		public void UseDungeonsOf(NPC source)
		{
			dungeons = NPCUtil.GetDungeons(source);
			// 데모 릴리스 빌드는 개발용 던전 미노출 (사용자 2026-11-12)
			if (DevContent.IsEnabled(DevFeature.DevStages) == false)
				dungeons = dungeons.FindAll(dungeon => dungeon.DevBuildOnly == false);
			if (dungeons.Count == 0)
				Debug.LogError("No Dungeon Data");
		}

		private void OnOpened()
		{
			// 닫을 때 떼면 사라지는 동안 아래 층이 비침
			Window.RemoveFromClassList(USS_CONSTRAINTS);
			list.Clear();
			rows.Clear();
			list.scrollOffset = Vector2.zero;
			for (int i = 0; i < dungeons.Count; i++)
			{
				int index = i;
				DungeonEntranceRow row = new(dungeons[i]);
				// 누르기와 방향 키 모두 포커스가 곧 고르기
				row.RegisterCallback<FocusInEvent>(_ => SelectDungeon(index));
				row.RegisterCallback<ClickEvent>(_ => UiSfx.Play(UiSfxEvent.FocusMove));
				row.RegisterCallback<NavigationSubmitEvent>(evt =>
				{
					evt.StopPropagation();
					EnterTheDungeon();
				});
				list.Add(row);
				rows.Add(row);
			}
			curDungeonIndex = 0;
			UpdateUI();
		}

		private void OnClosed()
		{
			confirm.Dismiss();
			constraintLayer.Dismiss();
		}

		public void SelectDungeon(int index)
		{
			if (index == curDungeonIndex)
				return;
			curDungeonIndex = index;
			UpdateUI();
		}

		public override void UpdateUI()
		{
			foreach (DungeonEntranceRow row in rows)
			{
				row.RefreshRecord();
				row.SetSelected(row == SelectedRow);
			}

			CurDungeon.RefreshConstraintUnlocks(CriteriaContext);
			List<DungeonFoe> foes = DungeonFoe.ListOf(CurDungeon);
			UpdateArt(foes);
			detail.SetDungeon(CurDungeon, TitleOf(CurDungeon), foes);
			UpdateThreat();
			UpdatePreparation();
		}

		// 그림이 없는 던전은 마지막 적 (보스) 을 마름모 안에
		private void UpdateArt(List<DungeonFoe> foes)
		{
			bool hasKeyArt = CurDungeon.KeyArt != null;
			Window.EnableInClassList(USS_KEY_ART, hasKeyArt);
			art.style.backgroundImage = hasKeyArt ? new StyleBackground(CurDungeon.KeyArt) : new StyleBackground(StyleKeyword.None);
			if (hasKeyArt)
				return;
			bool hasFoe = foes.Count > 0;
			MenuWindow.SetPicture(hero, hasFoe ? foes[^1].Monster.Sprite : CurDungeon.Sprite, HERO_SIZE);
			hero.style.unityBackgroundImageTintColor = hasFoe ? foes[^1].Monster.Tint : Color.white;
		}

		private void UpdatePreparation()
		{
			MenuWindow.SetPicture(traitPicture, GetDoll(dataManager.CurDollID).Sprite, DOLL_SIZE);
			traitName.text = DollTraitPassiveRules.ResolveForDollId(dataManager.CurDollID).Name;
			string buff = OrePolishBuffStorage.PeekPreRunBuffSummary();
			buffLabel.text = buff;
			buffLabel.style.display = string.IsNullOrEmpty(buff) ? DisplayStyle.None : DisplayStyle.Flex;
			dailyTitle.text = DailyChallengeRules.SpecForDate(DateTime.UtcNow).Title;
		}

		private void PickRunMode(DungeonRunMode mode)
		{
			UiSfx.Play(UiSfxEvent.Tab);
			selectedRunMode = mode;
			detail.SetMode(mode);
		}

		private void PickThreat(int level)
		{
			if (level > DungeonThreatRules.HighestUnlocked(CurDungeon.ClearedThreatCount, dungeonManager.GetMaxThreatLevel(CurDungeon)))
			{
				UiSfx.Play(UiSfxEvent.Blocked);
				return;
			}
			UiSfx.Play(UiSfxEvent.Slider);
			selectedThreatLevel = level;
			UpdateThreat();
		}

		private void UpdateThreat()
		{
			int maxLevel = dungeonManager.GetMaxThreatLevel(CurDungeon);
			int highestUnlocked = DungeonThreatRules.HighestUnlocked(CurDungeon.ClearedThreatCount, maxLevel);
			selectedThreatLevel = Mathf.Clamp(selectedThreatLevel, 0, highestUnlocked);
			detail.Threat.SetLevels(selectedThreatLevel, highestUnlocked, maxLevel, level => dungeonManager.ResolveThreat(CurDungeon, level));
		}

		private void OpenConstraints()
		{
			Window.AddToClassList(USS_CONSTRAINTS);
			constraintLayer.Open(CurDungeon, TitleOf(CurDungeon), CriteriaContext);
			FocusSoon(constraintLayer.FocusTarget);
		}

		private void OnConstraintsClosed()
		{
			Window.RemoveFromClassList(USS_CONSTRAINTS);
			detail.Constraints.SetDungeon(CurDungeon);
			FocusSoon(detail.Constraints);
		}

		private void SavePreset(int slot)
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			detail.Presets.ShowSaved(slot, RunLoadoutPresetStorage.SaveCurrentRunLoadout(slot, $"프리셋 {slot + 1}", dataManager, CurDungeon, selectedThreatLevel));
		}

		private void LoadPreset(int slotIndex)
		{
			if (RunLoadoutPresetStorage.LoadBook().TryLoadSlot(slotIndex, out LoadoutPresetSlot slot) == false)
			{
				UiSfx.Play(UiSfxEvent.Blocked);
				return;
			}
			UiSfx.Play(UiSfxEvent.Confirm);
			selectedThreatLevel = slot.ThreatLevel;
			// 해금된 제약만 켬
			foreach (DungeonConstraint constraint in CurDungeon.Constraints)
				CurDungeon.ConstraintSelected[constraint.ID] = slot.ConstraintIds.Contains(constraint.ID) && CurDungeon.IsConstraintUnlocked(constraint);
			UpdateThreat();
			detail.Constraints.SetDungeon(CurDungeon);
		}

		public void EnterTheDungeon()
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			Window.Close();
			dungeonManager.StartDungeon(CurDungeon, runMode: selectedRunMode, threatLevel: selectedThreatLevel);
		}

		private void EnterDailyChallenge()
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			Window.Close();
			dungeonManager.StartDailyChallenge(CurDungeon);
		}

		// 데이터 이름의 괄호는 제목에서 뺌
		private static string TitleOf(Dungeon dungeon)
		{
			int bracketIndex = dungeon.Name.IndexOf(" (", StringComparison.Ordinal);
			return bracketIndex < 0 ? dungeon.Name : dungeon.Name[..bracketIndex];
		}
	}
}
