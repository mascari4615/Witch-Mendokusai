using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 뼈 사슬 스프링: 몸이 움직이면 끝이 늦게 따라오다 제자리로 돌아오고, 뼈 길이는 늘 같음
	public sealed class BoneSpringChainTests
	{
		private const int BONE_COUNT = 4;
		private static readonly float BONE_LENGTH = 0.5f;
		private static readonly float FRAME = 0.016f;
		private static readonly float TOLERANCE = 0.001f;

		private GameObject root;
		private BoneSpringChain chain;
		private Transform[] bones;

		[SetUp]
		public void SetUp()
		{
			root = new GameObject("Body");
			bones = new Transform[BONE_COUNT];
			Transform parent = root.transform;
			for (int i = 0; i < BONE_COUNT; i++)
			{
				GameObject bone = new GameObject($"Bone{i}");
				bone.transform.SetParent(parent, false);
				bone.transform.localPosition = i == 0 ? Vector3.zero : Vector3.up * BONE_LENGTH;
				bones[i] = bone.transform;
				parent = bone.transform;
			}
			chain = root.AddComponent<BoneSpringChain>();
			SerializedObject serialized = new SerializedObject(chain);
			SerializedProperty list = serialized.FindProperty("bones");
			list.arraySize = BONE_COUNT;
			for (int i = 0; i < BONE_COUNT; i++)
				list.GetArrayElementAtIndex(i).objectReferenceValue = bones[i];
			serialized.FindProperty("gravity").vector3Value = Vector3.zero;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(root);

		private void Run(float seconds)
		{
			for (float time = 0f; time < seconds; time += FRAME)
				chain.Step(FRAME);
		}

		[Test]
		public void Without_motion_the_chain_stays_in_its_rest_pose()
		{
			chain.Initialize();
			Vector3 tipBefore = bones[BONE_COUNT - 1].position;

			Run(1f);

			Assert.That(Vector3.Distance(bones[BONE_COUNT - 1].position, tipBefore), Is.LessThan(TOLERANCE));
		}

		[Test]
		public void The_tip_lags_behind_a_sudden_move_then_returns_to_rest()
		{
			chain.Initialize();
			Transform tip = bones[BONE_COUNT - 1];

			root.transform.position += Vector3.right * 1f;
			chain.Step(FRAME);
			// 몸이 오른쪽으로 1m 갔지만 끝은 아직 덜 따라옴
			float restX = root.transform.position.x;
			Assert.That(tip.position.x, Is.LessThan(restX - 0.1f));

			Run(4f);
			Assert.That(Vector3.Distance(tip.position, root.transform.position + Vector3.up * (BONE_LENGTH * (BONE_COUNT - 1))), Is.LessThan(0.02f));
		}

		[Test]
		public void Bone_lengths_stay_constant_while_swinging()
		{
			chain.Initialize();

			for (int frame = 0; frame < 120; frame++)
			{
				root.transform.position += Vector3.right * Mathf.Sin(frame * 0.2f) * 0.2f;
				chain.Step(FRAME);
				for (int i = 1; i < BONE_COUNT; i++)
					Assert.That(Vector3.Distance(bones[i].position, bones[i - 1].position), Is.EqualTo(BONE_LENGTH).Within(TOLERANCE), $"bone {i} frame {frame}");
			}
		}

		[Test]
		public void Snap_after_a_teleport_does_not_whip_the_chain()
		{
			chain.Initialize();
			root.transform.position = new Vector3(100f, 0f, 0f);

			chain.Snap();
			chain.Step(FRAME);

			Vector3 expected = root.transform.position + Vector3.up * (BONE_LENGTH * (BONE_COUNT - 1));
			Assert.That(Vector3.Distance(bones[BONE_COUNT - 1].position, expected), Is.LessThan(TOLERANCE));
		}

		[Test]
		public void Initialize_with_fewer_than_two_bones_disables_the_chain_and_throws()
		{
			GameObject lone = new GameObject("Lone");
			BoneSpringChain loneChain = lone.AddComponent<BoneSpringChain>();
			try
			{
				Assert.Throws<System.InvalidOperationException>(() => loneChain.Initialize());
				Assert.That(loneChain.enabled, Is.False);
			}
			finally
			{
				Object.DestroyImmediate(lone);
			}
		}
	}
}
