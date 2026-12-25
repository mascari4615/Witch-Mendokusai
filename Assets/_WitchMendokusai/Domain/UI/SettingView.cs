using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 전체화면 환경설정 UI (전체 화면 목록형).
	/// UIRoot.ScreenLayer에 직접 VisualElement를 추가함.
	/// 위 탭 → 아래 컨텐츠 swap (data-driven, RegisterTab).
	/// </summary>
	public partial class SettingView : MonoBehaviour
	{
		private const string USS_CLASS = "wm-setting-view";
		private const string ACTIVE_CLASS = "wm-setting-view--active";
		private const string TAB_KEY_GENERAL = "general";
		private const string TAB_KEY_EFFECTS = "effects";
		private const string TAB_KEY_SHADERPACKS = "shaderpacks";
		private const string TOGGLE_ON_CLASS = "wm-setting-toggle-state--on";

		[SerializeField] private float sliderStep = 0.05f;
		[SerializeField] private float navOverlapTolerance = 4f;
		[SerializeField] private float navAcrossWeight = 2f;
		[SerializeField] private int volumeDisplayScale = 100;
		[SerializeField] private float frameOutset = 4f;

		private VisualElement container;
		private VisualElement safeContent;
		private VisualElement stage;
		private MenuBackdrop backdrop;
		private VisualElement tabBar;
		private VisualElement sideList;
		private VisualElement contentArea;
		private Button closeButton;

		private readonly Dictionary<string, VisualElement> tabContents = new();
		private readonly Dictionary<string, Button> tabButtons = new();
		private readonly List<string> tabOrder = new();
		private string currentTabKey;

		// Audio
		private Slider masterVolume;
		private Slider bgmVolume;
		private Slider sfxVolume;
		private float lastAudioPreviewTime = float.NegativeInfinity;
		private Button clearDataButton;
		private Button unstuckButton;

		// Display
		private Toggle fpsDisplayToggle;

		// Shaderpacks
		private VisualElement shaderPackListContainer;
		private VisualElement shaderPackDetailContainer;
		private ShaderPackEntry selectedShaderPack;

		public bool IsOpen { get; private set; }

		private UnitObject playerObject;

		private UIRoot uiRoot;
		private AudioManager audioManager;
		private ShaderPackManager shaderPackManager;
		private DataManager dataManager;
		private TimeManager timeManager;
		private InputManager inputManager;

		[Inject]
		public void Construct(AudioManager audioManager, ShaderPackManager shaderPackManager, DataManager dataManager, TimeManager timeManager, InputManager inputManager)
		{
			this.inputManager = inputManager;
			this.audioManager = audioManager;
			this.shaderPackManager = shaderPackManager;
			this.dataManager = dataManager;
			this.timeManager = timeManager;
		}

		private void Awake()
		{
			uiRoot = GetComponent<UIRoot>();
			EventBusBridge.Subscribe<PlayerObjectBoundEvent>(OnPlayerObjectBound);
			EventBusBridge.Subscribe<PlayerDespawnedEvent>(OnPlayerDespawned);
			DevContent.Changed += RefreshPlayerModelRow;
		}

		private void Start()
		{
			// 흐린 배경은 화면 끝까지 (container), 설정판은 안전 영역 (safeContent) 가운데
			FullScreenFrame frame = uiRoot.CreateFullScreenFrame(uiRoot.ScreenLayer, "SettingView", persistent: true);
			container = frame.Root;
			safeContent = frame.Content;
			container.AddToClassList(USS_CLASS);
			backdrop = new MenuBackdrop(container, uiRoot.FullMenuView.Settings.BlurOutput);
			container.schedule.Execute(backdrop.Repaint).Every(0);
			safeContent.RegisterCallback<GeometryChangedEvent>(_ => FitStage());
			container.RegisterCallback<KeyDownEvent>(OnTabKeyDown, TrickleDown.TrickleDown);

			BuildNavigation();
			BuildUI();
			BuildConfirm();
			SubscribeLanguage();

			// 초기 상태: 닫힘 (display: none 으로 처리됨)
			IsOpen = false;
		}

		private void OnDestroy()
		{
			EventBusBridge.Unsubscribe<PlayerObjectBoundEvent>(OnPlayerObjectBound);
			EventBusBridge.Unsubscribe<PlayerDespawnedEvent>(OnPlayerDespawned);
			DevContent.Changed -= RefreshPlayerModelRow;
			KeybindRegistry.OnChanged -= RefreshKeyRows;
			UnsubscribeLanguage();
			inputManager?.CancelRebind();
			// 열린 채 없어지면 흐림 요청이 남음
			backdrop?.SetBlurred(false);

			container?.RemoveFromHierarchy();
		}

		private void OnPlayerObjectBound(PlayerObjectBoundEvent evt) => playerObject = evt.Object;
		private void OnPlayerDespawned(PlayerDespawnedEvent evt) => playerObject = null;

		private void BuildUI()
		{
			stage = new VisualElement();
			stage.AddToClassList("wm-setting-stage");
			safeContent.Add(stage);
			// 언어를 바꿔 다시 만들 때는 안전 영역 크기가 그대로라 이벤트가 오지 않음
			FitStage();

			VisualElement title = MenuWindow.Part(stage, "wm-menu-title");
			title.AddToClassList("wm-setting-title");
			MenuWindow.Text(title, "wm-menu-title__name").text = WMLoc.UI("setting.window.title");

			closeButton = MenuWindow.CreateCloseButton(WMLoc.UI("setting.window.close"), Close);
			closeButton.AddToClassList(NAV_CLASS);
			stage.Add(closeButton);

			// 위 가운데 탭, 양끝에 탭 넘김 키 (Q, E). 폰과 손가락 조작에서는 키 칸을 숨김
			tabBar = new VisualElement();
			tabBar.AddToClassList("wm-setting-tabs");
			// 탭 줄은 가로 전체를 덮는 자리라 빈 곳이 닫기 버튼 클릭을 가로챔. 자식 탭만 받게 함
			tabBar.pickingMode = PickingMode.Ignore;
			stage.Add(tabBar);
			tabBar.Add(CreateTabKeyCap("Q"));

			// 판은 틀 없이 자리만. 왼쪽 묶음 목록과 본문이 나란히
			VisualElement panel = new VisualElement();
			panel.AddToClassList("wm-setting-panel");
			stage.Add(panel);

			// 묶음이 많아져도 판 밖으로 잘리지 않게 세로 스크롤. 키보드 이동은 본문과 같은 FollowFocus
			ScrollView sideScroll = new ScrollView(ScrollViewMode.Vertical);
			sideScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			sideList = sideScroll;
			sideList.AddToClassList("wm-setting-side");
			panel.Add(sideList);
			FollowFocus(sideScroll);

			contentArea = new VisualElement();
			contentArea.AddToClassList("wm-setting-content-area");
			panel.Add(contentArea);

			RegisterTab(TAB_KEY_GENERAL, WMLoc.UI("setting.tab.general"), BuildGeneralContent, true);
			RegisterTab(TAB_KEY_DISPLAY, WMLoc.UI("setting.tab.display"), BuildDisplayContent, true);
			RegisterTab(TAB_KEY_KEYS, WMLoc.UI("setting.tab.keys"), BuildKeysContent);
			RegisterTab(TAB_KEY_EFFECTS, WMLoc.UI("setting.tab.effects"), BuildEffectsContent, true);
			RegisterTab(TAB_KEY_SHADERPACKS, WMLoc.UI("setting.tab.shaderpacks"), BuildShaderPackContent);
			RegisterTab(TAB_KEY_CREDITS, WMLoc.UI("setting.tab.credits"), BuildCreditsContent);
			tabBar.Add(CreateTabKeyCap("E"));

			// 키 탭은 키보드 조작에서만. 폰과 손가락 조작은 화면 버튼이라 바꿀 키가 없음
			if (Application.isMobilePlatform || inputManager.IsTouchMode)
				tabButtons[TAB_KEY_KEYS].style.display = DisplayStyle.None;

			SwitchTab(TAB_KEY_GENERAL);
		}

		private void FitStage()
		{
			FullMenuSettings settings = uiRoot.FullMenuView.Settings;
			MenuStage.Fit(safeContent, stage, settings.ReferenceHeight, settings.MinimumWidth);
		}

		private static Label CreateTabKeyCap(string key)
		{
			Label keyCap = KeyHint.KeyOnly(new Label(key));
			keyCap.AddToClassList("wm-setting-tab-key");
			return keyCap;
		}

		// Q 와 E 로 탭을 넘김 (끝에서 돌아감). 탭 버튼으로 초점을 옮기면 OnFocusIn 이 탭을 바꿈
		private void OnTabKeyDown(KeyDownEvent evt)
		{
			int step = evt.keyCode == KeyCode.E ? 1 : evt.keyCode == KeyCode.Q ? -1 : 0;
			// 키를 기다리는 중과 확인 창에서는 글자 키가 다른 뜻이라 건드리지 않음
			if (step == 0 || IsOpen == false || IsConfirmOpen || inputManager.IsRebinding)
				return;

			int count = tabOrder.Count;
			int index = tabOrder.IndexOf(currentTabKey);
			for (int offset = 1; offset <= count; offset++)
			{
				string tabKey = tabOrder[((index + step * offset) % count + count) % count];
				// 폰의 키 탭처럼 숨긴 탭은 건너뜀
				if (tabButtons[tabKey].style.display == DisplayStyle.None)
					continue;
				tabButtons[tabKey].Focus();
				evt.StopPropagation();
				return;
			}
		}

		// 탭은 아이콘 (USS 의 wm-setting-tab--키) 아래 이름. hasSections: 머리글마다 묶음을 가르고 왼쪽 목록에 올림
		protected void RegisterTab(string tabKey, string title, Func<VisualElement> contentBuilder, bool hasSections = false)
		{
			Button tabButton = new Button(() => SwitchTab(tabKey)) { text = title };
			tabButton.AddToClassList("wm-setting-tab");
			tabButton.AddToClassList("wm-setting-tab--" + tabKey);
			tabButton.AddToClassList(NAV_CLASS);
			tabBar.Add(tabButton);
			tabButtons[tabKey] = tabButton;
			tabOrder.Add(tabKey);

			VisualElement built = contentBuilder();
			// 묶음 탭은 본문이 늘어나도 화면 밖으로 잘리지 않게 세로 스크롤 안에 둠. 스크롤이 이미 있는 탭 (키, 크레딧) 과 쉐이더팩은 제외
			VisualElement content = hasSections ? WrapInScroll(built) : built;
			content.AddToClassList("wm-setting-content");
			content.style.display = DisplayStyle.None;
			contentArea.Add(content);
			tabContents[tabKey] = content;
			if (hasSections)
				BuildSections(tabKey, built);
		}

		private void SwitchTab(string tabKey)
		{
			// 키를 기다리는 중 탭을 옮기면 기다림을 끝냄
			inputManager.CancelRebind();
			if (currentTabKey == tabKey)
				return;

			if (currentTabKey != null)
			{
				tabContents[currentTabKey].style.display = DisplayStyle.None;
				tabButtons[currentTabKey].RemoveFromClassList("wm-setting-tab--active");
				UiSfx.Play(UiSfxEvent.Tab);
			}

			tabContents[tabKey].style.display = DisplayStyle.Flex;
			tabButtons[tabKey].AddToClassList("wm-setting-tab--active");
			currentTabKey = tabKey;
			ShowSideGroup(tabKey);
		}

		private VisualElement BuildGeneralContent()
		{
			VisualElement content = new VisualElement();

			// Audio
			Label audioHeader = new Label(WMLoc.UI("setting.general.header_audio"));
			audioHeader.AddToClassList("wm-setting-header");
			content.Add(audioHeader);

			masterVolume = CreateSlider(WMLoc.UI("setting.general.master_volume"), 0f, 1f, audioManager.GetVolume(AudioManager.BusType.Master));
			masterVolume.RegisterValueChangedCallback(evt =>
			{
				audioManager.SetVolume(AudioManager.BusType.Master, evt.newValue);
				PlayVolumePreviewPing();
			});
			content.Add(WrapSlider(masterVolume));

			bgmVolume = CreateSlider(WMLoc.UI("setting.general.bgm_volume"), 0f, 1f, audioManager.GetVolume(AudioManager.BusType.BGM));
			bgmVolume.RegisterValueChangedCallback(evt => audioManager.SetVolume(AudioManager.BusType.BGM, evt.newValue));
			content.Add(WrapSlider(bgmVolume));

			sfxVolume = CreateSlider(WMLoc.UI("setting.general.sfx_volume"), 0f, 1f, audioManager.GetVolume(AudioManager.BusType.SFX));
			sfxVolume.RegisterValueChangedCallback(evt =>
			{
				audioManager.SetVolume(AudioManager.BusType.SFX, evt.newValue);
				PlayVolumePreviewPing();
			});
			content.Add(WrapSlider(sfxVolume));

			if (KeybindRegistry.IsEnabledInThisBuild(InputEventType.Sprint))
			{
				Label inputHeader = new Label(WMLoc.UI("setting.general.header_movement"));
				inputHeader.AddToClassList("wm-setting-header");
				content.Add(inputHeader);
				CreateToggle(
					WMLoc.UI("setting.general.sprint_input"),
					SprintInput.ToggleEnabled,
					isOn => WMLoc.UI(isOn ? "setting.general.sprint_toggle" : "setting.general.sprint_hold"),
					isOn => SprintInput.ToggleEnabled = isOn,
					content);
			}
			Label touchHeader = new Label(WMLoc.UI("setting.general.header_touch"));
			touchHeader.AddToClassList("wm-setting-header");
			content.Add(touchHeader);
			CreateToggle(WMLoc.UI("setting.general.stick_analog"), MobileStickSettings.AnalogSpeed, DescribeStickSpeed, isOn => MobileStickSettings.AnalogSpeed = isOn, content);
			BuildExtraSettings(content);
			BuildUnstuckSection(content);
			// 위험한 동작은 따로 묶음 (왼쪽 목록의 데이터 칸)
			Label dataHeader = new Label(WMLoc.UI("setting.general.header_data"));
			dataHeader.AddToClassList("wm-setting-header");
			content.Add(dataHeader);

			VisualElement buttonGroup = new VisualElement();
			buttonGroup.AddToClassList("wm-setting-buttons");

			// 던전 포기, 로비로, 게임 종료는 전체 메뉴에 (설정이 아니라 게임을 다루는 동작). 시작 화면에는 자기 종료 버튼이 있음
			clearDataButton = new Button(() => AskConfirmWithSound(
				WMLoc.UI("setting.general.clear_confirm_title"),
				WMLoc.UI("setting.general.clear_confirm_desc"),
				WMLoc.UI("setting.general.clear_confirm_accept"),
				OnClearData))
			{
				text = WMLoc.UI("setting.general.clear_data")
			};
			clearDataButton.AddToClassList("wm-setting-btn");
			clearDataButton.AddToClassList("wm-setting-btn--danger");
			clearDataButton.AddToClassList(NAV_CLASS);
			buttonGroup.Add(clearDataButton);

			content.Add(buttonGroup);

			return content;
		}

		private void BuildUnstuckSection(VisualElement content)
		{
			Label header = new Label(WMLoc.UI("setting.general.header_unstuck"));
			header.AddToClassList("wm-setting-header");
			content.Add(header);

			VisualElement buttonGroup = new VisualElement();
			buttonGroup.AddToClassList("wm-setting-buttons");
			unstuckButton = new Button(AskUnstuck);
			unstuckButton.AddToClassList("wm-setting-btn");
			unstuckButton.AddToClassList(NAV_CLASS);
			buttonGroup.Add(unstuckButton);
			content.Add(buttonGroup);
		}

		private VisualElement BuildEffectsContent()
		{
			VisualElement content = new VisualElement();

			Label combatHeader = new Label(WMLoc.UI("setting.effects.header_combat"));
			combatHeader.AddToClassList("wm-setting-header");
			content.Add(combatHeader);

			CreateOnOffToggle(WMLoc.UI("setting.effects.damage_numbers"), CombatEffectSettings.DamageNumbers, isOn => CombatEffectSettings.DamageNumbers = isOn, content);
			CreateOnOffToggle(WMLoc.UI("setting.effects.hit_flash"), CombatEffectSettings.Flash, isOn => CombatEffectSettings.Flash = isOn, content);
			CreateOnOffToggle(WMLoc.UI("setting.effects.screen_shake"), CombatEffectSettings.ScreenShake, isOn => CombatEffectSettings.ScreenShake = isOn, content);
			content.Add(CreateRemainsLingerSlider());

			Label uiHeader = new Label(WMLoc.UI("setting.effects.header_ui"));
			uiHeader.AddToClassList("wm-setting-header");
			content.Add(uiHeader);

			CreateOnOffToggle(WMLoc.UI("setting.effects.ui_motion"), UIEffects.Enabled, OnUIMotionChanged, content);

			return content;
		}

		// 배경 흐림도 UI 연출이라 바로 맞춤
		private void OnUIMotionChanged(bool isOn)
		{
			UIEffects.Enabled = isOn;
			backdrop.SetBlurred(isOn);
		}

		private void CreateOnOffToggle(string label, bool value, Action<bool> onChanged, VisualElement parent)
			=> CreateToggle(label, value, DescribeOnOff, onChanged, parent);

		private static string DescribeOnOff(bool isOn) => WMLoc.UI(isOn ? "setting.common.on" : "setting.common.off");
		private static string DescribeStickSpeed(bool isOn) => WMLoc.UI(isOn ? "setting.general.stick_proportional" : "setting.general.stick_max");

		private Toggle CreateToggle(string label, bool value, Func<bool, string> describe, Action<bool> onChanged, VisualElement parent)
		{
			VisualElement row = new VisualElement();
			row.AddToClassList("wm-setting-row");

			// 체크 상자를 숨겨 두어, 초점을 그 안으로 넘기면 사라짐
			Toggle toggle = new Toggle(label) { value = value, delegatesFocus = false };
			toggle.AddToClassList("wm-setting-toggle");
			toggle.AddToClassList(NAV_CLASS);
			row.Add(toggle);

			// 켬과 끔은 칸 하나. 칸을 눌러도 바뀜
			Label state = new Label(describe(value));
			state.AddToClassList("wm-setting-toggle-state");
			state.EnableInClassList(TOGGLE_ON_CLASS, value);
			state.RegisterCallback<ClickEvent>(_ => toggle.value = toggle.value == false);
			row.Add(state);

			toggle.RegisterValueChangedCallback(evt =>
			{
				UiSfx.Play(UiSfxEvent.Confirm);
				onChanged(evt.newValue);
				state.text = describe(evt.newValue);
				state.EnableInClassList(TOGGLE_ON_CLASS, evt.newValue);
			});

			parent.Add(row);
			return toggle;
		}

		// 값만 바꾸고 소리와 콜백 없이 상태 글자도 맞춤
		private static void SyncToggle(Toggle toggle, bool value, Func<bool, string> describe)
		{
			if (toggle.value == value)
				return;
			toggle.SetValueWithoutNotify(value);
			Label state = toggle.parent.Q<Label>(className: "wm-setting-toggle-state");
			state.text = describe(value);
			state.EnableInClassList(TOGGLE_ON_CLASS, value);
		}

		private VisualElement WrapSlider(Slider slider)
		{
			VisualElement row = new VisualElement();
			row.AddToClassList("wm-setting-row");
			row.Add(slider);

			Label valueLabel = new Label(FormatVolume(slider.value));
			valueLabel.AddToClassList("wm-setting-value");
			row.Add(valueLabel);

			slider.RegisterValueChangedCallback(evt =>
			{
				valueLabel.text = FormatVolume(evt.newValue);
				UiSfx.Play(UiSfxEvent.Slider);
			});
			return row;
		}

		// 싸움 흔적 유지 시간. 선택지 번호를 칸 단위로 고르는 막대
		private VisualElement CreateRemainsLingerSlider()
		{
			RemainsSettings remains = RemainsSettings.Load();
			return CreateStepSlider(WMLoc.UI("setting.effects.remains_linger"), remains.LingerChoices.Length, CombatEffectSettings.RemainsLingerChoice, choice => FormatLinger(remains, choice),
				choice => CombatEffectSettings.RemainsLingerChoice = choice, out Slider _, out Label _);
		}

		private static string FormatLinger(RemainsSettings remains, int choice)
		{
			float seconds = remains.LingerSecondsAt(choice);
			if (float.IsPositiveInfinity(seconds))
				return WMLoc.UI("setting.effects.linger_forever");
			return seconds <= 0f ? WMLoc.UI("setting.effects.linger_off") : WMLoc.UIFormat("setting.effects.linger_seconds_format", Mathf.RoundToInt(seconds));
		}

		private string FormatVolume(float value) => Mathf.RoundToInt(value * volumeDisplayScale).ToString();

		private static Slider CreateSlider(string label, float min, float max, float value)
		{
			Slider slider = new Slider(label, min, max)
			{
				value = value
			};
			slider.AddToClassList("wm-setting-slider");
			slider.AddToClassList(NAV_CLASS);
			slider.fill = true;
			return slider;
		}

		public void Open()
		{
			if (IsOpen) return;
			IsOpen = true;
			UiSfx.Play(UiSfxEvent.WindowOpen);
			backdrop.SetBlurred(UIEffects.Enabled);
			UIMotion.Show(container, ACTIVE_CLASS);

			// 쉐이더팩 탭 진입 시 최신 상태 반영 (다른 곳에서 ShaderPackManager 변경했을 수 있음)
			RebuildShaderPackList();
			RebuildShaderPackDetail();

			// 개발자 창 표시 탭에서 바뀌었을 수 있음
			SyncToggle(fpsDisplayToggle, UIFPS.IsVisible, DescribeOnOff);
			SyncDisplayRows();
			SyncLanguageRow();
			SyncClearData();
			SyncUnstuck();

			masterVolume.schedule.Execute(() =>
			{
				masterVolume.Focus();
				MoveFrameTo(masterVolume);
			});

			timeManager.Pause(gameObject);
		}

		public void Close() => Close(true);

		// byUser: 사용자가 설정창을 닫은 것. 던전 포기처럼 게임으로 바로 돌아가는 동작은 false
		private void Close(bool byUser)
		{
			if (IsOpen == false) return;
			// 키를 기다리는 중에 닫히면 기다림을 끝냄 (입력 잠금이 남지 않게)
			inputManager.CancelRebind();
			if (IsConfirmOpen)
			{
				CancelConfirm();
				return;
			}
			IsOpen = false;
			// 닫힌 뒤 확인 키가 숨은 버튼을 누르지 않게 포커스를 놓음 (FullMenuView.Close 와 같음)
			if (container.focusController?.focusedElement is VisualElement focused && container.Contains(focused))
				focused.Blur();
			UiSfx.Play(UiSfxEvent.WindowClose);
			selectFrame.AddToClassList(HIDDEN_FRAME_CLASS);
			backdrop.SetBlurred(false);
			UIMotion.Hide(container, ACTIVE_CLASS);
			timeManager.Resume(gameObject);
			Closed(byUser);
		}

		/// <summary> 설정창이 닫힌 직후. 인자는 사용자가 닫았는지. 전체 메뉴가 받아 그때만 다시 열림 </summary>
		public event Action<bool> Closed = delegate { };

		public void Toggle()
		{
			if (IsOpen) Close();
			else Open();
		}
	}
}

