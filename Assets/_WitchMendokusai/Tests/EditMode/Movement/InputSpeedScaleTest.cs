using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 시점 배율 (InputContributor.InputSpeedScale) 이 이동 계산에만 곱해지고 끌어당김 기준 걷기 속도에는 안 곱해지는지
	public sealed class InputSpeedScaleTest
	{
		private sealed class ScaleTestUnit : UnitObject { }

		private static readonly int MOVEMENT_SPEED_STAT = 30;
		private static readonly float SPRINT_MULTIPLIER = 2f;
		private static readonly float SCALE = 1.5f;
		private const float STEP = 0.02f;
		private const float EPSILON = 0.001f;

		private GameObject unitGameObject;
		private ScaleTestUnit unit;

		[SetUp]
		public void SetUp()
		{
			unitGameObject = new GameObject("InputSpeedScaleTest");
			unit = unitGameObject.AddComponent<ScaleTestUnit>();
			unit.UnitStat[UnitStatType.MOVEMENT_SPEED] = MOVEMENT_SPEED_STAT;
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(unitGameObject);

		private float ContributeForward(InputContributor input)
		{
			MotorContext context = new() { MoveDirection = Vector3.forward };
			input.Contribute(context, STEP);
			return context.Velocity.z;
		}

		[Test]
		public void Default_scale_keeps_stat_speed()
		{
			InputContributor input = new(unit, SPRINT_MULTIPLIER);
			Assert.That(ContributeForward(input), Is.EqualTo(InputContributor.GetBaseSpeed(unit)).Within(EPSILON));
		}

		[Test]
		public void Scale_multiplies_horizontal_velocity()
		{
			InputContributor input = new(unit, SPRINT_MULTIPLIER) { InputSpeedScale = SCALE };
			Assert.That(ContributeForward(input), Is.EqualTo(InputContributor.GetBaseSpeed(unit) * SCALE).Within(EPSILON));
		}

		[Test]
		public void Scale_also_multiplies_sprint_velocity()
		{
			unit.UnitStat[UnitStatType.IS_SPRINTING] = 1;
			InputContributor input = new(unit, SPRINT_MULTIPLIER) { InputSpeedScale = SCALE };
			Assert.That(ContributeForward(input), Is.EqualTo(InputContributor.GetBaseSpeed(unit) * SCALE * SPRINT_MULTIPLIER).Within(EPSILON));
		}

		[Test]
		public void Walk_speed_for_pull_strength_ignores_scale()
		{
			InputContributor input = new(unit, SPRINT_MULTIPLIER) { InputSpeedScale = SCALE };
			Assert.That(input.GetWalkSpeed(), Is.EqualTo(InputContributor.GetBaseSpeed(unit)).Within(EPSILON));
		}
	}
}
