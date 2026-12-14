using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 칸 모음을 둥근 모서리의 윗면 (과 옆면) 메시로. 귀퉁이 모양은 PathTiling 이 고름
	public sealed class VillageTileMesh
	{
		private const float HALF = 0.5f;
		private const float LEAF_SPACING = 0.085f;
		private const float LEAF_WIDTH = 0.12f;
		private const float LEAF_WAVE = 7.3f;

		private readonly float cornerRadius;
		private readonly float filletRadius;
		private readonly int arcSteps;

		private readonly List<Vector3> vertices = new();
		private readonly List<Vector3> normals = new();
		private readonly List<Vector2> uvs = new();
		private readonly List<int> triangles = new();
		private readonly List<Color> colors = new();
		// 귀퉁이 안 좌표 (칸 가운데에서 바깥으로 0 에서 0.5) 의 윗면 둘레와 옆으로 드러난 선
		private readonly List<Vector2> outline = new();
		private readonly List<(int From, int To)> exposed = new();

		public VillageTileMesh(float cornerRadius, float filletRadius, int arcSteps)
		{
			this.cornerRadius = Mathf.Clamp(cornerRadius, 0f, HALF);
			this.filletRadius = Mathf.Clamp(filletRadius, 0f, HALF);
			this.arcSteps = Mathf.Max(1, arcSteps);
		}

		// wallDepth 가 0 이면 윗면만. footShade 는 옆면 아래 끝에 곱하는 밝기 (정점 색 0.5 가 그대로)
		public Mesh Build(ICollection<(int X, int Z)> cells, float height, float wallDepth, float uvTile, string meshName, float footShade = 1f)
		{
			Clear();
			foreach (PathQuarter quarter in PathTiling.Build(cells))
				AddQuarter(quarter, height, wallDepth, uvTile);
			Mesh mesh = ToMesh(meshName);
			if (wallDepth > 0f)
			{
				colors.Clear();
				foreach (Vector3 vertex in vertices)
				{
					float bright = 0.5f * Mathf.Lerp(footShade, 1f, Mathf.InverseLerp(height - wallDepth, height, vertex.y));
					colors.Add(new Color(bright, bright, bright, 1f));
				}
				mesh.SetColors(colors);
			}
			return mesh;
		}

		// 윗면 끝에서 옆면 위로 늘어진 잎 한 겹. 음영은 윗면과 같게 위를 향함. 두 번 불러 두 겹을 만듦
		public Mesh BuildFringe(ICollection<(int X, int Z)> cells, float height, float depth, float overhang, float phase, float uvTile, string meshName, float skirtTop = 0f)
		{
			Clear();
			foreach (PathQuarter quarter in PathTiling.Build(cells))
				AddFringe(quarter, height, depth, overhang, phase, uvTile, skirtTop);
			return ToMesh(meshName);
		}

		private void Clear()
		{
			vertices.Clear();
			normals.Clear();
			uvs.Clear();
			triangles.Clear();
		}

		private Mesh ToMesh(string meshName)
		{
			Mesh mesh = new() { name = meshName, hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
			mesh.SetVertices(vertices);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uvs);
			mesh.SetTriangles(triangles, 0);
			return mesh;
		}

		private void AddQuarter(PathQuarter quarter, float height, float wallDepth, float uvTile)
		{
			Shape(quarter.Shape);
			Vector2 center = new(quarter.X + HALF, quarter.Z + HALF);
			Vector3 At(Vector2 local, float y) => new(center.x + quarter.SignX * local.x, y, center.y + quarter.SignZ * local.y);
			for (int i = 1; i < outline.Count - 1; i++)
				AddTriangle(At(outline[0], height), At(outline[i], height), At(outline[i + 1], height), Vector3.up, uvTile);
			if (wallDepth <= 0f)
				return;
			foreach ((int from, int to) in exposed)
			{
				Vector2 along = outline[to] - outline[from];
				// 둘레는 반시계라 바깥은 진행 방향의 오른쪽
				Vector3 outward = new Vector3(quarter.SignX * along.y, 0f, quarter.SignZ * -along.x).normalized;
				Vector3 topFrom = At(outline[from], height);
				Vector3 topTo = At(outline[to], height);
				Vector3 lowFrom = At(outline[from], height - wallDepth);
				Vector3 lowTo = At(outline[to], height - wallDepth);
				AddTriangle(topFrom, topTo, lowTo, outward, uvTile);
				AddTriangle(topFrom, lowTo, lowFrom, outward, uvTile);
			}
		}

		private void AddFringe(PathQuarter quarter, float height, float depth, float overhang, float phase, float uvTile, float skirtTop)
		{
			Shape(quarter.Shape);
			Vector2 center = new(quarter.X + HALF, quarter.Z + HALF);
			Vector3 At(Vector2 local, float y) => new(center.x + quarter.SignX * local.x, y, center.y + quarter.SignZ * local.y);
			foreach ((int from, int to) in exposed)
			{
				Vector2 along = outline[to] - outline[from];
				Vector3 outward = new Vector3(quarter.SignX * along.y, 0f, quarter.SignZ * -along.x).normalized;
				Vector3 start = At(outline[from], height);
				Vector3 end = At(outline[to], height);
				if (skirtTop > 0f)
					AddSkirt(start, end, outward, skirtTop - height, depth * 0.5f, uvTile);
				int leaves = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / LEAF_SPACING));
				// phase 0 은 양 끝까지 놓아 귀퉁이 사이가 비지 않게
				for (float position = phase; position <= leaves; position += 1f)
					AddLeaf(Vector3.Lerp(start, end, position / leaves), outward, depth, overhang, phase, uvTile);
			}
		}

		// 잎 사이로 흙이 비치지 않게 옆면 바로 앞을 막는 띠
		private void AddSkirt(Vector3 start, Vector3 end, Vector3 outward, float rise, float drop, float uvTile)
		{
			Vector3 upper = outward * 0.004f + Vector3.up * (rise + 0.002f);
			Vector3 lower = outward * 0.006f + Vector3.down * drop;
			AddTriangle(start + upper, end + upper, end + lower, outward, uvTile, Vector3.up);
			AddTriangle(start + upper, end + lower, start + lower, outward, uvTile, Vector3.up);
		}

		// 끝이 둥근 잎 하나. 밑동은 이웃 잎과 겹칠 만큼 넓혀 윗면과 옆면 사이를 덮음
		private void AddLeaf(Vector3 top, Vector3 outward, float depth, float overhang, float phase, float uvTile)
		{
			float wave = Mathf.PerlinNoise(top.x * LEAF_WAVE + phase * 11f, top.z * LEAF_WAVE);
			float lean = Mathf.PerlinNoise(top.x * LEAF_WAVE, top.z * LEAF_WAVE + phase * 5f + 3f) - 0.5f;
			Vector3 along = Vector3.Cross(Vector3.up, outward);
			float half = LEAF_WIDTH * (0.45f + wave * 0.2f);
			float length = depth * (0.6f + wave * 0.7f);
			Vector3 root = top - outward * 0.05f + Vector3.up * 0.008f;
			// 윗면 끝보다 살짝 위로 넘어가야 옆면 윗선이 비치지 않음
			Vector3 rim = top + outward * (overhang * (0.5f + wave)) + Vector3.up * 0.004f;
			Vector3 end = top + outward * (overhang * 1.3f) + along * (lean * half) + Vector3.down * length;
			Vector3 belly = Vector3.Lerp(rim, end, 0.55f);
			Vector3 near = Vector3.Lerp(rim, end, 0.87f);
			Vector3[] blade =
			{
				root - along * (LEAF_SPACING * 0.75f),
				root + along * (LEAF_SPACING * 0.75f),
				rim - along * half,
				rim + along * half,
				belly - along * (half * 0.95f),
				belly + along * (half * 0.95f),
				near - along * (half * 0.6f),
				near + along * (half * 0.6f),
				end,
			};
			// 좌우 짝을 위에서 아래로 이은 띠. 한 점에서 부챗살로 펴면 휘어진 잎에 구멍이 남
			for (int i = 0; i < blade.Length / 2 - 1; i++)
			{
				int left = i * 2;
				AddTriangle(blade[left], blade[left + 1], blade[left + 3], outward + Vector3.up, uvTile, Vector3.up);
				AddTriangle(blade[left], blade[left + 3], blade[left + 2], outward + Vector3.up, uvTile, Vector3.up);
			}
			int last = blade.Length - 3;
			AddTriangle(blade[last], blade[last + 1], blade[last + 2], outward + Vector3.up, uvTile, Vector3.up);
		}

		private void Shape(PathShape shape)
		{
			outline.Clear();
			exposed.Clear();
			switch (shape)
			{
				case PathShape.Full:
					Point(0f, 0f);
					Point(HALF, 0f);
					Point(HALF, HALF);
					Point(0f, HALF);
					break;
				case PathShape.EdgeX:
					Point(0f, 0f);
					Point(HALF, 0f);
					Point(HALF, HALF);
					Point(0f, HALF);
					exposed.Add((1, 2));
					break;
				case PathShape.EdgeZ:
					Point(0f, 0f);
					Point(HALF, 0f);
					Point(HALF, HALF);
					Point(0f, HALF);
					exposed.Add((2, 3));
					break;
				case PathShape.OuterCorner:
					Point(0f, 0f);
					Point(HALF, 0f);
					Arc(HALF - cornerRadius, cornerRadius, 0f, 90f);
					Point(0f, HALF);
					for (int i = 1; i < outline.Count - 1; i++)
						exposed.Add((i, i + 1));
					break;
				case PathShape.InnerFillet:
					// 빈 칸의 바깥 귀퉁이. 모서리 점에서 부채꼴로 채우고 오목한 호가 드러남
					Point(HALF, HALF);
					Arc(HALF - filletRadius, filletRadius, 90f, 0f);
					// 곧은 두 변까지 둘레 전부. 대각선으로만 닿은 칸에서 틈이 안 비치게 (ㄱ자에서는 옆 칸 속에 묻힘)
					for (int i = 0; i < outline.Count; i++)
						exposed.Add((i, (i + 1) % outline.Count));
					break;
			}
		}

		private void Point(float x, float y)
		{
			Vector2 point = new(x, y);
			// 반지름이 끝 값이면 같은 점이 겹침
			if (outline.Count == 0 || (outline[^1] - point).sqrMagnitude > 0.000001f)
				outline.Add(point);
		}

		private void Arc(float center, float radius, float fromDegrees, float toDegrees)
		{
			for (int i = 0; i <= arcSteps; i++)
			{
				float angle = Mathf.Lerp(fromDegrees, toDegrees, i / (float)arcSteps) * Mathf.Deg2Rad;
				Point(center + Mathf.Cos(angle) * radius, center + Mathf.Sin(angle) * radius);
			}
		}

		private void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, float uvTile, Vector3? shadeNormal = null)
		{
			// 앞면이 바깥을 보게 순서를 맞춤. 귀퉁이를 뒤집으면 도는 방향이 바뀜
			if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
				(b, c) = (c, b);
			int first = vertices.Count;
			foreach (Vector3 point in new[] { a, b, c })
			{
				vertices.Add(point);
				normals.Add(shadeNormal ?? outward);
				uvs.Add(Mathf.Abs(outward.y) > 0.5f
					? new Vector2(point.x, point.z) / uvTile
					: new Vector2(Mathf.Abs(outward.x) > Mathf.Abs(outward.z) ? point.z : point.x, point.y) / uvTile);
			}
			triangles.Add(first);
			triangles.Add(first + 1);
			triangles.Add(first + 2);
		}
	}
}
