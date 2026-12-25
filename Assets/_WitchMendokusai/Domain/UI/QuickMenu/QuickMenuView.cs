using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 퀵 메뉴. Tab 을 누르고 있으면 화면 가운데에 안쪽 고리 (상위 메뉴: 카메라, 공격) 와, 고른 상위 메뉴의 하위 항목 고리가 뜸. 무엇이 들어가는지는 QuickMenuCatalog.
	/// 마우스: 상위 메뉴에 올리면 그 하위 항목이 펼쳐지고, 항목에 올리면 고르고, 클릭하면 바로 적용.
	/// 키보드: A, D 로 상위 메뉴, W, S 로 하위 항목을 옮기고 Tab 을 떼면 건드린 항목들을 적용 (방향 키는 메뉴가 쥐어 캐릭터는 안 걸음).
	/// 시점은 이 메뉴와 설정 창에서만 바뀌고 전투 상태로 저절로 바뀌지 않음 (사용자 2026-12-05)
	/// UIRoot 가 만들어 HUD 층의 전체 화면 프레임에 붙임. 모양은 QuickMenu.uss
	/// </summary>
	public class QuickMenuView : MonoBehaviour
	{
		private const string USS_ROOT = "wm-quick-menu";
		private const string USS_VISIBLE = USS_ROOT + "--visible";
		private const string USS_HINT = USS_ROOT + "__hint";
		private const string USS_NOTE = USS_ROOT + "__note";
		private const string USS_KEYS = USS_ROOT + "__keys";
		private const string USS_KEY_NAME = USS_ROOT + "__key-name";
		private const string USS_ITEM = USS_ROOT + "__item";
		private const string USS_CATEGORY = USS_ITEM + "--category";
		private const string USS_ITEM_CURRENT = USS_ITEM + "--current";
		private const string USS_ITEM_ACTIVE = USS_ITEM + "--active";

		[SerializeField, Min(0f), Tooltip("순간 탭 (상점 탭 넘기기와 같은 키) 에는 뜨지 않게 하는 누름 시간 (초)")] private float showDelaySeconds = 0.18f;
		[SerializeField, Min(0f), Tooltip("가운데에서 상위 메뉴 칸 중심까지의 거리 (px)")] private float categoryRingRadius = 95f;
		[SerializeField, Min(1f), Tooltip("상위 메뉴 칸 한 변의 절반 (px)")] private float categoryItemRadius = 52f;
		[SerializeField, Min(0f), Tooltip("가운데에서 하위 항목 칸 중심까지의 거리 (px)")] private float optionRingRadius = 250f;
		[SerializeField, Min(1f), Tooltip("하위 항목 칸 한 변의 절반 (px)")] private float optionItemRadius = 62f;
		[SerializeField, Min(1f), Tooltip("하위 항목 칸 사이 각도 (도). 칸이 겹치지 않을 만큼")] private float optionStepDegrees = 34f;
		[SerializeField, Range(0.1f, 1f), Tooltip("방향 키를 눌렀다고 보는 세기 (0 에서 1)")] private float keyStepThreshold = 0.6f;

		public StyleSheet Style { private get; set; }

		private VisualElement frameRoot;
		private VisualElement menu;
		private Label noteLabel;
		private readonly List<Button> categoryButtons = new();
		private readonly List<List<Button>> optionButtons = new();
		private List<QuickMenuCategory> categories = new();
		// 상위 메뉴마다 고른 하위 항목과, 사용자가 이번에 건드렸는지 (건드린 것만 Tab 을 뗄 때 적용)
		private int[] optionIndexes = new int[0];
		private bool[] optionTouched = new bool[0];
		private int categoryIndex;
		private float heldSeconds;
		private bool isOpen;
		private bool wasKeyStepHeld;

		private void OnDestroy()
		{
			SetMoveCaptured(false);
			frameRoot?.RemoveFromHierarchy();
		}

		private void OnDisable() => SetMoveCaptured(false);

		// UIRoot 재활성화 때 층 새로 생성. 붙은 층이 현재 HUD 층이 아니면 재구성
		private bool EnsureBuilt()
		{
			if (UIRoot.Instance == null || UIRoot.Instance.HudLayer == null)
				return false;
			VisualElement layer = UIRoot.Instance.HudLayer;
			if (frameRoot != null && frameRoot.parent == layer)
				return true;

			frameRoot?.RemoveFromHierarchy();
			if (layer.styleSheets.Contains(Style) == false)
				layer.styleSheets.Add(Style);

			FullScreenFrame frame = UIRoot.Instance.CreateFullScreenFrame(layer, "QuickMenu", persistent: true);
			frameRoot = frame.Root;
			frameRoot.pickingMode = PickingMode.Ignore;

			menu = new VisualElement { name = "QuickMenu", pickingMode = PickingMode.Ignore };
			menu.AddToClassList(USS_ROOT);
			frameRoot.Add(menu);
			return true;
		}

		// 열릴 때마다 목록을 새로 짓고 고리를 배치. 상위 메뉴는 왼쪽부터 시계 방향, 하위 항목은 상위 메뉴 바깥쪽에 위에서 아래로 펼침
		private void BuildRings()
		{
			menu.Clear();
			categoryButtons.Clear();
			optionButtons.Clear();
			categories = QuickMenuCatalog.Build();
			optionIndexes = new int[categories.Count];
			optionTouched = new bool[categories.Count];

			for (int categoryNumber = 0; categoryNumber < categories.Count; categoryNumber++)
			{
				int capturedCategory = categoryNumber;
				QuickMenuCategory category = categories[categoryNumber];
				float categoryAngle = 180f + 360f * categoryNumber / categories.Count;
				Button categoryButton = MakeButton(category.Label, categoryItemRadius, PolarOffset(categoryAngle, categoryRingRadius), USS_CATEGORY);
				categoryButton.RegisterCallback<PointerEnterEvent>(_ => SetCategory(capturedCategory));
				categoryButtons.Add(categoryButton);
				menu.Add(categoryButton);

				List<Button> buttons = new();
				int currentIndex = 0;
				// 바깥으로 펼치는 쪽 (왼쪽 상위 메뉴는 왼쪽) 에서도 위에서 아래로 같은 순서가 되게 각도 방향을 맞춤
				float sign = Mathf.Cos(categoryAngle * Mathf.Deg2Rad) >= 0f ? 1f : -1f;
				for (int optionNumber = 0; optionNumber < category.Options.Count; optionNumber++)
				{
					int capturedOption = optionNumber;
					QuickMenuOption option = category.Options[optionNumber];
					float offset = (optionNumber - (category.Options.Count - 1) * 0.5f) * optionStepDegrees;
					Button optionButton = MakeButton(option.Label, optionItemRadius, PolarOffset(categoryAngle + sign * offset, optionRingRadius));
					optionButton.RegisterCallback<PointerEnterEvent>(_ => TouchOption(capturedCategory, capturedOption));
					optionButton.clicked += () => Choose(capturedCategory, capturedOption);
					buttons.Add(optionButton);
					menu.Add(optionButton);
					if (option.IsCurrent())
						currentIndex = optionNumber;
				}
				optionButtons.Add(buttons);
				optionIndexes[categoryNumber] = currentIndex;
			}

			BuildHint();
		}

		// 고른 항목의 설명과 조작 키. 양 끝이 옅어지는 어두운 띠는 알림 (NoticeBand) 과 같은 그림
		private void BuildHint()
		{
			VisualElement hint = MenuWindow.Part(menu, USS_HINT);
			NoticeBand.AddFade(hint);
			noteLabel = MenuWindow.Text(hint, USS_NOTE);
			VisualElement keys = MenuWindow.Part(hint, USS_KEYS);
			AddKeys(keys, "메뉴", "<Keyboard>/a", "<Keyboard>/d");
			AddKeys(keys, "항목", "<Keyboard>/w", "<Keyboard>/s");
			AddKeys(keys, "떼면 적용", KeybindRegistry.GetCurrentPath(InputEventType.CameraControlModeToggle));
		}

		private static void AddKeys(VisualElement parent, string actionName, params string[] paths)
		{
			foreach (string path in paths)
				parent.Add(KeyPicture.Create(path));
			MenuWindow.Text(parent, USS_KEY_NAME).text = actionName;
		}

		private static Vector2 PolarOffset(float degrees, float radius)
		{
			float radians = degrees * Mathf.Deg2Rad;
			return new Vector2(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius);
		}

		// center 는 가운데 기준 칸 중심 위치 (px). 칸은 정사각
		private static Button MakeButton(string label, float radius, Vector2 center, string extraClass = null)
		{
			Button button = new Button { text = label };
			button.AddToClassList(MenuWindow.TILE_CLASS);
			button.AddToClassList(USS_ITEM);
			if (extraClass != null)
				button.AddToClassList(extraClass);
			button.style.width = radius * 2f;
			button.style.height = radius * 2f;
			button.style.left = center.x - radius;
			button.style.top = center.y - radius;
			return button;
		}

		private void Update()
		{
			if (EnsureBuilt() == false)
				return;
			if (InputManager.TryGetExistingInstance(out InputManager inputManager) == false)
				return;

			bool canOpen = inputManager.IsFreeCursorHeld && CanShowNow();
			if (canOpen == false)
			{
				if (isOpen)
					Close(applyTouched: inputManager.IsFreeCursorHeld == false);
				heldSeconds = 0f;
				return;
			}

			heldSeconds += Time.unscaledDeltaTime;
			if (isOpen == false && heldSeconds >= showDelaySeconds)
				Open(inputManager);
			if (isOpen)
				ReadKeyboardStep(inputManager);
		}

		// 월드를 걷는 중에만. 창이 열렸거나 (같은 키를 탭 넘기기로 씀), 일시정지, 타이핑, 대사 중이면 안 뜸
		private static bool CanShowNow()
		{
			if (CameraManager.TryGetExistingInstance(out CameraManager cameraManager) == false)
				return false;
			if (cameraManager.CurrentContentMode != ContentCameraMode.Normal && cameraManager.CurrentContentMode != ContentCameraMode.Dungeon)
				return false;
			if (cameraManager.IsSweepView || cameraManager.IsDialogueFocused || cameraManager.IsExternallyControlled)
				return false;
			return GameConditionBridge.Get(GameConditionType.IsPointerUIOpen) == false
				&& GameConditionBridge.Get(GameConditionType.IsPaused) == false
				&& GameConditionBridge.Get(GameConditionType.IsTyping) == false;
		}

		private void Open(InputManager inputManager)
		{
			BuildRings();
			isOpen = true;
			categoryIndex = 0;
			wasKeyStepHeld = inputManager.RawMoveInput.sqrMagnitude >= keyStepThreshold * keyStepThreshold;
			inputManager.IsMoveCaptured = true;
			menu.AddToClassList(USS_VISIBLE);
			Refresh();
		}

		// applyTouched: Tab 을 뗐을 때만 건드린 항목을 적용. 창이 열리는 등 다른 이유로 닫히면 적용하지 않음
		private void Close(bool applyTouched)
		{
			isOpen = false;
			SetMoveCaptured(false);
			menu.RemoveFromClassList(USS_VISIBLE);
			if (applyTouched == false)
				return;
			for (int categoryNumber = 0; categoryNumber < categories.Count; categoryNumber++)
			{
				if (optionTouched[categoryNumber] == false)
					continue;
				QuickMenuOption option = categories[categoryNumber].Options[optionIndexes[categoryNumber]];
				if (option.IsCurrent() == false)
					option.Apply();
			}
		}

		private static void SetMoveCaptured(bool isCaptured)
		{
			if (InputManager.TryGetExistingInstance(out InputManager inputManager))
				inputManager.IsMoveCaptured = isCaptured;
		}

		// 방향 키를 한 번 눌러 한 칸. 누르고 있어도 한 칸만 (뗄 때까지 다시 안 움직임). 좌우는 상위 메뉴, 위아래는 하위 항목
		private void ReadKeyboardStep(InputManager inputManager)
		{
			if (categories.Count == 0)
				return;
			Vector2 move = inputManager.RawMoveInput;
			bool isStepHeld = move.sqrMagnitude >= keyStepThreshold * keyStepThreshold;
			if (isStepHeld && wasKeyStepHeld == false)
			{
				if (Mathf.Abs(move.x) >= Mathf.Abs(move.y))
					SetCategory(Wrap(categoryIndex + (move.x > 0f ? 1 : -1), categories.Count));
				else
				{
					int count = categories[categoryIndex].Options.Count;
					TouchOption(categoryIndex, Wrap(optionIndexes[categoryIndex] + (move.y < 0f ? 1 : -1), count));
				}
			}
			wasKeyStepHeld = isStepHeld;
		}

		private static int Wrap(int index, int count) => (index % count + count) % count;

		private void SetCategory(int index)
		{
			if (categoryIndex == index)
				return;
			categoryIndex = index;
			UiSfx.Play(UiSfxEvent.FocusMove);
			Refresh();
		}

		// 하위 항목에 올리거나 키로 옮김. 그 상위 메뉴를 펼치고, 이번에 건드린 항목으로 기억
		private void TouchOption(int categoryNumber, int optionNumber)
		{
			bool changed = categoryIndex != categoryNumber || optionIndexes[categoryNumber] != optionNumber;
			categoryIndex = categoryNumber;
			optionIndexes[categoryNumber] = optionNumber;
			optionTouched[categoryNumber] = true;
			if (changed)
				UiSfx.Play(UiSfxEvent.FocusMove);
			Refresh();
		}

		// 클릭: 바로 적용. 메뉴는 Tab 을 뗄 때까지 둠
		private void Choose(int categoryNumber, int optionNumber)
		{
			categoryIndex = categoryNumber;
			optionIndexes[categoryNumber] = optionNumber;
			optionTouched[categoryNumber] = false;
			categories[categoryNumber].Options[optionNumber].Apply();
			UiSfx.Play(UiSfxEvent.Confirm);
			Refresh();
		}

		private void Refresh()
		{
			for (int categoryNumber = 0; categoryNumber < categories.Count; categoryNumber++)
			{
				bool isOpenCategory = categoryNumber == categoryIndex;
				categoryButtons[categoryNumber].EnableInClassList(USS_ITEM_ACTIVE, isOpenCategory);
				for (int optionNumber = 0; optionNumber < optionButtons[categoryNumber].Count; optionNumber++)
				{
					Button optionButton = optionButtons[categoryNumber][optionNumber];
					// 고른 상위 메뉴의 하위 항목만 보임
					optionButton.style.display = isOpenCategory ? DisplayStyle.Flex : DisplayStyle.None;
					optionButton.EnableInClassList(USS_ITEM_ACTIVE, optionNumber == optionIndexes[categoryNumber]);
					optionButton.EnableInClassList(USS_ITEM_CURRENT, categories[categoryNumber].Options[optionNumber].IsCurrent());
				}
			}
			QuickMenuOption highlighted = categories[categoryIndex].Options[optionIndexes[categoryIndex]];
			noteLabel.text = highlighted.Note;
		}
	}
}
