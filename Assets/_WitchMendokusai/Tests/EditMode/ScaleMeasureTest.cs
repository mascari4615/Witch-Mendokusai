using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 크기 비교 진열의 키 재기. 몸체 렌더러만 세고 그림자 같은 부속은 뺌
	public sealed class ScaleMeasureTest
	{
		private const float EPSILON = 0.001f;

		private GameObject root;

		[SetUp]
		public void SetUp() => root = new GameObject("ScaleMeasureTest");

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(root);

		private GameObject AddCube(string name, Vector3 center, Vector3 size)
		{
			GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
			cube.name = name;
			cube.transform.SetParent(root.transform, false);
			cube.transform.position = center;
			cube.transform.localScale = size;
			return cube;
		}

		[Test]
		public void Body_height_is_top_of_body_above_root_feet()
		{
			AddCube("Body", new Vector3(0f, 1.1f, 0f), new Vector3(0.6f, 2.2f, 0.6f));
			Assert.That(ScaleMeasure.BodyHeight(root), Is.EqualTo(2.2f).Within(EPSILON));
			Assert.That(ScaleMeasure.BodyWidth(root), Is.EqualTo(0.6f).Within(EPSILON));
		}

		[Test]
		public void Non_body_renderers_are_ignored()
		{
			AddCube("Body", new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 1f));
			AddCube("HPBar", new Vector3(0f, 3f, 0f), new Vector3(1f, 0.1f, 0.1f));
			AddCube("Shadow", new Vector3(0f, 0f, 0f), new Vector3(5f, 0.01f, 5f));
			Assert.That(ScaleMeasure.BodyHeight(root), Is.EqualTo(1f).Within(EPSILON));
			Assert.That(ScaleMeasure.BodyWidth(root), Is.EqualTo(1f).Within(EPSILON));
		}

		[Test]
		public void No_body_renderer_measures_zero()
		{
			Assert.That(ScaleMeasure.BodyHeight(root), Is.EqualTo(0f));
			Assert.That(ScaleMeasure.TryBodyBounds(root, out Bounds _), Is.False);
		}
	}
}
