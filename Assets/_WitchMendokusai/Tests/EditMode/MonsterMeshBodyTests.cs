using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 3D 몬스터 몸은 안 보이는 더미 몸 그림을 한 방향으로 따름. 자료가 비면 2D 몸 그대로
	public sealed class MonsterMeshBodyTests
	{
		private static readonly int BASE_COLOR_ID = Shader.PropertyToID("_BaseColor");

		private GameObject host;
		private SpriteRenderer dummy;
		private GameObject bodyPrefab;

		[SetUp]
		public void SetUp()
		{
			host = new GameObject("MonsterHost");
			GameObject pivot = new GameObject("Pivot");
			pivot.transform.SetParent(host.transform, false);
			GameObject sprite = new GameObject("Sprite");
			sprite.transform.SetParent(pivot.transform, false);
			dummy = sprite.AddComponent<SpriteRenderer>();

			bodyPrefab = new GameObject("BodyPrefab");
			bodyPrefab.AddComponent<MonsterMeshBody>();
			GameObject model = GameObject.CreatePrimitive(PrimitiveType.Cube);
			model.transform.SetParent(bodyPrefab.transform, false);
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(host);
			Object.DestroyImmediate(bodyPrefab);
		}

		[Test]
		public void Empty_body_prefab_keeps_the_2d_body()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, null, dummy);

			Assert.That(body, Is.Null);
			Assert.That(dummy.forceRenderingOff, Is.False);
			Assert.That(host.GetComponentsInChildren<MonsterMeshBody>(true), Is.Empty);
		}

		[Test]
		public void Body_hides_the_dummy_and_returns_it_when_released()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);

			Assert.That(body, Is.Not.Null);
			Assert.That(body.transform.parent, Is.EqualTo(dummy.transform.parent));
			Assert.That(dummy.forceRenderingOff, Is.True);

			MonsterMeshBody released = MonsterMeshBody.Apply(body, null, dummy);

			Assert.That(released, Is.SameAs(body));
			Assert.That(dummy.forceRenderingOff, Is.False);
			Assert.That(body.gameObject.activeSelf, Is.False);
		}

		[Test]
		public void Same_prefab_reuses_the_body()
		{
			MonsterMeshBody first = MonsterMeshBody.Apply(null, bodyPrefab, dummy);
			MonsterMeshBody second = MonsterMeshBody.Apply(first, bodyPrefab, dummy);

			Assert.That(second, Is.SameAs(first));
			Assert.That(host.GetComponentsInChildren<MonsterMeshBody>(true).Length, Is.EqualTo(1));
		}

		[Test]
		public void Body_follows_dummy_color_and_enabled()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);
			Renderer bodyRenderer = body.GetComponentInChildren<Renderer>();
			Color tint = new Color(0.4f, 0.8f, 0.3f, 1f);

			dummy.color = tint;
			body.SyncFromDummy();
			MaterialPropertyBlock block = new MaterialPropertyBlock();
			bodyRenderer.GetPropertyBlock(block);
			Assert.That(Vector4.Distance(block.GetColor(BASE_COLOR_ID), tint), Is.LessThan(0.0001f));
			Assert.That(bodyRenderer.enabled, Is.True);

			dummy.enabled = false;
			body.SyncFromDummy();
			Assert.That(bodyRenderer.enabled, Is.False);
		}

		[Test]
		public void Hit_flash_on_dummy_whitens_the_body()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);
			dummy.color = new Color(0.2f, 0.4f, 0.2f, 1f);
			MaterialPropertyBlock dummyBlock = new MaterialPropertyBlock();
			dummyBlock.SetFloat(UnitBodyProperties.EMISSION_ID, 1f);
			dummy.SetPropertyBlock(dummyBlock);

			Assert.That(Vector4.Distance(body.DummyColor(), Color.white), Is.LessThan(0.0001f));
		}

		[Test]
		public void Hit_flash_strength_reaches_the_body_even_on_a_white_body()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);
			Renderer bodyRenderer = body.GetComponentInChildren<Renderer>();
			MaterialPropertyBlock dummyBlock = new MaterialPropertyBlock();
			dummyBlock.SetFloat(UnitBodyProperties.EMISSION_ID, 0.6f);
			dummy.SetPropertyBlock(dummyBlock);

			body.SyncFromDummy();
			MaterialPropertyBlock block = new MaterialPropertyBlock();
			bodyRenderer.GetPropertyBlock(block);

			Assert.That(block.GetFloat(UnitBodyProperties.EMISSION_ID), Is.EqualTo(0.6f).Within(0.0001f));
		}

		[TestCase(0.5f)]
		[TestCase(1f)]
		[TestCase(1.4f)]
		public void Squash_keeps_volume(float stretch)
		{
			Vector3 scale = MonsterMeshBody.SquashScale(stretch);

			Assert.That(scale.x * scale.y * scale.z, Is.EqualTo(1f).Within(0.0001f));
			Assert.That(scale.y, Is.EqualTo(stretch).Within(0.0001f));
		}
	}
}
