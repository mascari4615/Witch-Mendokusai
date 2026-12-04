using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public class TubeMathTests
	{
		private static readonly float TOLERANCE = 0.0001f;

		[Test]
		public void Smooth_keeps_the_first_and_last_points_and_adds_subdivisions()
		{
			Vector3[] points = { Vector3.zero, new Vector3(0f, 1f, 0f), new Vector3(1f, 2f, 0f), new Vector3(1f, 3f, 1f) };
			List<Vector3> output = new();

			TubeMath.Smooth(points, 4, output);

			Assert.That(output.Count, Is.EqualTo((points.Length - 1) * 4 + 1));
			Assert.That(output[0], Is.EqualTo(points[0]));
			Assert.That(output[output.Count - 1], Is.EqualTo(points[points.Length - 1]));
		}

		[Test]
		public void Smooth_passes_through_every_input_point()
		{
			Vector3[] points = { Vector3.zero, new Vector3(0f, 1f, 0.3f), new Vector3(0.5f, 2f, 0f) };
			List<Vector3> output = new();

			TubeMath.Smooth(points, 3, output);

			Assert.That(Vector3.Distance(output[3], points[1]), Is.LessThan(TOLERANCE));
		}

		[Test]
		public void Smooth_with_one_subdivision_returns_the_points_as_they_are()
		{
			Vector3[] points = { Vector3.zero, Vector3.up };
			List<Vector3> output = new();

			TubeMath.Smooth(points, 1, output);

			Assert.That(output, Is.EqualTo(points));
		}

		[Test]
		public void Radius_goes_from_root_to_tip_and_the_bulb_thickens_only_the_root()
		{
			Assert.That(TubeMath.Radius(0f, 0.2f, 0.05f, 0f, 0f), Is.EqualTo(0.2f).Within(TOLERANCE));
			Assert.That(TubeMath.Radius(1f, 0.2f, 0.05f, 0f, 0f), Is.EqualTo(0.05f).Within(TOLERANCE));
			Assert.That(TubeMath.Radius(0f, 0.2f, 0.05f, 0.5f, 0.3f), Is.EqualTo(0.3f).Within(TOLERANCE));
			Assert.That(TubeMath.Radius(0.5f, 0.2f, 0.05f, 0.5f, 0.3f), Is.EqualTo(TubeMath.Radius(0.5f, 0.2f, 0.05f, 0f, 0f)).Within(TOLERANCE));
		}

		[Test]
		public void Mesh_builder_makes_finite_rings_with_caps_and_valid_indices()
		{
			Vector3[] center = { Vector3.zero, Vector3.up, new Vector3(0.2f, 2f, 0f) };
			float[] radii = { 0.1f, 0.08f, 0.04f };
			Mesh mesh = new();
			try
			{
				new TubeMeshBuilder().Build(mesh, center, radii, 6);

				Assert.That(mesh.vertexCount, Is.GreaterThanOrEqualTo(center.Length * 6));
				int[] triangles = mesh.triangles;
				Assert.That(triangles.Length % 3, Is.EqualTo(0));
				foreach (int index in triangles)
					Assert.That(index, Is.InRange(0, mesh.vertexCount - 1));
				foreach (Vector3 vertex in mesh.vertices)
					Assert.That(float.IsNaN(vertex.x + vertex.y + vertex.z), Is.False);
			}
			finally
			{
				Object.DestroyImmediate(mesh);
			}
		}

		[Test]
		public void Mesh_builder_with_a_single_point_makes_an_empty_mesh()
		{
			Mesh mesh = new();
			try
			{
				new TubeMeshBuilder().Build(mesh, new[] { Vector3.zero }, new[] { 0.1f }, 6);
				Assert.That(mesh.vertexCount, Is.EqualTo(0));
			}
			finally
			{
				Object.DestroyImmediate(mesh);
			}
		}
	}
}
