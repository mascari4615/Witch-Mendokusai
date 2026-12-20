using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 풀에서 다시 쓰는 채집 노드의 죽음이 놓은 횟수만큼 겹쳐 세이지 않는지, 떨어진 노드를 알아보는지
	public sealed class ResourceNodeWatchTest
	{
		private GameObject node;
		private UnitHealth health;

		[SetUp]
		public void SetUp()
		{
			node = new GameObject("[Test] Node");
			node.SetActive(false);
			health = node.AddComponent<UnitHealth>();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(node);

		private void Die() => typeof(UnitHealth).GetMethod("Die", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(health, null);

		[Test]
		public void ReusedNodeReportsEachDeathOnce()
		{
			int deaths = 0;
			for (int life = 1; life <= 5; life++)
			{
				_ = new ResourceNodeWatch(health, _ => deaths++);
				Die();
				Assert.That(deaths, Is.EqualTo(life));
			}
		}

		[Test]
		public void ReleasedWatchStaysSilent()
		{
			int deaths = 0;
			ResourceNodeWatch watch = new(health, _ => deaths++);
			watch.Release();
			watch.Release();
			Die();
			Assert.That(deaths, Is.Zero);
		}

		[Test]
		public void FallIsMeasuredFromSpawnHeight()
		{
			node.transform.position = new Vector3(0f, 12f, 0f);
			ResourceNodeWatch watch = new(health, _ => { });
			Assert.That(watch.HasFallen(30f), Is.False);
			node.transform.position = new Vector3(0f, -17f, 0f);
			Assert.That(watch.HasFallen(30f), Is.False);
			node.transform.position = new Vector3(0f, -19f, 0f);
			Assert.That(watch.HasFallen(30f), Is.True);
		}
	}
}
