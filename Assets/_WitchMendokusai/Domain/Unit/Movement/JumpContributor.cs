using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 점프 contributor — 가변 점프 / coyote time / jump buffer / 착지 impact 통합 처리.
	/// GravityContributor 다음 순서로 등록되어, 점프 임펄스 + 추가 air gravity multiplier를 vertical velocity에 적용한다.
	/// </summary>
	public class JumpContributor : IVelocityContributor
	{
		private readonly UnitObject unitObject;
		private readonly float jumpForce;
		private readonly float fallGravityMultiplier;
		private readonly float lowJumpGravityMultiplier;
		private readonly float coyoteTime;
		private readonly float jumpBufferTime;
		private readonly float landingImpactMinFallSpeed;
		private readonly float landingImpactMaxFallSpeed;

		private bool isJumpHeld;
		private float coyoteTimer;
		private float jumpBufferTimer;
		private bool wasGrounded;
		private float lastAirborneFallSpeed;

		// UnitMovement가 매 tick 끝에서 소비하는 일회성 신호
		private bool hasPendingLanded;
		private float pendingLandedImpact;

		// 3D 자유 시점의 이동 조작감. Active 면 점프 속도, 코요테, 입력 래치, 점프 순간 수평 속도, 착지 충격 배율을 Feel 값으로 쓰고
		// 낙하와 가변 점프의 추가 중력 배율은 안 씀 (기준 이동은 상승과 하강 중력이 같고 높이가 고정)
		public MoveFeel Feel { get; set; }
		public bool IsJumping { get; private set; }
		public bool HasPendingLanded => hasPendingLanded;

		public JumpContributor(
			UnitObject unitObject,
			float jumpForce,
			float fallGravityMultiplier,
			float lowJumpGravityMultiplier,
			float coyoteTime,
			float jumpBufferTime,
			float landingImpactMinFallSpeed,
			float landingImpactMaxFallSpeed)
		{
			this.unitObject = unitObject;
			this.jumpForce = jumpForce;
			this.fallGravityMultiplier = fallGravityMultiplier;
			this.lowJumpGravityMultiplier = lowJumpGravityMultiplier;
			this.coyoteTime = coyoteTime;
			this.jumpBufferTime = jumpBufferTime;
			this.landingImpactMinFallSpeed = landingImpactMinFallSpeed;
			this.landingImpactMaxFallSpeed = landingImpactMaxFallSpeed;
		}

		public void Reset(bool isGrounded)
		{
			wasGrounded = isGrounded;
			lastAirborneFallSpeed = 0f;
			coyoteTimer = isGrounded ? (Feel.Active ? Feel.CoyoteSeconds : coyoteTime) : 0f;
			jumpBufferTimer = 0f;
			isJumpHeld = false;
			IsJumping = false;
			hasPendingLanded = false;
		}

		public void RequestJump()
		{
			// RequestJump 시점엔 MotorContext 미상 — buffer만 채우고 실제 점프 가능 여부는 Contribute에서 판정.
			jumpBufferTimer = jumpBufferTime;
			isJumpHeld = true;
		}

		public void ReleaseJump()
		{
			isJumpHeld = false;
		}

		public void CancelInput()
		{
			jumpBufferTimer = 0f;
			isJumpHeld = false;
		}

		public float ConsumeLandedImpact()
		{
			hasPendingLanded = false;
			return pendingLandedImpact;
		}

		public void Contribute(MotorContext context, float deltaTime)
		{
			bool isGrounded = context.GroundState == MotorGroundState.Grounded;
			float verticalVelocity = context.Velocity.y;
			if (context.BlockedByExternal || unitObject.UnitStat[UnitStatType.DEAD] > 0)
				CancelInput();

			float coyoteSeconds = Feel.Active ? Feel.CoyoteSeconds : coyoteTime;
			coyoteTimer = isGrounded ? coyoteSeconds : Mathf.Max(0f, coyoteTimer - deltaTime);
			jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - deltaTime);

			if (isGrounded == false && verticalVelocity < 0f)
				lastAirborneFallSpeed = Mathf.Max(lastAirborneFallSpeed, -verticalVelocity);

			// 진짜 착지 = airborne → grounded 전환 + 떨어지는 중(vy<=0).
			// vy>0인 grounded는 점프 직후 sphere가 아직 ground에 가까운 잔존 contact일 뿐, 착지 아님.
			if (isGrounded && wasGrounded == false && verticalVelocity <= 0f)
			{
				pendingLandedImpact = Mathf.InverseLerp(landingImpactMinFallSpeed, landingImpactMaxFallSpeed, lastAirborneFallSpeed);
				if (Feel.Active)
					pendingLandedImpact *= Feel.LandingImpactScale;
				hasPendingLanded = true;
				lastAirborneFallSpeed = 0f;
				IsJumping = false;
			}

			bool jumpExecutedThisTick = false;
			// 접지 중이면 코요테 시간이 0 이어도 점프 가능. 코요테 시간은 접지를 벗어난 뒤의 유예
			if (CanUseJumpState(context) && jumpBufferTimer > 0f && (isGrounded || coyoteTimer > 0f))
			{
				jumpBufferTimer = 0f;
				coyoteTimer = 0f;
				verticalVelocity = Feel.Active ? Feel.JumpVelocity : jumpForce;
				// 기준 이동은 점프 순간 수평 속도를 입력 방향 곱하기 속도로 덮어씀 (입력 없으면 0)
				if (Feel.Active && Feel.JumpSetsHorizontalVelocity)
				{
					context.Velocity.x = context.IntendedHorizontalVelocity.x;
					context.Velocity.z = context.IntendedHorizontalVelocity.z;
				}
				isGrounded = false;
				IsJumping = true;
				jumpExecutedThisTick = true;
			}

			if (isGrounded == false && jumpExecutedThisTick == false && Feel.Active == false)
			{
				// GravityContributor가 이미 base g를 누적함. 여기서는 추가 multiplier만 적용.
				float multiplier = 1f;
				if (verticalVelocity < 0f)
					multiplier = fallGravityMultiplier;
				else if (verticalVelocity > 0f && isJumpHeld == false)
					multiplier = lowJumpGravityMultiplier;

				if (multiplier > 1f)
					verticalVelocity += Physics.gravity.y * (multiplier - 1f) * deltaTime;
			}

			// 입력 래치: 이번 이동 계산에서 못 쓴 점프 입력은 버림 (착지 전에 미리 누른 점프를 기억 안 함)
			if (Feel.Active && Feel.LatchJumpInput)
				jumpBufferTimer = 0f;

			context.Velocity.y = verticalVelocity;
			wasGrounded = isGrounded;
		}

		private bool CanUseJumpState(MotorContext context)
		{
			if (unitObject.UnitStat[UnitStatType.DEAD] > 0)
				return false;
			if (context.IsExternallyDriven)
				return false;
			return true;
		}
	}
}
