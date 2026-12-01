using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	public static partial class SluiceRavineArtBuilder
	{
		private sealed class SurfaceMesh
		{
			private readonly List<Vector3> points = new();
			private readonly List<int> faces = new();
			private readonly List<Vector2> uv = new();

			public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
			{
				int index = points.Count;
				Vector3 actual = Vector3.Cross(b - a, c - a);
				if (actual.sqrMagnitude < 0.000001f)
					return;

				if (Vector3.Dot(actual, normal) < 0)
					(b, c) = (c, b);
				Vector3 plane = new(Mathf.Abs(actual.x), Mathf.Abs(actual.y), Mathf.Abs(actual.z));
				points.Add(a);
				points.Add(b);
				points.Add(c);
				uv.Add(Project(a, plane));
				uv.Add(Project(b, plane));
				uv.Add(Project(c, plane));
				faces.Add(index);
				faces.Add(index + 1);
				faces.Add(index + 2);
			}

			public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
			{
				Tri(a, b, c, normal);
				Tri(a, c, d, normal);
			}

			public void Plant(Vector3 origin, float size, float angle)
			{
				for (int i = 0; i < 2; i++)
				{
					float yaw = angle + i * Mathf.PI * 0.5f;
					Vector3 x = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * (size * 0.5f);
					Vector3 y = Vector3.up * (size * 0.63f);
					int first = points.Count;
					points.Add(origin - x);
					points.Add(origin - x + y);
					points.Add(origin + x + y);
					points.Add(origin + x);
					uv.Add(Vector2.zero);
					uv.Add(Vector2.up);
					uv.Add(Vector2.one);
					uv.Add(Vector2.right);
					faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
				}
			}

			public void Extrude(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 halfDepth)
			{
				Quad(a + halfDepth, b + halfDepth, c + halfDepth, d + halfDepth, halfDepth);
				Quad(a - halfDepth, b - halfDepth, c - halfDepth, d - halfDepth, -halfDepth);
				Vector3 center = (a + b + c + d) * 0.25f;
				Edge(a, b);
				Edge(b, c);
				Edge(c, d);
				Edge(d, a);

				void Edge(Vector3 from, Vector3 to) => Quad(from + halfDepth, to + halfDepth, to - halfDepth,
					from - halfDepth, (from + to) * 0.5f - center);
			}

			public void Box(Vector3 center, Vector3 x, Vector3 y, Vector3 z)
			{
				Vector3 a = center - x - y - z;
				Vector3 b = center + x - y - z;
				Vector3 c = center + x + y - z;
				Vector3 d = center - x + y - z;
				Extrude(a + z, b + z, c + z, d + z, z);
			}

			public void Beam(Vector3 from, Vector3 to, float width, float depth)
			{
				Vector3 direction = to - from;
				Vector3 y = direction * 0.5f;
				Vector3 reference = Mathf.Abs(Vector3.Dot(direction.normalized, Vector3.forward)) > 0.94f
					? Vector3.up : Vector3.forward;
				Vector3 x = Vector3.Cross(direction, reference).normalized;
				Vector3 z = Vector3.Cross(x, direction).normalized;
				Box((from + to) * 0.5f, x * (width * 0.5f), y, z * (depth * 0.5f));
			}

			public void WriteTo(Mesh mesh)
			{
				mesh.Clear();
				mesh.indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
				mesh.SetVertices(points);
				mesh.SetUVs(0, uv);
				mesh.SetTriangles(faces, 0);
				mesh.RecalculateNormals();
				mesh.RecalculateBounds();
			}

			private static Vector2 Project(Vector3 p, Vector3 axis)
			{
				const float perMetre = 0.36f;
				if (axis.y >= axis.x && axis.y >= axis.z)
					return new Vector2(p.x, p.z) * perMetre;
				return (axis.x >= axis.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * perMetre;
			}
		}
	}
}

