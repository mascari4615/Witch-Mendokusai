using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	public static partial class SluiceRavineArtBuilder
	{
		private static void AddTop(SurfaceMesh mesh, BoxCollider hull, float offset = 0)
		{
			Vector3 half = hull.size * 0.5f;
			Transform frame = hull.transform;
			Vector3 a = frame.TransformPoint(hull.center + new Vector3(-half.x, half.y, -half.z));
			Vector3 b = frame.TransformPoint(hull.center + new Vector3(-half.x, half.y, half.z));
			Vector3 c = frame.TransformPoint(hull.center + new Vector3(half.x, half.y, half.z));
			Vector3 d = frame.TransformPoint(hull.center + new Vector3(half.x, half.y, -half.z));
			Vector3 shift = frame.up * offset;
			mesh.Quad(a + shift, b + shift, c + shift, d + shift, frame.up);
		}

		private static void AddHull(SurfaceMesh mesh, BoxCollider hull)
		{
			Transform frame = hull.transform;
			Vector3 half = hull.size * 0.5f;
			Vector3 x = frame.TransformVector(Vector3.right * half.x);
			Vector3 y = frame.TransformVector(Vector3.up * half.y);
			Vector3 z = frame.TransformVector(Vector3.forward * half.z);
			mesh.Box(frame.TransformPoint(hull.center), x, y, z);
		}

		private static void AddCliff(SurfaceMesh mesh, Vector2 from, Vector2 to, Vector2 inside, float depth)
		{
			int count = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(from, to) / 3.35f));
			Vector3[] rim = new Vector3[count + 1];
			Vector3[] layer = new Vector3[count + 1];
			Vector3[] slope = new Vector3[count + 1];
			Vector3[] foot = new Vector3[count + 1];
			for (int i = 0; i <= count; i++)
			{
				float t = i / (float)count;
				Vector2 p = Vector2.Lerp(from, to, t);
				bool corner = i == 0 || i == count;
				float n = Mathf.PerlinNoise(p.x * 0.18f + 4.4f, p.y * 0.23f + 31);
				float m = Mathf.PerlinNoise(p.x * 0.42f + 12, p.y * 0.18f + 80);
				rim[i] = Point(p, 0f);
				layer[i] = Point(p + inside * (corner ? 0f : n * 1.4f - 0.75f), -2.0f - n * 4);
				slope[i] = Point(p + inside * (corner ? 0f : m * 4.9f - 2f), -11f - m * 5);
				foot[i] = Point(p + inside * (corner ? 0f : 2.6f - 2.15f * n), -depth - n * 4f);
			}

			Vector3 outwards = -Point(inside, 0);
			for (int i = 0; i < count; i++)
			{
				mesh.Quad(rim[i], rim[i + 1], layer[i + 1], layer[i], outwards);
				mesh.Quad(layer[i], layer[i + 1], slope[i + 1], slope[i], outwards);
				mesh.Quad(slope[i], slope[i + 1], foot[i + 1], foot[i], outwards);
			}
		}

		private static void AddOutcrop(SurfaceMesh mesh, Vector3 center, Vector3 size, int key)
		{
			const int sides = 8;
			Vector3[] lower = new Vector3[sides];
			Vector3[] shoulder = new Vector3[sides];
			Vector3[] upper = new Vector3[sides];
			for (int i = 0; i < sides; i++)
			{
				Vector2 direction = new(Mathf.Cos(i * Mathf.PI * 0.25f), Mathf.Sin(i * Mathf.PI * 0.25f));
				direction /= Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
				float n = Mathf.PerlinNoise(i * 0.61f + 19, key);
				Vector3 outer = new(direction.x * size.x * 0.5f, 0, direction.y * size.z * 0.5f);
				lower[i] = center + outer * (0.91f + 0.15f * n) + Vector3.down * (size.y * 0.51f);
				shoulder[i] = center + outer * (0.96f + 0.06f * n) + Vector3.up * (size.y * (0.14f + 0.21f * n));
				upper[i] = center + outer * (0.52f + 0.22f * n) + Vector3.up * (size.y * 0.5f);
			}

			Vector3 cap = center + Vector3.up * size.y * 0.5f;
			for (int i = 0; i < sides; i++)
			{
				int next = (i + 1) % sides;
				Vector3 normal = (lower[i] + lower[next]) * 0.5f - center;
				normal.y = 0;
				mesh.Quad(lower[i], lower[next], shoulder[next], shoulder[i], normal);
				mesh.Quad(shoulder[i], shoulder[next], upper[next], upper[i], normal);
				mesh.Tri(upper[i], upper[next], cap, Vector3.up);
			}
		}

		private static void AddLandscape(SurfaceMesh mesh, Vector3 center, Vector2 radius, float rise, float seed)
		{
			const int radial = 23;
			const int rings = 6;
			var grid = new Vector3[rings + 1, radial];
			Vector3 summit = center + Vector3.up * rise;
			for (int ring = 1; ring <= rings; ring++)
			{
				float t = ring / (float)rings;
				for (int i = 0; i < radial; i++)
				{
					float angle = i * Mathf.PI * 2f / radial + t * 0.2f;
					float noise = Mathf.PerlinNoise(seed + Mathf.Cos(angle) * 1.9f, seed + Mathf.Sin(angle) * 1.7f);
					float broken = t * (0.84f + noise * 0.34f);
					float crest = Mathf.PerlinNoise(seed * 3.2f + Mathf.Cos(angle) * 2.7f, seed + Mathf.Sin(angle) * 2.7f);
					float height = (Mathf.Pow(1f - t * t, 1.8f) + Mathf.Sin(t * Mathf.PI) * (crest - 0.50f) * 0.66f) * rise;
					grid[ring, i] = center + new Vector3(Mathf.Cos(angle) * radius.x * broken, height, Mathf.Sin(angle) * radius.y * broken);
				}
			}

			for (int i = 0; i < radial; i++)
			{
				int j = (i + 1) % radial;
				mesh.Tri(summit, grid[1, i], grid[1, j], Vector3.up);
				for (int ring = 1; ring < rings; ring++)
					mesh.Quad(grid[ring, i], grid[ring + 1, i], grid[ring + 1, j], grid[ring, j], Vector3.up);
			}
		}

		private static void AddValley(SurfaceMesh mesh)
		{
			const int span = 25;
			const float cell = 8f;
			Vector3[,] grid = new Vector3[span, span];
			for (int j = 0; j < span; j++)
			for (int i = 0; i < span; i++)
			{
				float x = -91f + i * cell;
				float z = -83f + j * cell;
				float watercourse = 24f + Mathf.Sin(z * 0.05f) * 11f;
				float shelf = Mathf.InverseLerp(5f, 55f, Mathf.Abs(x - watercourse));
				float noise = Mathf.PerlinNoise(x * 0.033f + 18, z * 0.027f + 6);
				float y = -60f + shelf * (29f + noise * 13f);
				grid[i, j] = new Vector3(x, y, z);
			}

			for (int j = 1; j < span; j++)
			for (int i = 1; i < span; i++)
				mesh.Quad(grid[i - 1, j - 1], grid[i - 1, j], grid[i, j], grid[i, j - 1], Vector3.up);
		}

		private static void BuildBankDetails(Transform art, Material stone)
		{
			var edge = new SurfaceMesh();
			var vegetation = new SurfaceMesh();
			for (int i = 0; i < 39; i++)
			{
				float z = -22.4f + i * 1.66f;
				if (Mathf.Abs(z + 9.5f) < 4.15f || Mathf.Abs(z - 39.5f) < 4.15f)
					continue;
				float noise = Mathf.PerlinNoise(i * 0.83f, 3f);
				float x = 19.21f + noise * 0.34f;
				Vector3 p = new(x, 0.035f, z);
				AddOutcrop(edge, p, new(0.3f + noise * 0.64f, 0.085f + noise * 0.11f, 0.46f + noise * 0.61f), i + 10);
				if (noise > 0.52f)
					vegetation.Plant(p - Vector3.right * 0.45f, 0.55f + noise * 0.47f, i * 1.42f);
			}

			Vector2[] tucks =
			{
				new(-21.1f, -3), new(-16, -2), new(-20, 2), new(-30, 10), new(-26, 15), new(-24.5f, 18),
				new(-14, 33.8f), new(-7.4f, 35), new(17, 41.7f), new(38, 3), new(36, 25), new(32, 42),
			};
			for (int i = 0; i < tucks.Length; i++)
			{
				Vector3 p = Point(tucks[i], 0.01f);
				for (int j = 0; j < 5; j++)
				{
					float theta = i * 0.93f + j * 1.52f;
					Vector3 offset = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta)) * (0.24f + j * 0.51f);
					vegetation.Plant(p + offset, 0.86f + (j % 3) * 0.24f, theta * 2.3f);
				}
			}

			BakeMesh(art, "Pale stone along the drop rim", "QuarryLip", edge, stone, false);
			BakeMesh(art, "Riverbank fern clusters", "RiverbankFerns", vegetation,
				Load<Material>(FOREST + "/Forest_Fern.mat"), false);
		}

		private static void AddArc(SurfaceMesh mesh, Vector3 center, Vector2 radius, float band, float depth)
		{
			const int stones = 15;
			for (int i = 0; i < stones; i++)
			{
				float start = i * Mathf.PI / stones + 0.006f;
				float end = (i + 1) * Mathf.PI / stones - 0.006f;
				Vector3 A(float a, float expansion) => center + new Vector3(Mathf.Cos(a) * (radius.x + expansion),
					Mathf.Sin(a) * (radius.y + expansion), 0);
				mesh.Extrude(A(start, 0), A(start, band), A(end, band), A(end, 0), Vector3.forward * (depth * 0.5f));
			}

			mesh.Beam(center + new Vector3(-radius.x - band / 2, -center.y, 0),
				center + new Vector3(-radius.x - band / 2, 0.02f, 0), band * 1.28f, depth);
			mesh.Beam(center + new Vector3(radius.x + band / 2, -center.y, 0),
				center + new Vector3(radius.x + band / 2, 0.02f, 0), band * 1.28f, depth);
		}

		private static Vector3 Point(Vector2 p, float height) => new(p.x, height, p.y);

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

			public void Ring(Vector3 center, float inner, float outer, float depth, int sides)
			{
				for (int i = 0; i < sides; i++)
				{
					float start = i * 2f * Mathf.PI / sides;
					float end = (i + 1) * 2f * Mathf.PI / sides;
					Vector3 a = new(Mathf.Cos(start), Mathf.Sin(start), 0);
					Vector3 b = new(Mathf.Cos(end), Mathf.Sin(end), 0);
					Extrude(center + inner * a, center + outer * a, center + outer * b, center + inner * b,
						Vector3.forward * depth * 0.5f);
				}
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

