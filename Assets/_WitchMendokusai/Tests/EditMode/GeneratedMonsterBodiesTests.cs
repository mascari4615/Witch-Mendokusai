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

			foreach (Transform bar in body.GetComponentsInChildren<Transform>())
			{
				if (bar.name.StartsWith("Upper_") == false && bar.name.StartsWith("Lower_") == false)
					continue;
				Assert.That(IsFinite(bar.position), Is.True, bar.name);
				Assert.That(bar.lossyScale.y, Is.GreaterThan(0f), bar.name);
			}
			foreach (Transform foot in body.GetComponentsInChildren<Transform>())
			{
				if (foot.name.StartsWith("Foot_") == false)
					continue;
				Transform lower = body.transform.Find("Lower_" + foot.name.Substring("Foot_".Length));
				Assert.That(lower, Is.Not.Null, foot.name);
				// 아래 마디 원기둥은 높이 2 라 한쪽 끝점이 위치에서 y 배율만큼 떨어진 곳에 있고, 그 끝이 발이어야 함
				Vector3 lowerEnd = lower.position + lower.up * lower.lossyScale.y;
				Vector3 lowerStart = lower.position - lower.up * lower.lossyScale.y;
				float nearest = Mathf.Min(Vector3.Distance(lowerEnd, foot.position), Vector3.Distance(lowerStart, foot.position));
				Assert.That(nearest, Is.LessThan(TOLERANCE), foot.name);
			}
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
