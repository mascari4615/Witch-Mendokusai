using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 칸 모음을 둥근 모서리의 윗면 (과 옆면) 메시로. 귀퉁이 모양은 PathTiling 이 고름
	public sealed class VillageTileMesh
	{
		private const float HALF = 0.5f;
		private const float FRINGE_PIECE = 0.07f;
		private const float FRINGE_WAVE = 7.3f;

		private readonly float cornerRadius;
		private readonly float filletRadius;
		private readonly int arcSteps;

		private readonly List<Vector3> vertices = new();
		private readonly List<Vector3> normals = new();
		private readonly List<Vector2> uvs = new();
		private readonly List<int> triangles = new();
		// 귀퉁이 안 좌표 (칸 가운데에서 바깥으로 0 에서 0.5) 의 윗면 둘레와 옆으로 드러난 선
		private readonly List<Vector2> outline = new();
		private readonly List<(int From, int To)> exposed = new();

		public VillageTileMesh(float cornerRadius, float filletRadius, int arcSteps)
		{
			this.cornerRadius = Mathf.Clamp(cornerRadius, 0f, HALF);
			this.filletRadius = Mathf.Clamp(filletRadius, 0f, HALF);
			this.arcSteps = Mathf.Max(1, arcSteps);
		}

		// wallDepth 가 0 이면 윗면만
		public Mesh Build(ICollection<(int X, int Z)> cells, float height, float wallDepth, float uvTile, string meshName)
		{
			Clear();
			foreach (PathQuarter quarter in PathTiling.Build(cells))
				AddQuarter(quarter, height, wallDepth, uvTile);
			return ToMesh(meshName);
		}

		// 윗면 끝에서 옆면 위로 흘러내린 풀 자락. 아랫단은 들쭉날쭉, 음영은 윗면과 같게 위를 향함
		public Mesh BuildFringe(ICollection<(int X, int Z)> cells, float height, float depth, float overhang, float uvTile, string meshName)
		{
			Clear();
			foreach (PathQuarter quarter in PathTiling.Build(cells))
				AddFringe(quarter, height, depth, overhang, uvTile);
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

		private void AddFringe(PathQuarter quarter, float height, float depth, float overhang, float uvTile)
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
				int pieces = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / FRINGE_PIECE));
				Vector3 lastTop = start;
				Vector3 lastLow = FringeTip(start, outward, depth, overhang);
				for (int i = 1; i <= pieces; i++)
				{
					Vector3 top = Vector3.Lerp(start, end, i / (float)pieces);
					Vector3 low = FringeTip(top, outward, depth, overhang);
					AddTriangle(lastTop, top, low, outward + Vector3.up, uvTile, Vector3.up);
					AddTriangle(lastTop, low, lastLow, outward + Vector3.up, uvTile, Vector3.up);
					lastTop = top;
					lastLow = low;
				}
			}
		}

		// 자락 끝. 흔들림은 마을 좌표로 정해서 이웃 귀퉁이와 이어지고 다시 지어도 같음
		private static Vector3 FringeTip(Vector3 top, Vector3 outward, float depth, float overhang)
		{
			float wave = Mathf.PerlinNoise(top.x * FRINGE_WAVE, top.z * FRINGE_WAVE);
			return top + outward * (overhang * (0.6f + wave)) + Vector3.down * (depth * (0.25f + wave * wave * 1.8f));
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
