using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

namespace WitchMendokusai
{
	// 던전 카메라일 때 전투 시야 경계 (CombatView) 를 켬. 안개는 하늘 설정 (SkyDirector) 그대로, 여기서 안 건드림 (사용자 2026-11-22)
	public partial class CameraManager
	{
		[Header("전투 시야 (던전)")]
		[Tooltip("던전 카메라 앞 이 깊이 (m) 까지만 화면 안으로 침. 적 생성과 반납, 화면 처치, 얼음, 장식 그리기가 같은 경계. 어깨 시점 동안은 반경 판정 (아래) 이라 안 쓰임. 0 이면 끔")]
		[SerializeField, Min(0f)] private float combatViewMaxDepth = 36f;

		[Tooltip("개발자 창 표시 탭에서 고르는 던전 카메라 각도 (도). 기본 각은 Camera.prefab 의 Camera_Dungeon 회전")]
		[SerializeField] private float[] dungeonPitchChoices = { 30f, 40f, 50f };

		[Tooltip("어깨 시점인 동안 위협 범위 반경 (m). 적 생성과 반납, 화면 처치, 얼음, 장식 그리기가 카메라 앞 절두체 대신 플레이어 둘레 이 반경 안을 씀. 쿼터뷰 절두체와 같은 넓이 (약 1200 제곱미터) 가 반경 20. 0 이면 항상 절두체. 생성 정책 OffscreenRing 을 쓰면 OffscreenMaxDistance 가 이 반경 더하기 여유 (visibilityPadding) 보다 커야 반경 밖에 생성됨")]
		[SerializeField, Min(0f)] private float threatReachRadius = 20f;

		public IReadOnlyList<float> DungeonPitchChoices => dungeonPitchChoices;
		public float DungeonPitch => DungeonCamera.BasePitch;
		public void SetDungeonPitch(float pitch) => DungeonCamera.SetBasePitch(pitch);
		private MCamera DungeonCamera => cameras.First(mCamera => mCamera.ContentCameraMode == ContentCameraMode.Dungeon);

		private CinemachineComponentDeoccluder dungeonDeoccluder;

		private void UpdateDungeonDeoccluder(ContentCameraMode mode)
		{
			bool useDungeonDeoccluder = mode == ContentCameraMode.Dungeon && LayeredDungeonTerrain.Active != null;
			if (useDungeonDeoccluder && dungeonDeoccluder == null)
				dungeonDeoccluder = curCamera.gameObject.AddComponent<CinemachineComponentDeoccluder>();
			if (dungeonDeoccluder != null)
				dungeonDeoccluder.enabled = useDungeonDeoccluder;
		}

		// 위협 범위: 어깨 시점이면 반경, 아니면 절두체. 36 m 깊이 경계는 절두체일 때만 쓰이므로 어깨 시점 동안도 그대로 둠
		// 어깨 시점 상태 (UpdateShoulderView) 보다 먼저 불려 한 프레임 늦게 따라감
		private void UpdateCombatView()
		{
			bool active = CurrentContentMode == ContentCameraMode.Dungeon;
			CombatView.SetMaxDepth(active ? combatViewMaxDepth : 0f);
			ThreatReach.SetRadius(active && IsShoulderViewActive ? threatReachRadius : 0f);
		}

		private void OnDisable()
		{
			CombatView.SetMaxDepth(0f);
			ThreatReach.SetRadius(0f);
			AimScreen.IsCenterAim = false;
		}
	}
}
