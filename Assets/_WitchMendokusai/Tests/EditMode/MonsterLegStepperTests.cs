using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 발 디딤 컴포넌트: 몸이 멀어지면 발이 한 걸음 옮겨 쉴 자리 근처에 서고, 짝 다리는 동시에 안 뜸
	public sealed class MonsterLegStepperTests
	{
		private static readonly float STEP_DISTANCE = 0.4f;
		private const float STEP_SECONDS = 0.2f;
		private const float FRAME = 0.02f;

		private GameObject root;
		private MonsterLegStepper stepper;
		private Transform[] feet;

		[SetUp]
		public void SetUp()
		{
			root = new GameObject("Body");
			stepper = root.AddComponent<MonsterLegStepper>();
			feet = new Transform[2];
			SerializedObject serialized = new SerializedObject(stepper);
			SerializedProperty legs = serialized.FindProperty("legs");
			legs.arraySize = 2;
			for (int i = 0; i < 2; i++)
			{
				GameObject foot = new GameObject($"Foot{i}");
				foot.transform.SetParent(root.transform, false);
				feet[i] = foot.transform;
				SerializedProperty leg = legs.GetArrayElementAtIndex(i);
				leg.FindPropertyRelative("hip").objectReferenceValue = root.transform;
				leg.FindPropertyRelative("foot").objectReferenceValue = foot.transform;
				leg.FindPropertyRelative("restLocal").vector3Value = new Vector3(i == 0 ? -1f : 1f, 0f, 0f);
			}
			serialized.FindProperty("stepDistance").floatValue = STEP_DISTANCE;
			serialized.FindProperty("stepSeconds").floatValue = STEP_SECONDS;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(root);

		private void Run(float seconds)
		{
			for (float time = 0f; time < seconds; time += FRAME)
				stepper.Step(FRAME);
		}

		[Test]
		public void Initialize_puts_the_feet_on_their_rest_positions()
		{
			stepper.Initialize();

			Assert.That(feet[0].position.x, Is.EqualTo(-1f).Within(0.0001f));
			Assert.That(feet[1].position.x, Is.EqualTo(1f).Within(0.0001f));
		}

		[Test]
		public void Feet_stay_planted_while_the_body_stays_within_the_step_distance()
		{
			stepper.Initialize();
			Vector3 before = feet[0].position;

			root.transform.position += Vector3.forward * (STEP_DISTANCE * 0.5f);
			Run(1f);

			Assert.That(feet[0].position, Is.EqualTo(before));
		}

		[Test]
		public void A_foot_catches_up_to_the_body_after_it_moves_far()
		{
			stepper.Initialize();

			root.transform.position += Vector3.forward * 2f;
			Run(1f);

			for (int i = 0; i < 2; i++)
				Assert.That(Vector3.Distance(feet[i].position, root.transform.TransformPoint(new Vector3(i == 0 ? -1f : 1f, 0f, 0f))), Is.LessThanOrEqualTo(STEP_DISTANCE + 0.0001f), $"foot {i}");
		}

		[Test]
		public void Partner_legs_never_step_at_the_same_time()
		{
			stepper.Initialize();

			for (int frame = 0; frame < 100; frame++)
			{
				root.transform.position += Vector3.forward * 0.05f;
				stepper.Step(FRAME);
				Assert.That(stepper.IsStepping(0) && stepper.IsStepping(1), Is.False, $"frame {frame}");
			}
		}

		[Test]
		public void A_foot_left_far_behind_steps_even_while_its_partner_is_stepping()
		{
			stepper.Initialize();

			root.transform.position += Vector3.forward * 5f;
			stepper.Step(FRAME);

			Assert.That(stepper.IsStepping(0) && stepper.IsStepping(1), Is.True);
		}

		[Test]
		public void Replant_after_a_teleport_snaps_the_feet_to_the_new_place()
		{
			stepper.Initialize();
			root.transform.position = new Vector3(50f, 0f, 50f);

			stepper.Replant();

			Assert.That(Vector3.Distance(feet[0].position, new Vector3(49f, 0f, 50f)), Is.LessThan(0.0001f));
			Assert.That(stepper.IsStepping(0), Is.False);
		}

		[Test]
		public void Initialize_without_legs_disables_the_stepper_and_throws()
		{
			GameObject lone = new GameObject("Lone");
			MonsterLegStepper loneStepper = lone.AddComponent<MonsterLegStepper>();
			try
			{
				Assert.Throws<System.InvalidOperationException>(() => loneStepper.Initialize());
				Assert.That(loneStepper.enabled, Is.False);
			}
			finally
			{
				Object.DestroyImmediate(lone);
			}
		}
	}
}
