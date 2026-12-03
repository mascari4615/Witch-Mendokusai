using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace WitchMendokusai.Tests
{
	// 마디 사슬 몸 컴포넌트: 켜질 때 머리 뒤로 펴지고, 머리를 옮기면 꼬리가 거리를 지키며 따라옴
	public sealed class MonsterChainBodyTests
	{
		private const int SEGMENT_COUNT = 6;
		private const float SPACING = 0.5f;
		private static readonly float DISTANCE_TOLERANCE = 0.0001f;

		private GameObject root;
		private MonsterChainBody body;
		private Transform[] segments;

		[SetUp]
		public void SetUp()
		{
			root = new GameObject("ChainRoot");
			segments = new Transform[SEGMENT_COUNT];
			for (int i = 0; i < SEGMENT_COUNT; i++)
			{
				GameObject segment = new GameObject($"Segment{i}");
				segment.transform.SetParent(root.transform, false);
				segments[i] = segment.transform;
			}
			body = root.AddComponent<MonsterChainBody>();
			SerializedObject serialized = new SerializedObject(body);
			SerializedProperty list = serialized.FindProperty("segments");
			list.arraySize = SEGMENT_COUNT;
			for (int i = 0; i < SEGMENT_COUNT; i++)
				list.GetArrayElementAtIndex(i).objectReferenceValue = segments[i];
			serialized.FindProperty("spacing").floatValue = SPACING;
			serialized.FindProperty("wiggleMeters").floatValue = 0f;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(root);

		[Test]
		public void Enabling_lays_the_chain_behind_the_head()
		{
			body.Initialize();

			for (int i = 1; i < SEGMENT_COUNT; i++)
				Assert.That(Vector3.Distance(segments[i].position, segments[i - 1].position), Is.EqualTo(SPACING).Within(DISTANCE_TOLERANCE));
			Assert.That(segments[SEGMENT_COUNT - 1].position.z, Is.LessThan(segments[0].position.z));
		}

		[Test]
		public void Moving_the_head_makes_the_tail_follow_at_spacing()
		{
			body.Initialize();
			Vector3 tailBefore = segments[SEGMENT_COUNT - 1].position;

			segments[0].position += new Vector3(2f, 0f, 3f);
			body.Step(0f);

			Assert.That(segments[SEGMENT_COUNT - 1].position, Is.Not.EqualTo(tailBefore).Using(Vector3EqualityComparer.Instance));
			for (int i = 1; i < SEGMENT_COUNT; i++)
				Assert.That(Vector3.Distance(segments[i].position, segments[i - 1].position), Is.EqualTo(SPACING).Within(DISTANCE_TOLERANCE));
		}

		[Test]
		public void Layout_after_a_teleport_does_not_drag_the_tail_from_the_old_place()
		{
			body.Initialize();
			segments[0].position = new Vector3(100f, 0f, 100f);

			body.Layout();

			Assert.That(Vector3.Distance(segments[SEGMENT_COUNT - 1].position, segments[0].position), Is.EqualTo(SPACING * (SEGMENT_COUNT - 1)).Within(DISTANCE_TOLERANCE));
		}
	}
}
