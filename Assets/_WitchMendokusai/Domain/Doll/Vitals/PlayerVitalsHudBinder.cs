using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 조작 인물의 능력치를 체력 묶음 (PlayerVitalsHud) 에 옮김. UIRoot 가 만들고 마을과 던전이 같이 씀
	// 옛 uGUI 막대 ([Block] Bars) 는 씬에 두고 실행 중에만 끔
	// 숨는 때 (대화, 카드 선택, 상자, 결과) 는 옛 아래 띠의 CanvasGroup 을 그대로 따라감. 조건을 두 곳에 적지 않으려고
	public class PlayerVitalsHudBinder : MonoBehaviour
	{
		private const string LEGACY_BARS_NAME = "[Block] Bars";

		// VisualElement 는 MonoBehaviour 생성 때 못 만들어서 처음 쓸 때 만듦
		private PlayerVitalsHud hud;
		private UnitStat unitStat;
		private CanvasGroup lowerGroup;

		// 모델을 입은 뒤 자세와 표정이 자리 잡을 때까지 기다리는 프레임
		private const int PORTRAIT_POSE_FRAMES = 2;
		[SerializeField] private PlayerPortraitSettings portraitSettings = new();
		private PlayerObject player;
		private PlayerPortraitCamera portraitCamera;
		// 0 이상이면 그만큼 프레임을 기다린 뒤 초상을 찍음
		private int portraitWaitFrames = -1;

		private void Awake()
		{
			EventBusBridge.Subscribe<PlayerObjectBoundEvent>(OnObjectBound);
			EventBusBridge.Subscribe<PlayerDespawnedEvent>(OnDespawned);
		}

		private void OnDestroy()
		{
			EventBusBridge.Unsubscribe<PlayerObjectBoundEvent>(OnObjectBound);
			EventBusBridge.Unsubscribe<PlayerDespawnedEvent>(OnDespawned);
			UnbindPlayer();
			portraitCamera?.Dispose();
			hud?.RemoveFromHierarchy();
		}

		private void OnObjectBound(PlayerObjectBoundEvent boundEvent)
		{
			hud ??= new PlayerVitalsHud();
			unitStat = boundEvent.UnitStat;
			// 2D 표현이면 인형 그림. 3D 면 그 모델을 찍어 덮음
			hud.SetPortrait(boundEvent.UnitData.Sprite);
			UnbindPlayer();
			player = boundEvent.Object as PlayerObject;
			if (player != null)
				player.OnAvatarApplied += RequestPortrait;
			RequestPortrait();
		}

		private void UnbindPlayer()
		{
			if (player != null)
				player.OnAvatarApplied -= RequestPortrait;
			player = null;
		}

		private void RequestPortrait() => portraitWaitFrames = PORTRAIT_POSE_FRAMES;

		private void UpdatePortrait()
		{
			if (portraitWaitFrames < 0 || portraitWaitFrames-- > 0)
				return;
			if (player == null || player.IsAvatar3D == false || player.TryGetHatMount(out HatMount mount) == false)
				return;
			// 맞은 얼굴이나 감은 눈이 초상으로 굳지 않게 평소 모습이 될 때까지 다음 프레임에 다시 봄
			if (player.IsAvatarAtRest == false)
			{
				portraitWaitFrames = 0;
				return;
			}
			portraitCamera ??= new PlayerPortraitCamera(portraitSettings);
			portraitCamera.Shoot(mount.Parent, player.ModelPivot);
			hud.SetPortraitTexture(portraitCamera.Texture);
		}

		private void OnDespawned(PlayerDespawnedEvent despawnedEvent)
		{
			unitStat = null;
			UnbindPlayer();
			hud?.RemoveFromHierarchy();
		}

		// 체력과 경험치 변화가 모두 끝난 뒤 한 번. 값이 같으면 PlayerVitalsHud 가 바로 돌아감
		private void LateUpdate()
		{
			if (unitStat == null || UIRoot.Instance == null || UIRoot.Instance.HudLayer == null)
				return;
			UpdatePortrait();
			if (lowerGroup == null && FindLowerGroup() == false)
				return;

			// 씬이 내려가면 HUD 층에서 치워지므로 떨어져 있으면 다시 붙임
			if (hud.parent != UIRoot.Instance.HudLayer)
				UIRoot.Instance.HudLayer.Add(hud);

			bool isVisible = lowerGroup.gameObject.activeInHierarchy && lowerGroup.alpha > 0f;
			hud.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
			hud.Show(new PlayerVitals(
				unitStat[UnitStatType.HP_CUR],
				unitStat[UnitStatType.HP_MAX],
				unitStat[UnitStatType.LEVEL_CUR],
				unitStat[UnitStatType.EXP_CUR],
				unitStat[UnitStatType.EXP_MAX]));
		}

		// 아래 띠가 없는 씬은 옛 막대도 없던 곳이라 새 묶음도 안 띄움
		private bool FindLowerGroup()
		{
			UIHideWhileChatting lower = FindAnyObjectByType<UIHideWhileChatting>(FindObjectsInactive.Include);
			if (lower == null)
				return false;

			Transform legacyBars = lower.transform.Find(LEGACY_BARS_NAME);
			if (legacyBars == null)
				throw new InvalidOperationException($"{lower.name} 아래 {LEGACY_BARS_NAME} 없음");
			legacyBars.gameObject.SetActive(false);
			lowerGroup = lower.GetComponent<CanvasGroup>();
			return true;
		}
	}
}
