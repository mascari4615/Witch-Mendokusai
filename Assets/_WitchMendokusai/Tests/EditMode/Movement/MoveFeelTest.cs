using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 3D 자유 시점 이동 조작감 (MoveFeelProfile 환산, InputContributor 가속, JumpContributor 와 GravityContributor 선입력과 점프)
	public sealed class MoveFeelTest
	{
		private sealed class FeelTestUnit : UnitObject { }

		private const int BASELINE_STAT = 28;
		private const float STEP = 0.02f;
		private const float EPSILON = 0.001f;
		// 기준 값과 키 비율과 걷기 체감 보정 (프로필 기본값과 같은 근거). 환산 결과 걷기 7 곱하기 0.564 곱하기 1.142 (4.5 m/s 유지), 점프 3.75 곱하기 0.564
		private static readonly float EXPECTED_WALK_SPEED = 4.5086f;
		private static readonly float EXPECTED_JUMP_HEIGHT = 2.115f;
		private static readonly float EXPECTED_SPRINT_MULTIPLIER = 1.45f;
		private const float ACCELERATION_SECONDS = 0.0875f;
		private const float AIR_CONTROL = 0.25f;

		private GameObject unitGameObject;
		private FeelTestUnit unit;
		private MoveFeel feel;

		[SetUp]
		public void SetUp()
		{
			unitGameObject = new GameObject("MoveFeelTest");
			unit = unitGameObject.AddComponent<FeelTestUnit>();
			unit.UnitStat[UnitStatType.MOVEMENT_SPEED] = BASELINE_STAT;
			feel = new MoveFeelProfile().Resolve();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(unitGameObject);

		private InputContributor MakeInput()
			=> new(unit, 2f) { Feel = feel, InputSpeedScale = feel.WalkSpeedScale };

		private static MotorContext GroundedForward()
			=> new() { GroundState = MotorGroundState.Grounded, MoveDirection = Vector3.forward };

		private JumpContributor MakeJump(bool startGrounded)
		{
			JumpContributor jump = new(unit, 5.6f, 2.2f, 3.1f, 0.1f, 0.12f, 1.2f, 8f) { Feel = feel };
			jump.Reset(startGrounded);
			return jump;
		}

		[Test]
		public void Profile_converts_reference_walk_speed_by_body_height_ratio()
		{
			MoveFeelProfile profile = new();
			Assert.That(profile.WalkSpeed, Is.EqualTo(EXPECTED_WALK_SPEED).Within(EPSILON));
			Assert.That(profile.JumpHeight, Is.EqualTo(EXPECTED_JUMP_HEIGHT).Within(EPSILON));
		}

		[Test]
		public void Baseline_stat_walks_at_converted_speed()
		{
			InputContributor input = MakeInput();
			MotorContext context = GroundedForward();
			for (int i = 0; i < 20; i++)
				input.Contribute(context, STEP);
			Assert.That(context.Velocity.z, Is.EqualTo(EXPECTED_WALK_SPEED).Within(EPSILON));
		}

		[Test]
		public void Speed_stat_keeps_scaling_walk_speed()
		{
			unit.UnitStat[UnitStatType.MOVEMENT_SPEED] = BASELINE_STAT * 2;
			InputContributor input = MakeInput();
			MotorContext context = GroundedForward();
			for (int i = 0; i < 20; i++)
				input.Contribute(context, STEP);
			Assert.That(context.Velocity.z, Is.EqualTo(EXPECTED_WALK_SPEED * 2f).Within(EPSILON));
		}

		[Test]
		public void Sprint_uses_reference_multiplier_not_constructor_multiplier()
		{
			unit.UnitStat[UnitStatType.IS_SPRINTING] = 1;
			InputContributor input = MakeInput();
			MotorContext context = GroundedForward();
			for (int i = 0; i < 20; i++)
				input.Contribute(context, STEP);
			Assert.That(context.Velocity.z, Is.EqualTo(EXPECTED_WALK_SPEED * EXPECTED_SPRINT_MULTIPLIER).Within(EPSILON));
		}

		[Test]
		public void Ground_acceleration_takes_the_configured_time()
		{
			InputContributor input = MakeInput();
			MotorContext context = GroundedForward();
			float perTick = EXPECTED_WALK_SPEED / ACCELERATION_SECONDS * STEP;
			input.Contribute(context, STEP);
			Assert.That(context.Velocity.z, Is.EqualTo(perTick).Within(EPSILON));
			for (int i = 0; i < 4; i++)
				input.Contribute(context, STEP);
			Assert.That(context.Velocity.z, Is.EqualTo(EXPECTED_WALK_SPEED).Within(EPSILON), "0.1 초 (5틱) 안에 최고 속도");
		}

		[Test]
		public void Deceleration_uses_the_same_time_as_acceleration()
		{
			InputContributor input = MakeInput();
			MotorContext context = GroundedForward();
			for (int i = 0; i < 20; i++)
				input.Contribute(context, STEP);
			context.MoveDirection = Vector3.zero;
			input.Contribute(context, STEP);
			float perTick = EXPECTED_WALK_SPEED / ACCELERATION_SECONDS * STEP;
			Assert.That(context.Velocity.z, Is.EqualTo(EXPECTED_WALK_SPEED - perTick).Within(EPSILON));
		}

		[Test]
		public void Air_acceleration_is_air_control_fraction_of_ground()
		{
			InputContributor input = MakeInput();
			MotorContext context = new() { GroundState = MotorGroundState.Airborne, MoveDirection = Vector3.forward };
			input.Contribute(context, STEP);
			float perTick = EXPECTED_WALK_SPEED / ACCELERATION_SECONDS * STEP * AIR_CONTROL;
			Assert.That(context.Velocity.z, Is.EqualTo(perTick).Within(EPSILON));
		}

		[Test]
		public void Input_contributor_publishes_intended_velocity_for_jump()
		{
			InputContributor input = MakeInput();
			MotorContext context = GroundedForward();
			input.Contribute(context, STEP);
			Assert.That(context.IntendedHorizontalVelocity.z, Is.EqualTo(EXPECTED_WALK_SPEED).Within(EPSILON));
		}

		[Test]
		public void Inactive_feel_keeps_legacy_instant_speed()
		{
			feel = MoveFeel.None;
			InputContributor input = new(unit, 2f);
			MotorContext context = GroundedForward();
			input.Contribute(context, STEP);
			Assert.That(context.Velocity.z, Is.EqualTo(InputContributor.GetBaseSpeed(unit)).Within(EPSILON));
		}

		[Test]
		public void Sprint_is_denied_sideways_backward_and_weak_input()
		{
			Assert.That(feel.AllowsSprint(new Vector2(1f, 0f)), Is.False);
			Assert.That(feel.AllowsSprint(new Vector2(0f, -1f)), Is.False);
			Assert.That(feel.AllowsSprint(new Vector2(0f, 0.4f)), Is.False);
			Assert.That(feel.AllowsSprint(new Vector2(0.7f, 0.7f)), Is.True);
			Assert.That(feel.AllowsSprint(new Vector2(0.9f, 0.4f)), Is.False, "전방 60도 밖");
		}

		[Test]
		public void Sprint_rule_is_open_when_feel_inactive()
			=> Assert.That(MoveFeel.None.AllowsSprint(new Vector2(0f, -1f)), Is.True);

		[Test]
		public void Gravity_uses_feel_value_when_active()
		{
			GravityContributor gravity = new() { Feel = feel };
			MotorContext context = new() { GroundState = MotorGroundState.Airborne };
			gravity.Contribute(context, STEP);
			Assert.That(context.Velocity.y, Is.EqualTo(-new MoveFeelProfile().Gravity * STEP).Within(EPSILON));
		}

		[Test]
		public void Jump_peak_height_matches_converted_reference_height()
		{
			MoveFeelProfile profile = new();
			float peak = profile.JumpVelocity * profile.JumpVelocity / (2f * profile.Gravity);
			Assert.That(peak, Is.EqualTo(profile.JumpHeight).Within(EPSILON));
		}

		[Test]
		public void Jump_from_ground_uses_feel_velocity_and_overwrites_horizontal()
		{
			JumpContributor jump = MakeJump(startGrounded: true);
			MotorContext context = new() { GroundState = MotorGroundState.Grounded };
			context.Velocity = new Vector3(0f, 0f, 3f);
			context.IntendedHorizontalVelocity = new Vector3(0f, 0f, EXPECTED_WALK_SPEED);
			jump.RequestJump();
			jump.Contribute(context, STEP);
			Assert.That(context.Velocity.y, Is.EqualTo(new MoveFeelProfile().JumpVelocity).Within(EPSILON));
			Assert.That(context.Velocity.z, Is.EqualTo(EXPECTED_WALK_SPEED).Within(EPSILON));
		}

		[Test]
		public void Jump_without_input_zeroes_horizontal_velocity()
		{
			JumpContributor jump = MakeJump(startGrounded: true);
			MotorContext context = new() { GroundState = MotorGroundState.Grounded };
			context.Velocity = new Vector3(0f, 0f, 3f);
			jump.RequestJump();
			jump.Contribute(context, STEP);
			Assert.That(context.Velocity.z, Is.EqualTo(0f).Within(EPSILON));
		}

		[Test]
		public void Walking_off_a_ledge_gives_no_coyote_jump()
		{
			JumpContributor jump = MakeJump(startGrounded: true);
			jump.Contribute(new MotorContext { GroundState = MotorGroundState.Grounded }, STEP);
			jump.Contribute(new MotorContext { GroundState = MotorGroundState.Airborne, Velocity = new Vector3(0f, -0.5f, 0f) }, STEP);
			jump.RequestJump();
			MotorContext lateContext = new() { GroundState = MotorGroundState.Airborne, Velocity = new Vector3(0f, -0.5f, 0f) };
			jump.Contribute(lateContext, STEP);
			Assert.That(lateContext.Velocity.y, Is.LessThanOrEqualTo(0f));
		}

		[Test]
		public void Jump_pressed_in_the_air_is_not_remembered_for_landing()
		{
			JumpContributor jump = MakeJump(startGrounded: false);
			jump.RequestJump();
			jump.Contribute(new MotorContext { GroundState = MotorGroundState.Airborne, Velocity = new Vector3(0f, -2f, 0f) }, STEP);
			MotorContext landing = new() { GroundState = MotorGroundState.Grounded, Velocity = new Vector3(0f, -2f, 0f) };
			jump.Contribute(landing, STEP);
			Assert.That(landing.Velocity.y, Is.LessThanOrEqualTo(0f), "래치: 착지 전에 누른 점프는 기억 안 함");
		}

		[Test]
		public void Landing_impact_is_scaled_to_zero_by_default()
		{
			JumpContributor jump = MakeJump(startGrounded: false);
			jump.Contribute(new MotorContext { GroundState = MotorGroundState.Airborne, Velocity = new Vector3(0f, -10f, 0f) }, STEP);
			jump.Contribute(new MotorContext { GroundState = MotorGroundState.Grounded, Velocity = new Vector3(0f, -10f, 0f) }, STEP);
			Assert.That(jump.HasPendingLanded, Is.True);
			Assert.That(jump.ConsumeLandedImpact(), Is.EqualTo(0f).Within(EPSILON));
		}

		[Test]
		public void Fall_gravity_multiplier_is_ignored_when_feel_active()
		{
			JumpContributor jump = MakeJump(startGrounded: false);
			MotorContext context = new() { GroundState = MotorGroundState.Airborne, Velocity = new Vector3(0f, -3f, 0f) };
			jump.Contribute(context, STEP);
			Assert.That(context.Velocity.y, Is.EqualTo(-3f).Within(EPSILON), "추가 낙하 중력 없음. 중력은 GravityContributor 한 곳");
		}
	}
}
