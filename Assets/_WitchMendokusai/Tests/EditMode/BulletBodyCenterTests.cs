using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 탄이 땅에 막혔는지는 탄 중심으로 잼. 원점 (발 높이) 으로 재면 비탈과 내리막 조준에서 나오자마자 사라짐
	public class BulletBodyCenterTests
	{
		private GameObject host;

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(host);

		[Test]
		public void Body_center_is_the_collider_center_not_the_origin()
		{
			host = new GameObject("Bullet");
			host.AddComponent<SphereCollider>().center = new Vector3(0f, 1f, 0f);
			BulletMovement bullet = host.AddComponent<BulletMovement>();
			// EditMode 에서는 Awake 가 저절로 안 불림
			typeof(BulletMovement).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bullet, null);
			host.transform.position = new Vector3(3f, -0.5f, 2f);
			host.transform.localScale = Vector3.one * 1.5f;
			Assert.That(Vector3.Distance(bullet.BodyCenter, new Vector3(3f, 1f, 2f)), Is.LessThan(1e-4f));
		}
	}
}
