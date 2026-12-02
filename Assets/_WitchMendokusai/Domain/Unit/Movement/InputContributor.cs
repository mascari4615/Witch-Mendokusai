using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 입력 → horizontal velocity 변환 contributor.
	/// 매 tick context.Velocity의 horizontal 성분을 *덮어쓴다* (이전 tick 입력은 버린다).
	/// vertical 성분은 GravityContributor / JumpContributor 담당.
	/// </summary>
	public class InputContributor : IVelocityContributor
	{
		private readonly UnitObject unitObject;
		private readonly float sprintSpeedMultiplier;
		private readonly GroundMovementTuning tuning;
		// 공격 상태가 잠깐 거는 최소 이동 속도 (초당 월드 단위). 스탯은 안 바꿈. 0 이면 없음
		public float MinimumHorizontalSpeed { get; set; }
		// 시점이 정하는 입력 이동 배율 (자유 시점 보정). 스탯은 안 바꾸고 이동 계산 (GetHorizontalSpeed) 에만 곱함. 1 이면 없음
		public float InputSpeedScale { get; set; } = 1f;
		// 3D 자유 시점의 이동 조작감 (달리기 배율, 가속 시간, 공중 제어). Active 거짓이면 기존 값 (생성자 달리기 배율, GroundMovementTuning) 을 씀
		public MoveFeel Feel { get; set; }

		public InputContributor(UnitObject unitObject, float sprintSpeedMultiplier, GroundMovementTuning tuning = null)
		{
			this.unitObject = unitObject;
			this.sprintSpeedMultiplier = sprintSpeedMultiplier;
			this.tuning = tuning;
		}

		public void Contribute(MotorContext context, float deltaTime)
		{
			context.IntendedHorizontalVelocity = Vector3.zero;
			if (context.BlockedByExternal || unitObject.UnitStat[UnitStatType.DEAD] > 0)
			{
				context.Velocity.x = 0f;
				context.Velocity.z = 0f;
				return;
			}

			// ExternalImpulse(dash/knockback)가 이미 horizontal을 채웠으면 input 기여 보류.
			if (context.IsExternallyDriven)
				return;

			float horizontalSpeed = GetHorizontalSpeed();
			Vector3 direction = context.MoveDirection;
			// 달리는 중에는 입력 크기가 작아도 최대 속도 (기준 이동). 스틱 약한 기울기로 달리기가 느려지지 않음
			if (Feel.Active && direction.sqrMagnitude > 0f && unitObject.UnitStat[UnitStatType.IS_SPRINTING] > 0)
				direction.Normalize();

			Vector3 targetVelocity = new(direction.x * horizontalSpeed, 0f, direction.z * horizontalSpeed);
			context.IntendedHorizontalVelocity = targetVelocity;
			if (Feel.Active)
			{
				Vector3 currentVelocity = new(context.Velocity.x, 0f, context.Velocity.z);
				targetVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, GetFeelAcceleration(context, horizontalSpeed) * deltaTime);
			}
			else if (tuning != null && tuning.Enabled)
			{
				Vector3 currentVelocity = new(context.Velocity.x, 0f, context.Velocity.z);
				float acceleration = context.GroundState == MotorGroundState.Grounded
					? (direction.sqrMagnitude > 0f ? tuning.Acceleration : tuning.Deceleration)
					: tuning.AirAcceleration;
				targetVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, acceleration * deltaTime);
			}
			context.Velocity.x = targetVelocity.x;
			context.Velocity.z = targetVelocity.z;
		}

		// 가속도 (m/s 제곱) 는 지금 속도를 가속 시간으로 나눈 값. 가속과 감속에 같은 값, 공중은 공중 제어 비율. 속도가 커지면 (달리기) 같은 비율로 커져 가속 시간이 일정
		// 속도가 0 이하 (이동 불가 상태) 이면 즉시 멈춤
		private float GetFeelAcceleration(MotorContext context, float horizontalSpeed)
		{
			if (horizontalSpeed <= 0f)
				return Mathf.Infinity;

			float acceleration = horizontalSpeed / Feel.AccelerationSeconds;
			if (context.GroundState != MotorGroundState.Grounded)
				acceleration *= Feel.AirControl;
			return acceleration;
		}

		/// <summary>
		/// 이동 속도 스탯 → 초당 월드 단위 환산. 스탯 30 = 초당 3.
		///
		/// ★ 밖으로 낸 이유: 「초당 몇 칸」으로 설계된 값(개척의 영웅 속도 등)을 스탯으로 바꿔 넣어야
		///   하는 곳이 있는데, 그쪽이 10 을 따로 적으면 여기를 고치는 순간 두 곳이 조용히 갈라진다.
		/// </summary>
		public const float STAT_PER_UNIT_PER_SECOND = 10f;

		/// <summary> 스탯 기준 걷기 속도 (초당 월드 단위). 이동 강화와 둔화 반영, 달리기, 웅크리기, 최소 속도 제외. 끌어당김 세기 기준 </summary>
		public static float GetBaseSpeed(UnitObject unit) => (unit.UnitStat[UnitStatType.MOVEMENT_SPEED] + unit.UnitStat[UnitStatType.MOVEMENT_SPEED_BONUS]) / STAT_PER_UNIT_PER_SECOND * unit.SlowMultiplier;

		/// <summary> 걷기 속도. 웅크리기 반영, 달리기, 최소 속도, 시점 배율 제외. 끌어당김 세기 기준이라 시점 배율은 안 곱함 </summary>
		public float GetWalkSpeed()
		{
			float moveSpeed = GetBaseSpeed(unitObject);
			if (tuning != null && tuning.Enabled && unitObject.UnitStat[UnitStatType.IS_CROUCHING] > 0)
				return moveSpeed * tuning.CrouchSpeedMultiplier;
			return moveSpeed;
		}

		private float GetHorizontalSpeed()
		{
			float moveSpeed = GetBaseSpeed(unitObject) * InputSpeedScale;
			if (MinimumHorizontalSpeed > 0f)
				moveSpeed = Mathf.Max(moveSpeed, MinimumHorizontalSpeed);
			if (tuning != null && tuning.Enabled && unitObject.UnitStat[UnitStatType.IS_CROUCHING] > 0)
				return moveSpeed * tuning.CrouchSpeedMultiplier;
			if (unitObject.UnitStat[UnitStatType.IS_SPRINTING] > 0)
				moveSpeed *= Feel.Active ? Feel.SprintMultiplier : sprintSpeedMultiplier;

			return moveSpeed;
		}
	}
}
