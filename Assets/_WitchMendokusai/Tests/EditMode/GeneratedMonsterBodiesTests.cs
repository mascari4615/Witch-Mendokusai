using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 설정 도구가 만든 지네, 거미, 촉수 몸 프리팹의 배선: 다리 수, 다리 모양이 발에 닿음, 촉수가 목표를 향해 뻗음
	public sealed class GeneratedMonsterBodiesTests
	{
		private const string IMPL = "Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/";
		private const string CENTIPEDE = IMPL + "Centipede/Centipede3D/Centipede3DBody.prefab";
		private const string SPIDER = IMPL + "Spider/Spider3D/Spider3DBody.prefab";
		private const string TENTACLE = IMPL + "Tentacle/Tentacle3D/Tentacle3DBody.prefab";
		private static readonly float TOLERANCE = 0.01f;

		private GameObject instance;

		[TearDown]
		public void TearDown()
		{
			if (instance != null)
				Object.DestroyImmediate(instance);
		}

		private GameObject Spawn(string path)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			Assert.That(prefab, Is.Not.Null, path);
			instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
			return instance;
		}

		private static bool IsFinite(Vector3 value) => float.IsNaN(value.x + value.y + value.z) == false && float.IsInfinity(value.x + value.y + value.z) == false;

		[TestCase(CENTIPEDE, 20)]
		[TestCase(SPIDER, 8)]
		public void Legged_bodies_have_every_leg_wired_and_the_limbs_reach_the_feet(string path, int legCount)
		{
			GameObject body = Spawn(path);
			MonsterLegStepper stepper = body.GetComponent<MonsterLegStepper>();
			LegLimbVisual limbs = body.GetComponent<LegLimbVisual>();
			Assert.That(stepper, Is.Not.Null);
			Assert.That(limbs, Is.Not.Null);
			Assert.That(stepper.LegCount, Is.EqualTo(legCount));

			stepper.Initialize();
			limbs.Place();

			TubeLimb[] tubes = body.GetComponentsInChildren<TubeLimb>(true);
			Assert.That(tubes.Length, Is.GreaterThanOrEqualTo(legCount));
			foreach (TubeLimb tube in tubes)
			{
				tube.Refresh();
				MeshFilter filter = tube.GetComponent<MeshFilter>();
				Assert.That(filter.sharedMesh, Is.Not.Null, tube.name);
				Assert.That(filter.sharedMesh.vertexCount, Is.GreaterThan(0), tube.name);
				foreach (Vector3 vertex in filter.sharedMesh.vertices)
					Assert.That(IsFinite(vertex), Is.True, tube.name);
			}
			foreach (Transform foot in body.GetComponentsInChildren<Transform>())
			{
				if (foot.name.StartsWith("Foot_") == false)
					continue;
				Transform leg = body.transform.Find("Leg_" + foot.name.Substring("Foot_".Length));
				Assert.That(leg, Is.Not.Null, foot.name);
				// 다리 관의 끝 고리 중심 근처에 발이 있어야 함. 끝 마개 때문에 발은 메시 경계 안쪽 가까이
				Bounds bounds = leg.GetComponent<MeshFilter>().sharedMesh.bounds;
				Vector3 localFoot = leg.InverseTransformPoint(foot.position);
				Assert.That(bounds.SqrDistance(localFoot), Is.LessThan(TOLERANCE * TOLERANCE), foot.name);
			}
		}

		// 쉴 자리가 최대 닿는 거리 밖이면 서 있는 발이 늘 끌려 다님 (2026-12-05 지네 다리가 쭉 뻗어 보인 원인)
		[TestCase(CENTIPEDE)]
		[TestCase(SPIDER)]
		public void Resting_feet_are_inside_the_reach_limit_and_stay_put_when_the_body_stands(string path)
		{
			GameObject body = Spawn(path);
			MonsterLegStepper stepper = body.GetComponent<MonsterLegStepper>();
			stepper.Initialize();
			Transform[] feet = System.Array.FindAll(body.GetComponentsInChildren<Transform>(), t => t.name.StartsWith("Foot_"));
			Vector3[] before = System.Array.ConvertAll(feet, t => t.position);

			stepper.Step(0.016f);

			for (int i = 0; i < feet.Length; i++)
				Assert.That(Vector3.Distance(feet[i].position, before[i]), Is.LessThan(TOLERANCE * 0.1f), feet[i].name);
		}

		[Test]
		public void Tentacle_body_has_three_nested_chains_that_stretch_toward_a_target()
		{
			GameObject body = Spawn(TENTACLE);
			MonsterReachChain[] chains = body.GetComponentsInChildren<MonsterReachChain>(true);
			Assert.That(chains.Length, Is.EqualTo(3));
			Assert.That(body.GetComponent<MonsterReachTargeter>(), Is.Not.Null);

			GameObject goal = new GameObject("goal");
			try
			{
				goal.transform.position = body.transform.position + new Vector3(2f, 0.8f, 0.5f);
				foreach (MonsterReachChain chain in chains)
				{
					chain.Initialize();
					Transform tip = chain.transform;
					while (tip.childCount > 0 && tip.GetChild(0).name.Contains("_Joint"))
						tip = tip.GetChild(0);
					float before = Vector3.Distance(tip.position, goal.transform.position);
					chain.ReachTarget = goal.transform;
					chain.Weight = 1f;

					chain.Reach();

					Assert.That(Vector3.Distance(tip.position, goal.transform.position), Is.LessThan(before + TOLERANCE), chain.name);
				}
			}
			finally
			{
				Object.DestroyImmediate(goal);
			}
		}
	}
}
