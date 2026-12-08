using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 어깨 너머 시점이 한 프레임에 내는 값. 거리, 세로 FOV, 피벗 높이, 옆 오프셋 (오른쪽이 양수) </summary>
	public readonly struct ShoulderViewValues
	{
		public readonly float Distance;
		public readonly float FieldOfView;
		public readonly float PivotHeight;
		public readonly float LateralOffset;

		public ShoulderViewValues(float distance, float fieldOfView, float pivotHeight, float lateralOffset)
		{
			Distance = distance;
			FieldOfView = fieldOfView;
			PivotHeight = pivotHeight;
			LateralOffset = lateralOffset;
		}
	}

	/// <summary>
	/// 어깨 너머 자유 시점의 수치 묶음과 값 선택 규칙. 값의 주인은 CameraManager 인스펙터
	/// 단위는 월드 미터. 기준 키 1.5 m (치비). 2.2 m 모델에 맞춘 거리 14 m, 피벗 3.6 m (2026-12-06 사용자 "답답하다, 더 넓게") 를 키 비율로 줄여 화면 속 인물 크기를 유지
	/// 어깨 x 는 0 (중앙). 휠로 0.4 ~ 2.2 배 조절. 당길수록 피벗이 얼굴 높이로 내려감
	/// 벽 처리는 여기 없음. CinemachineComponentDeoccluder 가 맡음 (당길 땐 즉시, 풀 땐 SmoothDamp)
	/// </summary>
	[Serializable]
	public sealed class ShoulderViewProfile
	{
		[field: SerializeField, Min(0.5f), Tooltip("카메라까지 로컬 거리 (m). 피치 배율 전의 값. 피치 0 에서는 0.707 배")]
		public float BaseDistance { get; private set; } = 7f;

		[field: SerializeField, Min(0.1f), Tooltip("거리 최솟값 (m). 피치 배율로 줄어들어도 이보다 가깝지 않음")]
		public float MinDistance { get; private set; } = 0.25f;

		[field: SerializeField, Min(0f), Tooltip("발 위치에서 피벗까지 높이 (m). 머리 위쪽에 두면 캐릭터가 화면 아래쪽에 서고 시선이 멀리 감")]
		public float PivotHeight { get; private set; } = 2f;

		[field: SerializeField, Min(0f), Tooltip("가장 가까이 당겼을 때의 피벗 높이 (m). 얼굴 높이에 두면 확대할 때 인물이 화면 가운데로 옴")]
		public float NearPivotHeight { get; private set; } = 0.9f;

		[field: SerializeField, Range(20f, 100f), Tooltip("세로 FOV (도)")]
		public float FieldOfView { get; private set; } = 68f;

		[field: SerializeField, Min(1f), Tooltip("달리는 중 FOV 배수")]
		public float SprintFovMultiplier { get; private set; } = 1.3f;

		[field: SerializeField, Min(0.01f), Tooltip("달리기 FOV 로 바뀌는 SmoothDamp 시간 (초)")]
		public float SprintFovSmoothTime { get; private set; } = 0.2f;

		[field: SerializeField, Range(0.1f, 1f), Tooltip("달리는 중 마우스 감도 배수. 감도는 FOV 비율도 곱해짐")]
		public float SprintLookScale { get; private set; } = 0.5f;

		[field: SerializeField, Range(-89f, 0f), Tooltip("위로 볼 수 있는 한계 (도, 음수가 위)")]
		public float MinPitch { get; private set; } = -70f;

		[field: SerializeField, Range(0f, 89f), Tooltip("아래로 볼 수 있는 한계 (도)")]
		public float MaxPitch { get; private set; } = 70f;

		[field: SerializeField, Range(-89f, 89f), Tooltip("전투 시야에 들어갈 때 시작하는 기울기 (도, 양수가 아래)")]
		public float EntryPitch { get; private set; } = 5f;

		[field: SerializeField, Min(0f), Tooltip("전투 시야로 들어가고 나오는 전환 시간 (초). 0 이면 즉시")]
		public float BlendSeconds { get; private set; } = 0.25f;

		[field: SerializeField, Tooltip("어깨 시점의 추종 감쇠. 0 이면 감쇠 없음 (피벗을 매 프레임 즉시 따라감). 플레이어가 떨려 보이면 키움")]
		public Vector3 FollowDamping { get; private set; } = Vector3.zero;

		[field: SerializeField, Tooltip("어깨 오프셋 단계별 옆 이동 (m). 설정의 단계 수 (CombatViewSettings.OFFSET_STEP_COUNT) 와 같은 개수")]
		public float[] OffsetChoices { get; private set; } = { 0.4f, 0.6f, 0.8f };

		/// <summary>
		/// 거리 배율. 위로 볼수록 가깝고 (-70도 0.333), 아래로 볼수록 멀다 (70도 0.943). 수평 0.707
		/// pitchDegrees 는 아래가 양수
		/// </summary>
		public static float DistanceScale(float pitchDegrees)
			=> Mathf.Sqrt(1f - (1f - pitchDegrees / 90f) * 0.5f);

		/// <summary> 한 프레임 값. sprintFovFactor 는 1 (평소) 에서 SprintFovMultiplier 사이의 부드러운 값 </summary>
		public ShoulderViewValues Evaluate(float pitchDegrees, float sprintFovFactor, ShoulderSide side, int offsetStep)
		{
			float distance = Mathf.Max(MinDistance, BaseDistance * DistanceScale(pitchDegrees));
			float lateral = side == ShoulderSide.Center ? 0f
				: side == ShoulderSide.Right ? OffsetChoices[offsetStep]
				: -OffsetChoices[offsetStep];
			return new ShoulderViewValues(distance, FieldOfView * sprintFovFactor, PivotHeight, lateral);
		}

		/// <summary> 마우스 감도 배수. FOV 가 넓은 만큼 곱하고 (기준 FOV 대비), 달리는 중이면 SprintLookScale 도 곱함 </summary>
		public float LookScale(float currentFieldOfView, bool isSprinting)
			=> currentFieldOfView / FieldOfView * (isSprinting ? SprintLookScale : 1f);

		/// <summary> 휠 배율에 따른 피벗 높이. 1 (기본 거리) 이상은 PivotHeight, minZoomRatio 로 당길수록 NearPivotHeight 로 내려감 </summary>
		public float PivotHeightAt(float zoomRatio, float minZoomRatio)
			=> Mathf.Lerp(NearPivotHeight, PivotHeight, Mathf.InverseLerp(minZoomRatio, 1f, zoomRatio));

		public float ClampPitch(float pitchDegrees) => Mathf.Clamp(pitchDegrees, MinPitch, MaxPitch);
	}
}
