using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 한 프레임에 확정된 이동 조작감 값 (3D 자유 시점 전용). Active 거짓이면 기존 이동 값 (GroundMovementTuning, UnitMovement 점프 수치) 이 그대로 쓰임
	/// 값의 주인은 <see cref="MoveFeelProfile"/>. 이 구조체는 접촉면 (InputContributor, GravityContributor, JumpContributor) 으로 넘기는 읽기 전용 묶음
	/// </summary>
	public readonly struct MoveFeel
	{
		public static readonly MoveFeel None = default;

		public readonly bool Active;
		// 스탯 기준 걷기 속도에 곱하는 배율. 스탯 비례 (이동 강화 등) 는 유지됨
		public readonly float WalkSpeedScale;
		public readonly float SprintMultiplier;
		// 정지에서 최고 속도까지 걸리는 시간 (초). 가속과 감속에 같은 값. 달리기로 속도가 커지면 가속도도 같은 비율로 커짐
		public readonly float AccelerationSeconds;
		// 공중 가속도 비율 (지상 대비)
		public readonly float AirControl;
		public readonly float JumpVelocity;
		// 중력 크기 (양수, 초당 미터 제곱). 상승과 하강에 같은 값
		public readonly float Gravity;
		public readonly float CoyoteSeconds;
		// 점프 입력을 다음 이동 계산 한 번에만 유효하게 함 (착지 전에 미리 누른 점프는 기억 안 함)
		public readonly bool LatchJumpInput;
		// 점프 순간 수평 속도를 입력 방향 곱하기 속도로 덮어씀. 입력이 없으면 수평 0
		public readonly bool JumpSetsHorizontalVelocity;
		// 착지 충격 (카메라 흔들림 입력) 에 곱하는 배율. 0 이면 착지 충격 없음
		public readonly float LandingImpactScale;
		public readonly float SprintMinInputMagnitude;
		// 달리기가 유지되는 전방 각도의 코사인. 이동 입력이 카메라 전방에서 이 각도 안일 때만 달리기
		public readonly float SprintForwardMinCosine;

		public MoveFeel(
			float walkSpeedScale,
			float sprintMultiplier,
			float accelerationSeconds,
			float airControl,
			float jumpVelocity,
			float gravity,
			float coyoteSeconds,
			bool latchJumpInput,
			bool jumpSetsHorizontalVelocity,
			float landingImpactScale,
			float sprintMinInputMagnitude,
			float sprintForwardMinCosine)
		{
			Active = true;
			WalkSpeedScale = walkSpeedScale;
			SprintMultiplier = sprintMultiplier;
			AccelerationSeconds = accelerationSeconds;
			AirControl = airControl;
			JumpVelocity = jumpVelocity;
			Gravity = gravity;
			CoyoteSeconds = coyoteSeconds;
			LatchJumpInput = latchJumpInput;
			JumpSetsHorizontalVelocity = jumpSetsHorizontalVelocity;
			LandingImpactScale = landingImpactScale;
			SprintMinInputMagnitude = sprintMinInputMagnitude;
			SprintForwardMinCosine = sprintForwardMinCosine;
		}

		/// <summary>
		/// 이 입력으로 달릴 수 있나. localMoveInput 은 카메라 방향 기준 (x 오른쪽, y 앞)
		/// Active 거짓이면 항상 참 (기존 달리기 규칙 유지). 입력이 없을 때도 참 (달릴 이동이 없을 뿐 위반이 아님. 두 번 누름 판정이 손을 뗀 사이에 꺼지지 않게)
		/// </summary>
		public bool AllowsSprint(Vector2 localMoveInput)
		{
			if (Active == false)
				return true;

			float magnitude = localMoveInput.magnitude;
			if (magnitude <= 0f)
				return true;
			if (magnitude <= SprintMinInputMagnitude)
				return false;
			return localMoveInput.y / magnitude >= SprintForwardMinCosine;
		}
	}

	/// <summary>
	/// 3D 자유 시점의 이동 조작감 수치 묶음. 기준 게임의 해체 값 (기준 값) 을 WM 모델 키 비율로 환산해 <see cref="MoveFeel"/> 을 만듦
	/// 길이 단위 값 (속도, 점프 높이) 만 키 비율을 곱하고 시간 값 (가속 시간, 체공 시간) 은 그대로 둠. 같은 시간에 같은 비율의 거리를 가므로 손맛이 같음
	/// 값의 주인은 Player 인스펙터. 이 클래스는 순수 계산
	/// </summary>
	[Serializable]
	public sealed class MoveFeelProfile
	{
		[Header("기준 값 (기준 게임 해체 값)")]
		[SerializeField, Min(0.1f), Tooltip("걷기 속도 (m/s)")]
		private float referenceWalkSpeed = 7f;

		[SerializeField, Min(1f), Tooltip("달리기 속도 배율")]
		private float referenceSprintMultiplier = 1.45f;

		[SerializeField, Min(0.001f), Tooltip("정지에서 걷기 속도까지 걸리는 시간 (초). 기준 속도 7 나누기 기준 가속도 80. 감속도 같은 시간. 달리면 가속도가 속도에 비례해 시간은 그대로")]
		private float referenceAccelerationSeconds = 0.0875f;

		[SerializeField, Range(0f, 1f), Tooltip("공중 가속도 비율 (지상 대비). 공중 방향 전환에 지상의 4배 시간이 걸림")]
		private float referenceAirControl = 0.25f;

		[SerializeField, Min(0.1f), Tooltip("점프 높이 (m). 점프 속도 15, 중력 30 의 최고점")]
		private float referenceJumpHeight = 3.75f;

		[SerializeField, Min(0.05f), Tooltip("점프 시작부터 최고점까지 시간 (초). 체공 시간의 절반. 가변 점프 높이 없음, 상승과 하강 중력이 같음")]
		private float referenceJumpApexSeconds = 0.36f;

		[Header("WM 환산")]
		[SerializeField, Min(0.1f), Tooltip("WM 모델 키 나누기 기준 캐릭터 키. 3D 모델 1.5 m, 기준 캐릭터 1.95 m. 속도와 점프 높이에 곱함")]
		private float bodyHeightRatio = 0.77f;

		[SerializeField, Range(0.1f, 1.5f), Tooltip("걷기 속도에만 곱하는 체감 보정. 키 비율 환산만으로는 너무 빨라서 낮춤 (사용자 2026-12-03 \"이속이 너무 빨라졌다\"). 1 이면 환산 값 그대로. 가속 시간과 점프는 안 바뀜")]
		private float walkSpeedTuning = 0.8365f;

		[SerializeField, Range(0.1f, 1.5f), Tooltip("점프 높이에만 곱하는 체감 보정. 사용자 2026-12-07 지적으로 캐릭터 키 1.5 m 만큼만 뛰게 낮춤")]
		private float jumpHeightTuning = 0.52f;

		[SerializeField, Min(1f), Tooltip("걷기 속도를 이 이동 속도 스탯 (알리사 28) 에서 낸 것으로 봄. 스탯이 이보다 높거나 낮으면 같은 비율로 빠르거나 느림")]
		private float baselineMovementStat = 28f;

		[Header("선입력")]
		[SerializeField, Min(0f), Tooltip("발판에서 벗어난 뒤에도 점프를 받는 시간 (초). 0 이면 걸어서 떨어지면 점프 불가")]
		private float coyoteSeconds = 0f;

		[SerializeField, Tooltip("점프 입력을 다음 이동 계산 한 번에만 유효하게 함. 끄면 기존 점프 버퍼 시간 (UnitMovement) 을 씀")]
		private bool latchJumpInput = true;

		[SerializeField, Tooltip("점프 순간 수평 속도를 입력 방향 곱하기 속도로 덮어씀. 입력이 없으면 수평 속도 0")]
		private bool jumpSetsHorizontalVelocity = true;

		[SerializeField, Range(0f, 1f), Tooltip("착지 충격 (카메라 흔들림) 배율. 기준 게임은 착지 충격 없음 (0)")]
		private float landingImpactScale = 0f;

		[Header("달리기 조건")]
		[SerializeField, Range(0f, 1f), Tooltip("이동 입력 크기가 이 값을 넘어야 달리기. 이하면 달리기 해제")]
		private float sprintMinInputMagnitude = 0.5f;

		[SerializeField, Range(0f, 180f), Tooltip("달리기가 유지되는 카메라 전방 반각 (도). 옆이나 뒤로 이동하면 달리기 해제")]
		private float sprintForwardHalfAngleDegrees = 60f;

		/// <summary> 걷기 속도 (m/s). 기준 스탯일 때 </summary>
		public float WalkSpeed => referenceWalkSpeed * bodyHeightRatio * walkSpeedTuning;

		/// <summary> 스탯 기준 걷기 속도에 곱하는 배율. 스탯 환산은 InputContributor.STAT_PER_UNIT_PER_SECOND </summary>
		public float WalkSpeedScale => WalkSpeed / (baselineMovementStat / InputContributor.STAT_PER_UNIT_PER_SECOND);

		public float JumpHeight => referenceJumpHeight * bodyHeightRatio * jumpHeightTuning;

		/// <summary> 점프 속도 (m/s). 높이 h, 최고점까지 시간 t 에서 2h / t </summary>
		public float JumpVelocity => 2f * JumpHeight / referenceJumpApexSeconds;

		/// <summary> 중력 크기 (m/s 제곱). 높이 h, 최고점까지 시간 t 에서 2h / t 제곱 </summary>
		public float Gravity => 2f * JumpHeight / (referenceJumpApexSeconds * referenceJumpApexSeconds);

		/// <summary> 매 호출 때 읽음. 인스펙터 변경이 바로 반영됨 </summary>
		public MoveFeel Resolve() => new(
			WalkSpeedScale,
			referenceSprintMultiplier,
			referenceAccelerationSeconds,
			referenceAirControl,
			JumpVelocity,
			Gravity,
			coyoteSeconds,
			latchJumpInput,
			jumpSetsHorizontalVelocity,
			landingImpactScale,
			sprintMinInputMagnitude,
			Mathf.Cos(sprintForwardHalfAngleDegrees * Mathf.Deg2Rad));
	}
}
