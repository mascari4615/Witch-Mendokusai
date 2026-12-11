using UnityEngine;

namespace WitchMendokusai
{
	// 자유 시점 (MouseLook) 에서 휠만으로 하는 줌. 거리 값과 감쇠의 주인은 MCamera (ZoomTarget, zoomSmoothTime), 여기는 입력 판정과 한도만
	// - 어깨 시점 (전투 시야) 중에는 어깨 거리 배율을 바꿈 (shoulderZoomTarget)
// - 마우스가 잠겨 시점을 쥔 동안만 (UpdateCursorState 가 UI, 일시정지, 타이핑, Tab 해방, 포커스 상실을 이미 걸러냄)
	// - 훑기, 줌 불허 궤도 설정 (이동, 실내), 대화 샷, 외부 임대, 자유 위치 카메라, 1인칭 중에는 안 함
	// - Ctrl + 휠은 기존 경로 (InputEventType.Scroll 에서 Zoom) 가 그대로 담당. 고정 시점은 그쪽만
	public partial class CameraManager
	{
		[Header("휠 줌 (자유 시점)")]
		[Tooltip("자유 시점에서 보조키 없이 휠로 확대 축소")]
		[SerializeField] private bool wheelZoomEnabled = true;

		[Tooltip("휠 한 칸당 거리 변화 비율. 0.1 이면 한 칸에 현재 거리의 10% 만큼 가까워지거나 멀어짐")]
		[SerializeField, Range(0.01f, 0.5f)] private float wheelZoomRatioPerNotch = 0.1f;

		[Tooltip("기본 거리 대비 가장 가까운 비율. 0.4 면 기본의 40% 거리까지 확대")]
		[SerializeField, Range(0.1f, 1f)] private float wheelZoomMinRatio = 0.4f;

		[Tooltip("기본 거리 대비 가장 먼 비율. 카메라 자체의 최대 줌 (MCamera maxZoom) 이 더 작으면 그쪽이 우선")]
		[SerializeField, Min(1f)] private float wheelZoomMaxRatio = 2f;

		[Tooltip("던전에서 가장 가까운 비율")]
		[SerializeField, Range(0.1f, 1f)] private float dungeonWheelZoomMinRatio = 0.6f;

		[Tooltip("던전에서 가장 먼 비율. 1 이면 확대만. 전투 시야 경계 (combatViewMaxDepth) 가 기본 거리의 화면 윗끝에 맞춰져 있어 더 멀면 적이 화면 안에서 튀어나옴")]
		[SerializeField, Min(1f)] private float dungeonWheelZoomMaxRatio = 1f;

		[Header("휠 줌 (어깨 시점)")]
		[Tooltip("어깨 시점 거리의 가장 가까운 비율. 0.5 면 기본 거리의 절반까지 확대")]
		[SerializeField, Range(0.1f, 1f)] private float shoulderWheelZoomMinRatio = 0.4f;

		[Tooltip("어깨 시점 거리의 가장 먼 비율")]
		[SerializeField, Min(1f)] private float shoulderWheelZoomMaxRatio = 2.2f;

		[Tooltip("어깨 시점 휠 줌이 목표 거리를 따라가는 시간 (초)")]
		[SerializeField, Min(0.01f)] private float shoulderWheelZoomSmoothTime = 0.12f;

		// 어깨 시점 거리의 배율. 목표는 휠이 쓰고 현재는 SmoothDamp 로 따라감. 전투가 끝나도 유지 (플레이어가 고른 거리)
		private float shoulderZoomTarget = 1f;
		private float shoulderZoomCurrent = 1f;
		private float shoulderZoomVelocity;

		private void UpdateWheelZoom()
		{
			if (CanWheelZoom() == false)
				return;

			float notches = OverheadCameraRig.ToNotches(inputManager.ScrollWheelDelta);
			if (Mathf.Approximately(notches, 0f))
				return;

			if (IsShoulderViewActive)
			{
				shoulderZoomTarget = WheelZoom.NextDistance(shoulderZoomTarget, notches, wheelZoomRatioPerNotch, 1f, shoulderWheelZoomMinRatio, shoulderWheelZoomMaxRatio);
				return;
			}

			// 줌을 허용하는 궤도 설정 (연구소 안 탐험 시점) 은 그 설정의 거리를 바꿈
			if (curCamera.OrbitProfile != null)
			{
				curCamera.SetProfileZoom(WheelZoom.NextDistance(curCamera.ProfileDistance, notches, wheelZoomRatioPerNotch, curCamera.OrbitProfile.Distance, curCamera.OrbitProfile.ZoomMinRatio, curCamera.OrbitProfile.ZoomMaxRatio));
				return;
			}

			bool isDungeon = CurrentContentMode == ContentCameraMode.Dungeon;
			float minRatio = isDungeon ? dungeonWheelZoomMinRatio : wheelZoomMinRatio;
			float maxRatio = isDungeon ? dungeonWheelZoomMaxRatio : wheelZoomMaxRatio;
			// ZoomTarget 대입 때 MCamera 의 최소, 최대 줌으로 한 번 더 자름
			curCamera.ZoomTarget = WheelZoom.NextDistance(curCamera.ZoomTarget, notches, wheelZoomRatioPerNotch, curCamera.DefaultZoom, minRatio, maxRatio);
		}

		private bool CanWheelZoom()
		{
			// isCursorLockedForLook 은 inputManager 가 주입된 뒤에만 참이라 inputManager null 판정은 따로 안 둠
			// curCamera 는 Awake 에서 정해지지만, 중복 인스턴스는 Awake 에서 Destroy 되며 정하지 않고 끝나 그 프레임 LateUpdate 에서 null 일 수 있음
			return wheelZoomEnabled
				&& curCamera != null
				&& isCursorLockedForLook
				&& IsSweepView == false
				&& IsFreePositionMode == false
				&& Perspective == CameraPerspective.ThirdPerson
				&& (curCamera.OrbitProfile == null || curCamera.OrbitProfile.AllowZoom)
				&& IsDialogueFocused == false
				&& IsExternallyControlled == false
				&& inputManager.IsZoomModifierHeld == false;
		}
	}
}
