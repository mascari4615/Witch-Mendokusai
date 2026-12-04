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
		public void Wiggle_moves_tail_segments_sideways_but_never_the_head_or_past_the_limit()
		{
			const float WIGGLE = 0.2f;
			SerializedObject serialized = new SerializedObject(body);
			serialized.FindProperty("wiggleMeters").floatValue = WIGGLE;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			body.Initialize();
			Vector3 headBefore = segments[0].position;

			// 한 줄로 편 사슬은 앞뒤 (z) 로 놓여 있어 굼실거림은 좌우 (x) 로만 나옴
			for (float time = 0f; time < 2f; time += 0.1f)
			{
				body.Step(time);
				Assert.That(segments[0].position, Is.EqualTo(headBefore));
				for (int i = 1; i < SEGMENT_COUNT; i++)
					Assert.That(Mathf.Abs(segments[i].position.x), Is.LessThanOrEqualTo(WIGGLE + DISTANCE_TOLERANCE), $"segment {i} time {time}");
			}
		}

		[Test]
		public void Layout_leaves_the_chain_straight_without_wiggle()
		{
			SerializedObject serialized = new SerializedObject(body);
			serialized.FindProperty("wiggleMeters").floatValue = 0.2f;
			serialized.ApplyModifiedPropertiesWithoutUndo();

			body.Initialize();

			for (int i = 1; i < SEGMENT_COUNT; i++)
				Assert.That(segments[i].position.x, Is.EqualTo(0f).Within(DISTANCE_TOLERANCE), $"segment {i}");
		}

		[Test]
		public void Initialize_with_fewer_than_two_segments_disables_the_body_and_throws()
		{
			GameObject lone = new GameObject("LoneChain");
			MonsterChainBody loneBody = lone.AddComponent<MonsterChainBody>();
			try
			{
				Assert.Throws<System.InvalidOperationException>(() => loneBody.Initialize());
				Assert.That(loneBody.enabled, Is.False);
			}
			finally
			{
				Object.DestroyImmediate(lone);
			}
		}

		[Test]
		public void Smaller_segments_sit_closer_to_the_one_ahead()
		{
			// 머리 크기 1, 마지막 마디 0.5: 마지막 간격은 두 마디 크기 평균 (0.75 배)
			segments[SEGMENT_COUNT - 1].localScale = Vector3.one * 0.5f;

			body.Initialize();

			float lastGap = Vector3.Distance(segments[SEGMENT_COUNT - 1].position, segments[SEGMENT_COUNT - 2].position);
			Assert.That(lastGap, Is.EqualTo(SPACING * 0.75f).Within(DISTANCE_TOLERANCE));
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
