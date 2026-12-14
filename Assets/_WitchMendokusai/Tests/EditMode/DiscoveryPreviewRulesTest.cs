using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 도감 몬스터 3D 보기의 순수 규칙: 보일지, 몸 크기에 맞춘 칸 채움과 카메라 거리, 몸 범위 재기
	public sealed class DiscoveryPreviewRulesTest
	{
		private const float TOLERANCE = 0.001f;

		private GameObject body;

		[TearDown]
		public void TearDown()
		{
			if (body != null)
			{
				Object.DestroyImmediate(body);
			}
		}

		[Test]
		public void Met_species_with_a_body_shows_3d()
		{
			body = new GameObject("Body");

			Assert.That(DiscoveryPreviewRules.CanShow3D(true, body), Is.True);
		}

		[Test]
		public void Unmet_species_stays_a_silhouette_sprite()
		{
			body = new GameObject("Body");

			Assert.That(DiscoveryPreviewRules.CanShow3D(false, body), Is.False);
		}

		[Test]
		public void Species_without_a_body_or_with_the_2d_setting_shows_the_sprite()
		{
			Assert.That(DiscoveryPreviewRules.CanShow3D(true, null), Is.False);
		}

		[Test]
		public void Fill_ratio_grows_with_body_size_inside_the_range()
		{
			float small = DiscoveryPreviewRules.FillRatio(0.9f, 1.2f, 0.7f, 0.55f, 0.9f);
			float medium = DiscoveryPreviewRules.FillRatio(1.2f, 1.2f, 0.7f, 0.55f, 0.9f);
			float large = DiscoveryPreviewRules.FillRatio(1.5f, 1.2f, 0.7f, 0.55f, 0.9f);

			Assert.That(medium, Is.EqualTo(0.7f).Within(TOLERANCE));
			Assert.That(small, Is.LessThan(medium));
			Assert.That(large, Is.GreaterThan(medium));
		}

		[Test]
		public void Fill_ratio_is_clamped_for_tiny_and_huge_bodies()
		{
			Assert.That(DiscoveryPreviewRules.FillRatio(0.05f, 1.2f, 0.7f, 0.55f, 0.9f), Is.EqualTo(0.55f).Within(TOLERANCE));
			Assert.That(DiscoveryPreviewRules.FillRatio(30f, 1.2f, 0.7f, 0.55f, 0.9f), Is.EqualTo(0.9f).Within(TOLERANCE));
		}

		[Test]
		public void Camera_distance_makes_the_body_fill_the_requested_share_of_the_view()
		{
			float distance = DiscoveryPreviewRules.CameraDistance(1f, 60f, 1f);

			// 시야각 60도, 길이 1 이 꽉 차려면 거리 0.5 / tan(30도)
			Assert.That(distance, Is.EqualTo(0.5f / Mathf.Tan(30f * Mathf.Deg2Rad)).Within(TOLERANCE));
			Assert.That(DiscoveryPreviewRules.CameraDistance(1f, 60f, 0.5f), Is.EqualTo(distance * 2f).Within(TOLERANCE));
		}

		[Test]
		public void Clamp_zoom_steps_and_clamps_within_bounds()
		{
			Assert.That(DiscoveryPreviewRules.ClampZoom(1f, -1f, 0.12f, 0.55f, 1.6f), Is.EqualTo(0.88f).Within(TOLERANCE));
			Assert.That(DiscoveryPreviewRules.ClampZoom(1f, 1f, 0.12f, 0.55f, 1.6f), Is.EqualTo(1.12f).Within(TOLERANCE));
			Assert.That(DiscoveryPreviewRules.ClampZoom(0.6f, -1f, 0.12f, 0.55f, 1.6f), Is.EqualTo(0.55f).Within(TOLERANCE));
			Assert.That(DiscoveryPreviewRules.ClampZoom(1.55f, 1f, 0.12f, 0.55f, 1.6f), Is.EqualTo(1.6f).Within(TOLERANCE));
			Assert.That(DiscoveryPreviewRules.ClampZoom(1f, 0f, 0.12f, 0.55f, 1.6f), Is.EqualTo(1f).Within(TOLERANCE));
		}

		[Test]
		public void Measure_returns_the_visible_renderer_bounds()
		{
			body = GameObject.CreatePrimitive(PrimitiveType.Cube);

			bool measured = DiscoveryPreviewRules.TryMeasure(body, out Bounds bounds);

			Assert.That(measured, Is.True);
			Assert.That(bounds.size.y, Is.EqualTo(1f).Within(TOLERANCE));
		}

		[Test]
		public void Measure_uses_the_posed_vertices_of_a_skinned_body_not_its_stale_local_bounds()
		{
			// 에셋의 localBounds 가 실제 모양보다 작은 스킨 메시 (뼈가 키운 몸) 를 흉내냄
			GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
			Mesh cubeMesh = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
			Object.DestroyImmediate(cube);
			BoneWeight[] weights = new BoneWeight[cubeMesh.vertexCount];
			for (int index = 0; index < weights.Length; index++)
			{
				weights[index].boneIndex0 = 0;
				weights[index].weight0 = 1f;
			}
			body = new GameObject("SkinnedBody");
			cubeMesh.boneWeights = weights;
			cubeMesh.bindposes = new[] { Matrix4x4.identity };
			SkinnedMeshRenderer skinned = body.AddComponent<SkinnedMeshRenderer>();
			skinned.sharedMesh = cubeMesh;
			skinned.bones = new[] { body.transform };
			skinned.rootBone = body.transform;
			skinned.localBounds = new Bounds(Vector3.zero, Vector3.one * 0.1f);

			bool measured = DiscoveryPreviewRules.TryMeasure(body, out Bounds bounds);

			Assert.That(measured, Is.True);
			Assert.That(bounds.size.x, Is.EqualTo(1f).Within(TOLERANCE));
			Assert.That(bounds.size.y, Is.EqualTo(1f).Within(TOLERANCE));
			Object.DestroyImmediate(cubeMesh);
		}

		[Test]
		public void Measure_skips_disabled_renderers_and_effect_renderers()
		{
			body = GameObject.CreatePrimitive(PrimitiveType.Cube);
			body.GetComponent<MeshRenderer>().enabled = false;
			GameObject sparks = new GameObject("Sparks");
			sparks.transform.SetParent(body.transform, false);
			sparks.AddComponent<ParticleSystem>();
			GameObject streak = new GameObject("Streak");
			streak.transform.SetParent(body.transform, false);
			streak.AddComponent<LineRenderer>();

			Assert.That(DiscoveryPreviewRules.TryMeasure(body, out Bounds _), Is.False);
		}
	}
}
