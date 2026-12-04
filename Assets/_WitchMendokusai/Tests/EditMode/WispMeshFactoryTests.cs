using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 위스프 몸 메시: 맨 아래가 피벗, 꼬리 끝이 닫힘, 법선과 면 방향이 바깥, 값이 모양 설정을 따름
	public sealed class WispMeshFactoryTests
	{
		private const float TOLERANCE = 0.001f;

		private Mesh mesh;
		private WispShape shape;

		[SetUp]
		public void SetUp()
		{
			shape = WispShape.Default;
			mesh = WispMeshFactory.Build(shape);
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(mesh);

		[Test]
		public void Pivot_is_the_bottom_and_the_hook_peak_is_the_top()
		{
			Assert.AreEqual(0f, mesh.bounds.min.y, TOLERANCE);
			Assert.GreaterOrEqual(mesh.bounds.max.y, Mathf.Max(shape.HookControl1.y, shape.HookEnd.y) - 0.3f);
			Assert.Greater(mesh.bounds.max.y, shape.BulbRadius * 2f, "the hook rises above the bulb");
		}

		[Test]
		public void Bulb_is_the_widest_part_and_sits_on_the_pivot_axis()
		{
			Assert.AreEqual(-shape.BulbRadius, mesh.bounds.min.x, TOLERANCE);
			Assert.AreEqual(shape.BulbRadius, mesh.bounds.max.x, TOLERANCE);
			Assert.AreEqual(shape.BulbRadius, mesh.bounds.max.z, TOLERANCE);
			Assert.AreEqual(-shape.BulbRadius, mesh.bounds.min.z, TOLERANCE);
		}

		[Test]
		public void Hook_tip_ends_on_the_end_point_and_is_lower_than_the_peak()
		{
			Vector3[] vertices = mesh.vertices;
			Vector3 tip = vertices[vertices.Length - 1];
			Assert.AreEqual(shape.HookEnd.x, tip.x, TOLERANCE);
			Assert.AreEqual(shape.HookEnd.y, tip.y, TOLERANCE);
			Assert.AreEqual(0f, tip.z, TOLERANCE);
			Assert.Less(tip.y, mesh.bounds.max.y - 0.02f, "the tip curls down below the peak");
		}

		[Test]
		public void Bottom_and_tip_close_to_a_point()
		{
			Vector3[] vertices = mesh.vertices;
			int columns = shape.Segments + 1;
			for (int column = 1; column < columns; column++)
			{
				Assert.AreEqual(0f, Vector3.Distance(vertices[column], vertices[0]), TOLERANCE, "bottom pole vertex " + column);
				Assert.AreEqual(0f, Vector3.Distance(vertices[vertices.Length - 1 - column], vertices[vertices.Length - 1]), TOLERANCE, "tip vertex " + column);
			}
		}

		[Test]
		public void Counts_follow_the_shape()
		{
			int rings = shape.BulbRings + shape.TailRings + 1;
			Assert.AreEqual(rings * (shape.Segments + 1), mesh.vertexCount);
			Assert.AreEqual((rings - 1) * shape.Segments * 6, mesh.triangles.Length);
		}

		[Test]
		public void Normals_are_unit_and_no_value_is_not_a_number()
		{
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			for (int i = 0; i < vertices.Length; i++)
			{
				Assert.IsFalse(float.IsNaN(vertices[i].x + vertices[i].y + vertices[i].z), "vertex " + i);
				Assert.AreEqual(1f, normals[i].magnitude, TOLERANCE, "normal " + i);
			}
		}

		[Test]
		public void Faces_point_outward_like_their_vertex_normals()
		{
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			int[] triangles = mesh.triangles;
			for (int i = 0; i < triangles.Length; i += 3)
			{
				Vector3 faceNormal = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]);
				// 한 점으로 닫히는 극의 퇴화 삼각형은 넓이가 0 이라 방향이 없음
				if (faceNormal.sqrMagnitude < 1e-12f)
					continue;
				Vector3 averageNormal = normals[triangles[i]] + normals[triangles[i + 1]] + normals[triangles[i + 2]];
				Assert.Greater(Vector3.Dot(faceNormal, averageNormal), 0f, "triangle " + i / 3);
			}
		}

		[Test]
		public void A_larger_tail_power_makes_a_thinner_tail()
		{
			WispShape thin = shape;
			thin.TailPower = shape.TailPower * 2f;
			Mesh thinMesh = WispMeshFactory.Build(thin);
			int columns = shape.Segments + 1;
			int midRing = shape.BulbRings + shape.TailRings / 5;
			// 어깨 구간 (진행도 0.2) 에서 비교. 둘레 0 번 점의 z 가 그 고리의 반지름
			Assert.Less(thinMesh.vertices[midRing * columns].z, mesh.vertices[midRing * columns].z);
			Object.DestroyImmediate(thinMesh);
		}

		[Test]
		public void The_tail_rises_straight_first_then_bends_toward_the_hook_side()
		{
			Vector3[] vertices = mesh.vertices;
			int columns = shape.Segments + 1;
			int lowRing = shape.BulbRings + shape.TailRings / 5;
			int highRing = shape.BulbRings + shape.TailRings * 9 / 10;
			// 둘레 0 번 점은 중심 + 반지름 * Z 이므로 x 가 중심선 x
			Assert.Less(Mathf.Abs(vertices[lowRing * columns].x), Mathf.Abs(vertices[highRing * columns].x));
			Assert.Less(vertices[highRing * columns].x, 0f, "hook side is -X");
		}
	}
}
