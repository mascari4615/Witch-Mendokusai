using UnityEngine;

namespace WitchMendokusai
{
	// 씬의 옛 uGUI 재화 칸 자리에서 UI Toolkit 재화 줄 (CurrencyRow) 을 띄움. 값은 자식 클래스가 채움
	// 옛 칸은 씬에 남아 있지만 늘 투명. 씬에서 지우는 일은 남음
	// 숨는 때는 마을 스킬 바 (UISkillBar) 와 같음: 던전 판, 대화, 카드 선택, 상자, 결과
	// 던전에서 숨기는 이유: 판 안에서는 못 쓰는 값. 전체 냥은 ESC 메뉴, 판 냥은 작은 지도 아래 줄 (SurvivalMinimap)
	public abstract class CurrencyRowView : MonoBehaviour
	{
		// VisualElement 는 MonoBehaviour 생성 때 못 만들어서 Awake 에서 만듦
		protected CurrencyRow Row { get; private set; }

		protected abstract string KindClass { get; }

		private void Awake()
		{
			Row = new CurrencyRow(KindClass);
			HideLegacyBlock();
		}

		private void HideLegacyBlock()
		{
			if (TryGetComponent(out CanvasGroup group) == false)
				group = gameObject.AddComponent<CanvasGroup>();
			group.alpha = 0f;
			group.blocksRaycasts = false;
			group.interactable = false;
		}

		private void LateUpdate()
		{
			if (UIRoot.Instance == null || UIRoot.Instance.HudLayer == null)
				return;

			// 씬이 내려가면 HUD 층에서 치워지므로 떨어져 있으면 다시 붙임
			if (Row.parent != UIRoot.Instance.HudLayer)
				UIRoot.Instance.HudLayer.Add(Row);
			// 건축 모드는 전투 HUD 만 숨기는 요청이라 재화는 남음 (재료와 값 확인)
			bool isBuildMode = GameModeManager.TryGetExistingInstance(out GameModeManager gameModeManager) && gameModeManager.IsBuildMode;
			Row.SetVisible(DungeonManagerBridge.IsDungeon == false && (UIHideWhileChatting.IsHidden == false || isBuildMode));
		}

		protected virtual void OnDisable() => Row.RemoveFromHierarchy();
	}
}
