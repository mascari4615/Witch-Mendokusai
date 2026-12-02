using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 위협 범위 판정: 어깨 시점 반경 (거리 제곱, XZ 평면), 절두체 폴백 (쿼터뷰, 마을, 터치 모드), 경계값, 여유
	// 수치는 시험 안 지역 변수. 반경 20 은 쿼터뷰 절두체 넓이에 맞춘 CameraManager 기본값과 같은 값을 예로 씀
	public class ThreatReachTests
	{
		private readonly Plane[] planes = new Plane[6];
		private GameObject cameraObject;
		private Camera camera;

		[SetUp]
		public void SetUp()
		{
			ThreatReach.SetRadius(0f);
			CombatView.SetMaxDepth(0f);
			cameraObject = new GameObject("ThreatReachTestCamera");
			camera = cameraObject.AddComponent<Camera>();
			camera.fieldOfView = 50f;
			camera.aspect = 16f / 9f;
			camera.nearClipPlane = 0.3f;
			camera.farClipPlane = 100f;
			PlaceCamera(40f);
		}

		// 원점을 바라보는 쿼터뷰 카메라. 거리는 Camera.prefab 의 던전 카메라와 같음
		private void PlaceCamera(float pitch)
		{
			float distance = 14f;
			Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
			cameraObject.transform.SetPositionAndRotation(-(rotation * Vector3.forward) * distance, rotation);
		}

		[TearDown]
		public void TearDown()
		{
			ThreatReach.SetRadius(0f);
			CombatView.SetMaxDepth(0f);
			Object.DestroyImmediate(cameraObject);
		}

		// 반경 대비 배율과 방향. 앞, 뒤, 옆은 쿼터뷰 절두체가 갈라 놓던 방향이라 반경은 모두 같아야 함
		[TestCase(0f, 0f, 0f, true)]
		[TestCase(0.99f, 0f, 1f, true)]
		[TestCase(1f, 0f, 1f, true)]
		[TestCase(1.01f, 0f, 1f, false)]
		[TestCase(0.99f, 0f, -1f, true)]
		[TestCase(1.01f, 0f, -1f, false)]
		[TestCase(0.99f, 1f, 0f, true)]
		[TestCase(1.01f, 1f, 0f, false)]
		[TestCase(0.99f, -1f, 0f, true)]
		[TestCase(1.01f, -1f, 0f, false)]
		public void Radial_reach_is_the_same_in_every_direction(float radiusFactor, float directionX, float directionZ, bool expected)
		{
			float radius = 20f;
			Vector3 point = new Vector3(directionX, 0f, directionZ) * (radius * radiusFactor);
			Bounds bounds = new(point, Vector3.zero);
			Assert.AreEqual(expected, ThreatReach.ContainsRadial(Vector3.zero, bounds, radius, 0f));
		}

		[Test]
		public void Radial_diagonal_follows_the_circle_not_the_square()
		{
			float radius = 20f;
			float onCircle = radius * 0.7f;
			float onSquare = radius * 0.8f;
			Assert.IsTrue(ThreatReach.ContainsRadial(Vector3.zero, new Bounds(new Vector3(onCircle, 0f, onCircle), Vector3.zero), radius, 0f), "대각 0.7 배는 원 안");
			Assert.IsFalse(ThreatReach.ContainsRadial(Vector3.zero, new Bounds(new Vector3(onSquare, 0f, onSquare), Vector3.zero), radius, 0f), "대각 0.8 배는 원 밖");
		}

		[Test]
		public void Radial_reach_ignores_height()
		{
			float radius = 20f;
			float tall = 500f;
			Bounds bounds = new(new Vector3(radius * 0.5f, tall, 0f), Vector3.zero);
			Assert.IsTrue(ThreatReach.ContainsRadial(Vector3.zero, bounds, radius, 0f));
			Assert.IsTrue(ThreatReach.ContainsRadial(new Vector3(0f, -tall, 0f), bounds, radius, 0f));
		}

		[Test]
		public void Radial_reach_is_centered_on_the_origin()
		{
			float radius = 20f;
			Vector3 origin = new(100f, 0f, -50f);
			Bounds near = new(origin + new Vector3(radius * 0.9f, 0f, 0f), Vector3.zero);
			Bounds far = new(origin + new Vector3(radius * 1.1f, 0f, 0f), Vector3.zero);
			Assert.IsTrue(ThreatReach.ContainsRadial(origin, near, radius, 0f));
			Assert.IsFalse(ThreatReach.ContainsRadial(origin, far, radius, 0f));
		}

		[Test]
		public void Radial_reach_counts_a_bounds_that_only_touches_the_circle()
		{
			float radius = 20f;
			float halfSize = 2f;
			Vector3 size = Vector3.one * (halfSize * 2f);
			Bounds touching = new(new Vector3(radius + halfSize * 0.5f, 0f, 0f), size);
			Bounds apart = new(new Vector3(radius + halfSize * 1.5f, 0f, 0f), size);
			Assert.IsTrue(ThreatReach.ContainsRadial(Vector3.zero, touching, radius, 0f), "가장 가까운 면이 반경 안");
			Assert.IsFalse(ThreatReach.ContainsRadial(Vector3.zero, apart, radius, 0f), "가장 가까운 면도 반경 밖");
		}

		[Test]
		public void Radial_padding_widens_the_circle()
		{
			float radius = 20f;
			float padding = 2f;
			Bounds justOutside = new(new Vector3(radius + padding * 0.5f, 0f, 0f), Vector3.zero);
			Bounds farOutside = new(new Vector3(radius + padding * 1.5f, 0f, 0f), Vector3.zero);
			Assert.IsFalse(ThreatReach.ContainsRadial(Vector3.zero, justOutside, radius, 0f));
			Assert.IsTrue(ThreatReach.ContainsRadial(Vector3.zero, justOutside, radius, padding));
			Assert.IsFalse(ThreatReach.ContainsRadial(Vector3.zero, farOutside, radius, padding));
		}

		[Test]
		public void Squared_distance_is_zero_inside_the_bounds()
		{
			Bounds bounds = new(new Vector3(3f, 9f, 4f), Vector3.one * 10f);
			Assert.AreEqual(0f, ThreatReach.SqrDistanceXZ(new Vector3(3f, 0f, 4f), bounds), 0.0001f);
		}

		[Test]
		public void Squared_distance_measures_from_the_nearest_corner()
		{
			float halfSize = 1f;
			Bounds bounds = new(new Vector3(10f, 0f, 20f), Vector3.one * (halfSize * 2f));
			float dx = 10f - halfSize;
			float dz = 20f - halfSize;
			Assert.AreEqual(dx * dx + dz * dz, ThreatReach.SqrDistanceXZ(Vector3.zero, bounds), 0.001f);
		}

		[Test]
		public void Radius_zero_or_negative_means_no_radial_reach()
		{
			ThreatReach.SetRadius(20f);
			Assert.IsTrue(ThreatReach.IsRadial);
			Assert.AreEqual(20f, ThreatReach.Radius, 0.0001f);
			ThreatReach.SetRadius(0f);
			Assert.IsFalse(ThreatReach.IsRadial);
			ThreatReach.SetRadius(-5f);
			Assert.IsFalse(ThreatReach.IsRadial);
			Assert.AreEqual(0f, ThreatReach.Radius, 0.0001f);
		}

		[Test]
		public void Radial_mode_prepares_without_a_camera()
		{
			ThreatReach.SetRadius(20f);
			Assert.IsTrue(ThreatReach.Prepare(null, planes));
		}

		[Test]
		public void Frustum_mode_without_a_camera_is_not_ready()
		{
			Assert.IsFalse(ThreatReach.Prepare(null, planes));
		}

		[Test]
		public void Behind_the_player_is_in_reach_only_in_radial_mode()
		{
			float radius = 20f;
			Vector3 origin = Vector3.zero;
			Bounds behind = new(new Vector3(0f, 0f, -radius * 0.5f), Vector3.one * 0.2f);

			Assert.IsTrue(ThreatReach.Prepare(camera, planes));
			Assert.IsFalse(ThreatReach.Contains(origin, behind, planes, 0f), "절두체 모드: 플레이어 뒤쪽 10m 는 화면 아래로 벗어남");

			ThreatReach.SetRadius(radius);
			Assert.IsTrue(ThreatReach.Prepare(camera, planes));
			Assert.IsTrue(ThreatReach.Contains(origin, behind, planes, 0f), "반경 모드: 같은 자리가 반경 안");
		}

		[Test]
		public void Frustum_mode_matches_the_camera_planes()
		{
			Assert.IsTrue(ThreatReach.Prepare(camera, planes));
			Assert.IsTrue(ThreatReach.Contains(Vector3.zero, new Bounds(new Vector3(0f, 0f, 10f), Vector3.one * 0.2f), planes, 0f), "앞 10m");
			Assert.IsFalse(ThreatReach.Contains(Vector3.zero, new Bounds(new Vector3(0f, 0f, -30f), Vector3.one * 0.2f), planes, 0f), "뒤 30m");
		}

		[Test]
		public void Frustum_mode_keeps_the_combat_view_depth_limit()
		{
			float maxDepth = 36f;
			PlaceCamera(30f);
			Bounds farAhead = new(new Vector3(0f, 0f, 40f), Vector3.one * 0.2f);
			CombatView.SetMaxDepth(0f);
			ThreatReach.Prepare(camera, planes);
			Assert.IsTrue(ThreatReach.Contains(Vector3.zero, farAhead, planes, 0f), "경계 없으면 카메라 원래 절두체");

			CombatView.SetMaxDepth(maxDepth);
			ThreatReach.Prepare(camera, planes);
			Assert.IsFalse(ThreatReach.Contains(Vector3.zero, farAhead, planes, 0f), "깊이 경계가 있으면 먼 평면이 당겨짐");
		}

		[Test]
		public void Frustum_padding_widens_the_side_planes()
		{
			float padding = 2f;
			float halfWidthAtOrigin = 14f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * camera.aspect;
			Bounds justOutside = new(new Vector3(halfWidthAtOrigin + padding * 0.5f, 0f, 0f), Vector3.one * 0.2f);
			ThreatReach.Prepare(camera, planes);
			Assert.IsFalse(ThreatReach.Contains(Vector3.zero, justOutside, planes, 0f));
			Assert.IsTrue(ThreatReach.Contains(Vector3.zero, justOutside, planes, padding));
		}
	}
}
