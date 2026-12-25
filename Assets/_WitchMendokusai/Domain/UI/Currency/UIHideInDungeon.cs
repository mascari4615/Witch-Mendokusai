using UnityEngine;

namespace WitchMendokusai
{
	// 마을에서만 쓰는 uGUI 조각을 던전 판 동안 숨김. 오브젝트는 켜 둔 채 투명하게만 해서 갱신 코루틴은 그대로 돎
	// 전체 냥, 일할 수 있는 인형 수: 판 안에서는 못 쓰는 값. 전체 냥은 ESC 메뉴, 판 냥은 작은 지도 아래 줄 (SurvivalMinimap)
	public class UIHideInDungeon : MonoBehaviour
	{
		private CanvasGroup group;

		public static void Attach(GameObject target)
		{
			if (target.TryGetComponent(out UIHideInDungeon _) == false)
				target.AddComponent<UIHideInDungeon>();
		}

		private void Awake()
		{
			if (TryGetComponent(out group) == false)
				group = gameObject.AddComponent<CanvasGroup>();
		}

		private void LateUpdate()
		{
			bool isVisible = DungeonManagerBridge.IsDungeon == false;
			float alpha = isVisible ? 1f : 0f;
			if (Mathf.Approximately(group.alpha, alpha))
				return;
			group.alpha = alpha;
			group.blocksRaycasts = isVisible;
		}
	}
}
