using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	// 세로 회전체 한 덩이의 설정. 높이 비율 0~1 에서 반지름 비율을 Profile 이 돌려줌
	public sealed class RorLatheSpec
	{
		public Func<float, float> Profile = along => 1f;
		public Vector3 Offset;
		public float Height = 1f;
		public float RadiusX = 0.5f;
		public float RadiusZ = 0.5f;
		public int Rings = 6;
		public int Segments = 8;
		[Tooltip("반지름 방향 노이즈 비율")] public float Noise;
		public float NoiseFrequency = 1.5f;
		[Tooltip("윗고리를 깨뜨리는 높이 비율")] public float TopJitter;
		public float AngleOffset;
		public int Flutes;
		public float FluteDepth;
		public int Seed;
	}

	// 소품 메시를 쌓는 도구. 끝에 면마다 정점을 따로 둬 각진 저폴리 음영으로 냄
	public sealed class RorMeshBuilder
	{
		[Tooltip("면 투영 질감 좌표 배율")] public float UvScale = 0.5f;
		private const float VERTICAL_NOISE = 0.3f;
		private const float PARALLEL_LIMIT = 0.0001f;

		private readonly List<Vector3> vertices = new();
		private readonly List<List<int>> submeshes = new() { new List<int>() };

		public int SubmeshCount => submeshes.Count;

		private List<int> Current => submeshes[submeshes.Count - 1];

		public void BeginSubmesh() => submeshes.Add(new List<int>());

		// -1~1 근처 값의 3차원 노이즈. 씨앗마다 다른 자리를 읽음
		public static float Noise(Vector3 point, int seed)
		{
			float offset = Mathf.Abs(seed % 997) * 7.31f + 3.7f;
			float planeXY = Mathf.PerlinNoise(point.x + offset, point.y + offset * 0.61f);
			float planeYZ = Mathf.PerlinNoise(point.y + offset * 1.37f, point.z + offset * 0.29f);
			float planeZX = Mathf.PerlinNoise(point.z + offset * 0.83f, point.x + offset * 1.91f);
			return ((planeXY + planeYZ + planeZX) / 3f - 0.5f) * 3f;
		}

		private int Add(Vector3 point)
		{
			vertices.Add(point);
			return vertices.Count - 1;
		}

		private void Triangle(int first, int second, int third)
		{
			Current.Add(first);
			Current.Add(second);
			Current.Add(third);
		}

		public void Triangle(Vector3 first, Vector3 second, Vector3 third, bool doubleSided)
		{
			int a = Add(first);
			int b = Add(second);
			int c = Add(third);
			Triangle(a, b, c);
			if (doubleSided)
				Triangle(a, c, b);
		}

		// 면 하나. axisU x axisV 가 바깥 방향
		private void Face(Vector3 center, Vector3 axisU, Vector3 axisV)
		{
			int first = Add(center - axisU - axisV);
			int second = Add(center + axisU - axisV);
			int third = Add(center + axisU + axisV);
			int fourth = Add(center - axisU + axisV);
			Triangle(first, second, third);
			Triangle(first, third, fourth);
		}

		// 돌린 직육면체. 판자, 말뚝, 가로대
		public void Box(Vector3 center, Vector3 halfExtents, Quaternion rotation)
		{
			Vector3 right = rotation * Vector3.right * halfExtents.x;
			Vector3 up = rotation * Vector3.up * halfExtents.y;
			Vector3 forward = rotation * Vector3.forward * halfExtents.z;
			Face(center + right, up, forward);
			Face(center - right, forward, up);
			Face(center + up, forward, right);
			Face(center - up, right, forward);
			Face(center + forward, right, up);
			Face(center - forward, up, right);
		}

		// 고리 두 줄 사이 옆면. 고리마다 같은 정점 수, 각도가 커지는 순서
		private void Stitch(int lowerStart, int upperStart, int count)
		{
			for (int j = 0; j < count; j++)
			{
				int lower = lowerStart + j;
				int lowerNext = lowerStart + (j + 1) % count;
				int upper = upperStart + j;
				int upperNext = upperStart + (j + 1) % count;
				Triangle(lower, upper, upperNext);
				Triangle(lower, upperNext, lowerNext);
			}
		}

		private void CapStart(int center, int ringStart, int count)
		{
			for (int j = 0; j < count; j++)
				Triangle(center, ringStart + j, ringStart + (j + 1) % count);
		}

		private void CapEnd(int center, int ringStart, int count)
		{
			for (int j = 0; j < count; j++)
				Triangle(center, ringStart + (j + 1) % count, ringStart + j);
		}

		public void Lathe(RorLatheSpec spec)
		{
			int start = vertices.Count;
			for (int ring = 0; ring <= spec.Rings; ring++)
			{
				float along = (float)ring / spec.Rings;
				float radius = spec.Profile(along);
				for (int segment = 0; segment < spec.Segments; segment++)
				{
					float angle = spec.AngleOffset + Mathf.PI * 2f * segment / spec.Segments;
					Vector3 direction = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
					float flute = spec.Flutes > 0 ? 1f - spec.FluteDepth * (0.5f + 0.5f * Mathf.Cos(angle * spec.Flutes)) : 1f;
					float height = along * spec.Height;
					if (ring == spec.Rings && spec.TopJitter > 0f)
						height -= spec.Height * spec.TopJitter * (0.5f + 0.5f * Noise(direction * 2.1f, spec.Seed + 5));
					Vector3 point = new Vector3(direction.x * spec.RadiusX, 0f, direction.z * spec.RadiusZ) * (radius * flute);
					point.y = height;
					float displacement = 1f + spec.Noise * Noise(point * spec.NoiseFrequency, spec.Seed);
					point.x *= displacement;
					point.z *= displacement;
					if (ring > 0 && ring < spec.Rings)
						point.y += spec.Noise * VERTICAL_NOISE * spec.Height / spec.Rings * Noise(point * spec.NoiseFrequency, spec.Seed + 11);
					Add(point + spec.Offset);
				}
			}
			for (int ring = 0; ring < spec.Rings; ring++)
				Stitch(start + ring * spec.Segments, start + (ring + 1) * spec.Segments, spec.Segments);

			int top = start + spec.Rings * spec.Segments;
			Vector3 topCenter = Vector3.zero;
			for (int j = 0; j < spec.Segments; j++)
				topCenter += vertices[top + j];
			CapStart(Add(spec.Offset), start, spec.Segments);
			CapEnd(Add(topCenter / spec.Segments), top, spec.Segments);
		}

		private static Vector3 Tangent(IReadOnlyList<Vector3> path, int index)
		{
			int last = path.Count - 1;
			Vector3 tangent = index == 0 ? path[1] - path[0]
				: index == last ? path[last] - path[last - 1]
				: path[index + 1] - path[index - 1];
			return tangent.normalized;
		}

		// 꺾은선을 따라 도는 관. 고리 틀은 평행 이동으로 비틀림 없이 넘김
		public void Tube(IReadOnlyList<Vector3> path, Func<float, float> radius, int sides, float noise, float noiseFrequency, int seed)
		{
			float total = 0f;
			for (int i = 1; i < path.Count; i++)
				total += Vector3.Distance(path[i - 1], path[i]);

			int start = vertices.Count;
			Vector3 previousTangent = Tangent(path, 0);
			Vector3 normal = Vector3.Cross(previousTangent, Vector3.up);
			if (normal.sqrMagnitude < PARALLEL_LIMIT)
				normal = Vector3.Cross(previousTangent, Vector3.right);
			normal.Normalize();
			float travelled = 0f;
			for (int i = 0; i < path.Count; i++)
			{
				if (i > 0)
					travelled += Vector3.Distance(path[i - 1], path[i]);
				Vector3 tangent = Tangent(path, i);
				normal = Vector3.ProjectOnPlane(Quaternion.FromToRotation(previousTangent, tangent) * normal, tangent).normalized;
				Vector3 binormal = Vector3.Cross(normal, tangent);
				previousTangent = tangent;
				float ringRadius = radius(travelled / total);
				for (int side = 0; side < sides; side++)
				{
					float angle = Mathf.PI * 2f * side / sides;
					Vector3 direction = normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);
					Vector3 surface = path[i] + direction * ringRadius;
					float displacement = 1f + noise * Noise(surface * noiseFrequency, seed);
					Add(path[i] + direction * (ringRadius * displacement));
				}
			}
			for (int i = 0; i < path.Count - 1; i++)
				Stitch(start + i * sides, start + (i + 1) * sides, sides);
			CapStart(Add(path[0]), start, sides);
			CapEnd(Add(path[path.Count - 1]), start + (path.Count - 1) * sides, sides);
		}

		private Bounds Measure()
		{
			Bounds bounds = new(vertices[0], Vector3.zero);
			foreach (Vector3 point in vertices)
				bounds.Encapsulate(point);
			return bounds;
		}

		// 밑을 0 에 맞추고 크기를 size 로. keepOrigin 이면 가로 원점 (줄기 자리) 을 그대로 두고 가로 비율 유지
		public void Fit(Vector3 size, bool keepOrigin)
		{
			Bounds bounds = Measure();
			if (keepOrigin)
			{
				float heightScale = size.y / bounds.size.y;
				float widthScale = size.x / Mathf.Max(bounds.size.x, bounds.size.z);
				for (int i = 0; i < vertices.Count; i++)
				{
					Vector3 point = vertices[i];
					vertices[i] = new Vector3(point.x * widthScale, (point.y - bounds.min.y) * heightScale, point.z * widthScale);
				}
				return;
			}
			Vector3 scale = new(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
			for (int i = 0; i < vertices.Count; i++)
			{
				Vector3 point = vertices[i];
				vertices[i] = new Vector3((point.x - bounds.center.x) * scale.x, (point.y - bounds.min.y) * scale.y, (point.z - bounds.center.z) * scale.z);
			}
		}

		private Vector2 BoxProjection(Vector3 point, Vector3 normal)
		{
			Vector3 absolute = new(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
			if (absolute.y >= absolute.x && absolute.y >= absolute.z)
				return new Vector2(point.x, point.z) * UvScale;
			if (absolute.x >= absolute.z)
				return new Vector2(point.z, point.y) * UvScale;
			return new Vector2(point.x, point.y) * UvScale;
		}

		public Mesh ToMesh(string name)
		{
			List<Vector3> faceted = new();
			List<Vector2> uvs = new();
			List<List<int>> indices = new();
			foreach (List<int> submesh in submeshes)
			{
				List<int> faces = new();
				for (int k = 0; k < submesh.Count; k += 3)
				{
					Vector3 first = vertices[submesh[k]];
					Vector3 second = vertices[submesh[k + 1]];
					Vector3 third = vertices[submesh[k + 2]];
					Vector3 normal = Vector3.Cross(second - first, third - first);
					foreach (Vector3 corner in new[] { first, second, third })
					{
						faces.Add(faceted.Count);
						faceted.Add(corner);
						uvs.Add(BoxProjection(corner, normal));
					}
				}
				indices.Add(faces);
			}

			Mesh mesh = new() { name = name };
			mesh.indexFormat = faceted.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
			mesh.SetVertices(faceted);
			mesh.SetUVs(0, uvs);
			mesh.subMeshCount = indices.Count;
			for (int i = 0; i < indices.Count; i++)
				mesh.SetTriangles(indices[i], i);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
			return mesh;
		}
	}
}
