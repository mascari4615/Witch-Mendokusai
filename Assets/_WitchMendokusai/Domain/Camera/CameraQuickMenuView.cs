using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 카메라 시점 퀵 메뉴. Tab 을 누르고 있으면 화면 가운데에 동그란 칸 셋 (자유 시점, 탑뷰, TPS) 이 뜸.
	/// 마우스: 칸 위에 올리면 고름, 클릭하면 바로 적용. 키보드: A, D (또는 W, S) 로 칸을 옮기고 Tab 을 떼면 고른 칸 적용 (방향 키는 메뉴가 쥐어 캐릭터는 안 걸음).
	/// 전투 상태로 시점이 저절로 바뀌는 일은 없고, 시점은 이 메뉴와 설정 창에서만 바뀜 (사용자 2026-12-05)
	/// UIRoot 가 만들어 HUD 층의 전체 화면 프레임에 붙임. 모양은 CameraQuickMenu.uss
	/// </summary>
	public class CameraQuickMenuView : MonoBehaviour
	{
		private const string USS_ROOT = "wm-camera-menu";
		private const string USS_VISIBLE = USS_ROOT + "--visible";
		private const string USS_TITLE = USS_ROOT + "__title";
		private const string USS_HINT = USS_ROOT + "__hint";
		private const string USS_ITEM = USS_ROOT + "__item";
		private const string USS_ITEM_CURRENT = USS_ITEM + "--current";
		private const string USS_ITEM_ACTIVE = USS_ITEM + "--active";

		[SerializeField, Min(0f), Tooltip("순간 탭 (상점 탭 넘기기와 같은 키) 에는 뜨지 않게 하는 누름 시간 (초)")] private float showDelaySeconds = 0.18f;
		[SerializeField, Min(0f), Tooltip("가운데에서 칸 중심까지의 거리 (px)")] private float ringRadius = 150f;
		[SerializeField, Min(1f), Tooltip("칸 반지름 (px). 칸 크기는 여기서 정함")] private float itemRadius = 66f;
		[SerializeField, Range(0.1f, 1f), Tooltip("방향 키를 눌렀다고 보는 세기 (0 에서 1)")] private float keyStepThreshold = 0.6f;

		public StyleSheet Style { private get; set; }

		private VisualElement frameRoot;
		private VisualElement menu;
		private readonly Dictionary<CameraViewPreset, Button> itemButtons = new();
		private Label hintLabel;
		private float heldSeconds;
		private bool isOpen;
		private CameraViewPreset highlighted;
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

			FullScreenFrame frame = UIRoot.Instance.CreateFullScreenFrame(layer, "CameraQuickMenu", persistent: true);
			frameRoot = frame.Root;
			frameRoot.pickingMode = PickingMode.Ignore;

			menu = new VisualElement { name = "CameraQuickMenu", pickingMode = PickingMode.Ignore };
			menu.AddToClassList(USS_ROOT);

			Label title = new Label("시점") { pickingMode = PickingMode.Ignore };
			title.AddToClassList(USS_TITLE);
			menu.Add(title);

			itemButtons.Clear();
			for (int index = 0; index < CameraViewPresets.ALL.Length; index++)
			{
				CameraViewPreset preset = CameraViewPresets.ALL[index];
				Button button = new Button { text = CameraViewPresets.Name(preset) };
				button.AddToClassList(USS_ITEM);
				button.style.width = itemRadius * 2f;
				button.style.height = itemRadius * 2f;
				button.style.borderTopLeftRadius = itemRadius;
				button.style.borderTopRightRadius = itemRadius;
				button.style.borderBottomLeftRadius = itemRadius;
				button.style.borderBottomRightRadius = itemRadius;
				// 위 가운데에서 시계 방향으로 세 칸
				float angle = (-90f + 120f * index) * Mathf.Deg2Rad;
				button.style.left = Mathf.Cos(angle) * ringRadius - itemRadius;
				button.style.top = Mathf.Sin(angle) * ringRadius - itemRadius;
				button.RegisterCallback<PointerEnterEvent>(_ => Highlight(preset));
				button.clicked += () => Choose(preset);
				itemButtons[preset] = button;
				menu.Add(button);
			}

			hintLabel = new Label { pickingMode = PickingMode.Ignore };
			hintLabel.AddToClassList(USS_HINT);
			menu.Add(hintLabel);

			frameRoot.Add(menu);
			return true;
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
					Close(applyHighlight: inputManager.IsFreeCursorHeld == false);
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
			isOpen = true;
			highlighted = CameraViewPresets.Current;
			wasKeyStepHeld = inputManager.RawMoveInput.sqrMagnitude >= keyStepThreshold * keyStepThreshold;
			inputManager.IsMoveCaptured = true;
			menu.AddToClassList(USS_VISIBLE);
			Refresh();
		}

		// applyHighlight: Tab 을 뗐을 때만 고른 칸을 적용. 창이 열리는 등 다른 이유로 닫히면 적용하지 않음
		private void Close(bool applyHighlight)
		{
			isOpen = false;
			SetMoveCaptured(false);
			menu.RemoveFromClassList(USS_VISIBLE);
			if (applyHighlight && highlighted != CameraViewPresets.Current)
				CameraViewPresetSwitch.Apply(highlighted);
		}

		private static void SetMoveCaptured(bool isCaptured)
		{
			if (InputManager.TryGetExistingInstance(out InputManager inputManager))
				inputManager.IsMoveCaptured = isCaptured;
		}

		// 방향 키를 한 번 눌러 한 칸. 누르고 있어도 한 칸만 (뗄 때까지 다시 안 움직임)
		private void ReadKeyboardStep(InputManager inputManager)
		{
			Vector2 move = inputManager.RawMoveInput;
			bool isStepHeld = move.sqrMagnitude >= keyStepThreshold * keyStepThreshold;
			if (isStepHeld && wasKeyStepHeld == false)
			{
				// 오른쪽과 아래는 다음 칸, 왼쪽과 위는 이전 칸
				bool isNext = Mathf.Abs(move.x) >= Mathf.Abs(move.y) ? move.x > 0f : move.y < 0f;
				int index = System.Array.IndexOf(CameraViewPresets.ALL, highlighted);
				int count = CameraViewPresets.ALL.Length;
				Highlight(CameraViewPresets.ALL[(index + (isNext ? 1 : count - 1)) % count]);
			}
			wasKeyStepHeld = isStepHeld;
		}

		private void Highlight(CameraViewPreset preset)
		{
			if (highlighted == preset)
				return;
			highlighted = preset;
			UiSfx.Play(UiSfxEvent.FocusMove);
			Refresh();
		}

		// 클릭: 바로 적용하고 그 칸을 현재로 표시. 메뉴는 Tab 을 뗄 때까지 둠
		private void Choose(CameraViewPreset preset)
		{
			highlighted = preset;
			CameraViewPresetSwitch.Apply(preset);
			UiSfx.Play(UiSfxEvent.Confirm);
			Refresh();
		}

		private void Refresh()
		{
			CameraViewPreset current = CameraViewPresets.Current;
			foreach (KeyValuePair<CameraViewPreset, Button> pair in itemButtons)
			{
				pair.Value.EnableInClassList(USS_ITEM_ACTIVE, pair.Key == highlighted);
				pair.Value.EnableInClassList(USS_ITEM_CURRENT, pair.Key == current);
			}
			hintLabel.text = CameraViewPresets.Note(highlighted) + "\nA D 로 고르고 Tab 을 떼면 적용, 또는 클릭";
		}
	}
}
