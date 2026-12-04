using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 촉수 뻗기 컴포넌트: 끝이 목표에 닿고, 마디 길이와 뿌리는 그대로, 가중치 0 이면 그대로
	public sealed class MonsterReachChainTests
	{
		private const int JOINT_COUNT = 4;
		private static readonly float SEGMENT = 0.5f;
		private static readonly float TOLERANCE = 0.002f;

		private GameObject root;
		private GameObject targetObject;
		private MonsterReachChain chain;
		private Transform[] joints;

		[SetUp]
		public void SetUp()
		{
			root = new GameObject("Tentacle");
			joints = new Transform[JOINT_COUNT];
			Transform parent = root.transform;
			for (int i = 0; i < JOINT_COUNT; i++)
			{
				GameObject joint = new GameObject($"Joint{i}");
				joint.transform.SetParent(parent, false);
				joint.transform.localPosition = i == 0 ? Vector3.zero : Vector3.up * SEGMENT;
				joints[i] = joint.transform;
				parent = joint.transform;
			}
			targetObject = new GameObject("Target");
			chain = root.AddComponent<MonsterReachChain>();
			SerializedObject serialized = new SerializedObject(chain);
			SerializedProperty list = serialized.FindProperty("joints");
			list.arraySize = JOINT_COUNT;
			for (int i = 0; i < JOINT_COUNT; i++)
				list.GetArrayElementAtIndex(i).objectReferenceValue = joints[i];
			serialized.FindProperty("reachTarget").objectReferenceValue = targetObject.transform;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			chain.Initialize();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(root);
			Object.DestroyImmediate(targetObject);
		}

		[Test]
		public void The_tip_reaches_the_target()
		{
			targetObject.transform.position = new Vector3(0.8f, 0.6f, 0.2f);

			chain.Reach();

			Assert.That(Vector3.Distance(joints[JOINT_COUNT - 1].position, targetObject.transform.position), Is.LessThan(TOLERANCE));
		}

		[Test]
		public void The_root_stays_and_segment_lengths_are_kept()
		{
			targetObject.transform.position = new Vector3(-0.6f, 0.4f, 0.7f);

			chain.Reach();

			Assert.That(joints[0].position, Is.EqualTo(Vector3.zero));
			for (int i = 1; i < JOINT_COUNT; i++)
				Assert.That(Vector3.Distance(joints[i].position, joints[i - 1].position), Is.EqualTo(SEGMENT).Within(TOLERANCE), $"segment {i}");
		}

		[Test]
		public void An_unreachable_target_points_the_chain_straight_at_it()
		{
			targetObject.transform.position = new Vector3(0f, 0f, 20f);

			chain.Reach();

			Vector3 expected = new Vector3(0f, 0f, SEGMENT * (JOINT_COUNT - 1));
			Assert.That(Vector3.Distance(joints[JOINT_COUNT - 1].position, expected), Is.LessThan(TOLERANCE));
		}

		[Test]
		public void Zero_weight_leaves_the_pose_alone()
		{
			Vector3 tipBefore = joints[JOINT_COUNT - 1].position;
			chain.Weight = 0f;
			targetObject.transform.position = new Vector3(1f, 0f, 0f);

			chain.Reach();

			Assert.That(joints[JOINT_COUNT - 1].position, Is.EqualTo(tipBefore));
		}

		[Test]
		public void Half_weight_moves_the_tip_partway_to_the_target()
		{
			Vector3 tipBefore = joints[JOINT_COUNT - 1].position;
			Vector3 target = new Vector3(1f, 0.5f, 0f);
			chain.Weight = 0.5f;
			targetObject.transform.position = target;

			chain.Reach();

			Vector3 expected = Vector3.Lerp(tipBefore, target, 0.5f);
			Assert.That(Vector3.Distance(joints[JOINT_COUNT - 1].position, expected), Is.LessThan(TOLERANCE));
		}

		[Test]
		public void Initialize_with_fewer_than_two_joints_disables_the_chain_and_throws()
		{
			GameObject lone = new GameObject("Lone");
			MonsterReachChain loneChain = lone.AddComponent<MonsterReachChain>();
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
