using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 칸 모음을 둥근 모서리의 윗면 (과 옆면) 메시로. 귀퉁이 모양은 PathTiling 이 고름
	public sealed class VillageTileMesh
	{
		private const float HALF = 0.5f;
		private const float LEAF_SPACING = 0.075f;
		private const float LEAF_WIDTH = 0.085f;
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
		// 옆면 조각의 윗선. 둘레를 따라 그림 좌표를 잇는 데 씀
		private readonly List<(Vector3 From, Vector3 To, int First, bool MayBeBuried)> walls = new();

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
			// 옆면 그림은 아래 끝에서 위 끝까지 한 장
			for (int i = 0; wallDepth > 0f && i < uvs.Count; i++)
				if (Mathf.Abs(normals[i].y) < 0.5f)
					uvs[i] = new Vector2(uvs[i].x, Mathf.InverseLerp(height - wallDepth, height, vertices[i].y));
			if (wallDepth > 0f)
			{
				SmoothWallNormals();
				UnwrapWalls(cells, uvTile);
			}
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

		// 옆으로 드러난 선을 따라 뾰족한 잎 뭉치 한 겹. depth 가 음수면 위로 자람. gap 만큼은 비움
		public Mesh BuildFringe(ICollection<(int X, int Z)> cells, float height, float depth, float overhang, float phase, float uvTile, string meshName, float skirtTop = 0f, float gap = 0f)
		{
			Clear();
			foreach (PathQuarter quarter in PathTiling.Build(cells))
				AddFringe(quarter, height, depth, overhang, phase, uvTile, skirtTop, gap);
			return ToMesh(meshName);
		}

		// 둥근 모서리에 조각마다 명암 띠가 생기지 않게 같은 자리의 옆면 법선을 평균. 각진 모서리는 그대로
		private void SmoothWallNormals()
		{
			Dictionary<Vector3Int, Vector3> sums = new();
			Vector3Int Key(Vector3 vertex) => Vector3Int.RoundToInt(vertex * 1000f);
			for (int i = 0; i < vertices.Count; i++)
				if (Mathf.Abs(normals[i].y) < 0.5f)
					sums[Key(vertices[i])] = (sums.TryGetValue(Key(vertices[i]), out Vector3 sum) ? sum : Vector3.zero) + normals[i];
			for (int i = 0; i < vertices.Count; i++)
			{
				if (Mathf.Abs(normals[i].y) >= 0.5f)
					continue;
				Vector3 average = sums[Key(vertices[i])].normalized;
				if (Vector3.Dot(average, normals[i]) > 0.8f)
					normals[i] = average;
			}
		}

		// 옆면 그림의 가로 좌표를 둘레 길이로. 닫힌 둘레는 그림이 딱 맞게 늘림
		private void UnwrapWalls(ICollection<(int X, int Z)> cells, float uvTile)
		{
			Vector3Int Key(Vector3 point) => Vector3Int.RoundToInt(point * 1000f);
			Dictionary<Vector3Int, List<int>> starts = new();
			HashSet<Vector3Int> ends = new();
			bool[] used = new bool[walls.Count];
			for (int i = 0; i < walls.Count; i++)
			{
				(Vector3 from, Vector3 to, int _, bool mayBeBuried) = walls[i];
				Vector3 outward = Vector3.Cross(to - from, Vector3.up).normalized;
				Vector3 outside = (from + to) * HALF + outward * 0.01f;
				// 옆 칸 속에 묻힌 선은 보이지 않으니 잇지 않음
				if (mayBeBuried && cells.Contains((Mathf.FloorToInt(outside.x), Mathf.FloorToInt(outside.z))))
				{
					used[i] = true;
					continue;
				}
				if (starts.TryGetValue(Key(from), out List<int> list) == false)
					starts[Key(from)] = list = new List<int>();
				list.Add(i);
				ends.Add(Key(to));
			}

			List<int> chain = new();
			// 끊긴 줄의 첫머리부터, 남은 것은 닫힌 둘레
			for (int pass = 0; pass < 2; pass++)
				for (int i = 0; i < walls.Count; i++)
				{
					if (used[i] || (pass == 0 && ends.Contains(Key(walls[i].From))))
						continue;
					chain.Clear();
					float length = 0f;
					for (int current = i; current >= 0;)
					{
						used[current] = true;
						chain.Add(current);
						length += Vector3.Distance(walls[current].From, walls[current].To);
						int next = -1;
						if (starts.TryGetValue(Key(walls[current].To), out List<int> list))
							foreach (int candidate in list)
								if (used[candidate] == false)
									next = candidate;
						current = next;
					}
					float scale = pass == 1 && length > 0f ? Mathf.Max(1f, Mathf.Round(length / uvTile)) / length : 1f / uvTile;
					float run = 0f;
					foreach (int segment in chain)
					{
						(Vector3 from, Vector3 to, int first, bool _) = walls[segment];
						Vector3 direction = (to - from).normalized;
						for (int vertex = first; vertex < first + 6; vertex++)
							uvs[vertex] = new Vector2((run + Vector3.Dot(vertices[vertex] - from, direction)) * scale, uvs[vertex].y);
						run += Vector3.Distance(from, to);
					}
				}
		}

		private void Clear()
		{
			walls.Clear();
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
				// 둘레가 한 방향으로 이어지게 바깥을 기준으로 앞뒤를 맞춤
				bool forward = Vector3.Dot(Vector3.Cross(Vector3.up, outward), topTo - topFrom) >= 0f;
				// 오목한 귀퉁이의 곧은 두 변만 옆 칸 속에 묻힐 수 있음. 둥근 모서리는 자기 칸 안이라도 드러남
				bool mayBeBuried = quarter.Shape == PathShape.InnerFillet && (from == 0 || to == 0);
				walls.Add((forward ? topFrom : topTo, forward ? topTo : topFrom, vertices.Count, mayBeBuried));
				AddTriangle(topFrom, topTo, lowTo, outward, uvTile);
				AddTriangle(topFrom, lowTo, lowFrom, outward, uvTile);
			}
		}

		private void AddFringe(PathQuarter quarter, float height, float depth, float overhang, float phase, float uvTile, float skirtTop, float gap)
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
				else if (depth > 0f)
					AddLip(start, end, outward, overhang, depth * 0.35f, uvTile);
				int leaves = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / LEAF_SPACING));
				// phase 0 은 양 끝까지 놓아 귀퉁이 사이가 비지 않게
				for (float position = phase; position <= leaves; position += 1f)
				{
					Vector3 point = Vector3.Lerp(start, end, position / leaves);
					if (Mathf.PerlinNoise(point.x * LEAF_WAVE * 0.4f, point.z * LEAF_WAVE * 0.4f) >= gap)
						AddTuft(point, outward, depth, overhang, phase, uvTile);
				}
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

		// 잎 뭉치 사이 윗선에 구멍이 비치지 않게 윗면 끝을 감싸는 이어진 띠
		private void AddLip(Vector3 start, Vector3 end, Vector3 outward, float overhang, float drop, float uvTile)
		{
			Vector3 along = (end - start).normalized * 0.008f;
			start -= along;
			end += along;
			Vector3 inner = -outward * 0.03f + Vector3.up * 0.007f;
			Vector3 edge = outward * (overhang * 0.6f) + Vector3.up * 0.0035f;
			Vector3 lower = outward * (overhang * 0.7f) + Vector3.down * drop;
			Vector3 face = outward + Vector3.up;
			AddTriangle(start + inner, end + inner, end + edge, face, uvTile, Vector3.up);
			AddTriangle(start + inner, end + edge, start + edge, face, uvTile, Vector3.up);
			AddTriangle(start + edge, end + edge, end + lower, face, uvTile, Vector3.up);
			AddTriangle(start + edge, end + lower, start + lower, face, uvTile, Vector3.up);
		}

		// 잎 셋이 부채꼴로 한 뭉치. 길이가 무리 지어 달라져 끝선이 들쭉날쭉함
		private void AddTuft(Vector3 top, Vector3 outward, float depth, float overhang, float phase, float uvTile)
		{
			float wave = Mathf.PerlinNoise(top.x * LEAF_WAVE + phase * 11f, top.z * LEAF_WAVE);
			float lean = Mathf.PerlinNoise(top.x * LEAF_WAVE, top.z * LEAF_WAVE + phase * 5f + 3f) - 0.5f;
			float clump = Mathf.InverseLerp(0.3f, 0.7f, Mathf.PerlinNoise(top.x * LEAF_WAVE * 0.3f + 5f, top.z * LEAF_WAVE * 0.3f));
			Vector3 along = Vector3.Cross(Vector3.up, outward);
			float length = depth * Mathf.Lerp(0.5f, 1.45f, clump) * (0.8f + wave * 0.4f);
			for (int side = -1; side <= 1; side++)
			{
				float share = side == 0 ? 1f : 0.55f + lean * side * 0.5f;
				Vector3 spread = along * (side * LEAF_WIDTH * 0.75f + lean * LEAF_WIDTH * 1.2f);
				// 옆 잎은 살짝 뒤에 두어 가운데 잎과 겹쳐도 깜빡이지 않게
				float reach = overhang * (0.6f + wave) * (side == 0 ? 1f : 0.75f);
				AddBlade(top, outward, spread, length * share, reach, uvTile);
			}
		}

		// 늘어진 잎은 밑동이 넓어 윗면과 옆면 사이를 덮음. 위로 자라는 잎은 바닥에 자락 없이 가늘게
		private void AddBlade(Vector3 top, Vector3 outward, Vector3 spread, float length, float reach, float uvTile)
		{
			Vector3 along = Vector3.Cross(Vector3.up, outward);
			bool upward = length < 0f;
			float width = upward ? LEAF_WIDTH * 0.45f : LEAF_WIDTH;
			float rootHalf = upward ? width * 0.4f : LEAF_SPACING * 0.6f;
			Vector3 root = upward ? top + outward * 0.008f : top - outward * 0.05f + Vector3.up * 0.008f;
			// 윗면 끝보다 살짝 위로 넘어가야 옆면 윗선이 비치지 않음
			Vector3 rim = top + outward * (upward ? 0.012f : reach) + Vector3.up * 0.004f;
			Vector3 tip = top + outward * (upward ? 0.03f : reach * 1.4f) + spread + Vector3.down * length;
			// 이웃 뭉치와 윗선에서 맞닿아야 틈이 안 생김
			float rimHalf = upward ? width * 0.45f : LEAF_SPACING * 0.56f;
			Vector3 belly = Vector3.Lerp(rim, tip, 0.5f);
			Vector3 near = Vector3.Lerp(rim, tip, 0.82f);
			Vector3 face = outward + Vector3.up;
			Vector3[] blade =
			{
				root - along * rootHalf,
				root + along * rootHalf,
				rim - along * rimHalf,
				rim + along * rimHalf,
				belly - along * (width * 0.46f),
				belly + along * (width * 0.46f),
				near - along * (width * 0.28f),
				near + along * (width * 0.28f),
			};
			// 좌우 짝을 위에서 아래로 이은 띠
			for (int i = 0; i + 3 < blade.Length; i += 2)
			{
				AddTriangle(blade[i], blade[i + 1], blade[i + 3], face, uvTile, Vector3.up);
				AddTriangle(blade[i], blade[i + 3], blade[i + 2], face, uvTile, Vector3.up);
			}
			AddTriangle(blade[^2], blade[^1], tip, face, uvTile, Vector3.up);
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
