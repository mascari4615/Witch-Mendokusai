using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	// 높이 함수에서 정사각 격자 땅과 먼 산 고리 메시를 굽기. 법선은 꼭짓점 간격 차분이라 면과 어긋나지 않음
	public static class RorGridMesh
	{
		private const float UV_METERS = 8f;

		public static Mesh BuildGrid(string name, Rect area, float cellSize, Func<Vector2, float> height)
		{
			int cells = Mathf.Max(1, Mathf.RoundToInt(area.width / cellSize));
			float step = area.width / cells;
			int columns = cells + 1;
			int padded = columns + 2;
			// 바깥 한 줄까지 높이를 재서 가장자리 법선도 안쪽과 같은 차분으로
			float[] heights = new float[padded * padded];
			for (int i = 0; i < padded; i++)
			{
				for (int j = 0; j < padded; j++)
					heights[i * padded + j] = height(new Vector2(area.x + (j - 1) * step, area.y + (i - 1) * step));
			}

			Vector3[] points = new Vector3[columns * columns];
			Vector3[] normals = new Vector3[points.Length];
			Vector2[] uv = new Vector2[points.Length];
			for (int i = 0; i < columns; i++)
			{
				for (int j = 0; j < columns; j++)
				{
					int index = i * columns + j;
					int center = (i + 1) * padded + j + 1;
					Vector2 point = new(area.x + j * step, area.y + i * step);
					float deltaX = heights[center + 1] - heights[center - 1];
					float deltaZ = heights[center + padded] - heights[center - padded];
					points[index] = new Vector3(point.x, heights[center], point.y);
					normals[index] = new Vector3(-deltaX, 2f * step, -deltaZ).normalized;
					uv[index] = point / UV_METERS;
				}
			}

			int[] triangles = new int[cells * cells * 6];
			int cursor = 0;
			for (int i = 0; i < cells; i++)
			{
				for (int j = 0; j < cells; j++)
				{
					int a = i * columns + j;
					int b = (i + 1) * columns + j;
					int c = (i + 1) * columns + j + 1;
					int d = i * columns + j + 1;
					// 대각선을 번갈아 한 방향 줄무늬 방지, 두 배치 모두 위가 앞면
					if ((i + j) % 2 == 0)
					{
						cursor = AddTriangle(triangles, cursor, a, b, c);
						cursor = AddTriangle(triangles, cursor, a, c, d);
					}
					else
					{
						cursor = AddTriangle(triangles, cursor, a, b, d);
						cursor = AddTriangle(triangles, cursor, b, c, d);
					}
				}
			}
			return Assemble(name, points, normals, uv, triangles);
		}

		// 가운데를 도는 동심원 격자. 각도가 시계 반대로 늘어나는 배치라 (a, c, b) 순서가 위 앞면
		// 법선은 이웃 꼭짓점 차분. 칸이 몇 m 라 높이 함수의 잔 턱을 못 그리니, 법선도 메시가 그린 면을 따름
		public static Mesh BuildRing(string name, Vector2 center, float inner, float outer, int rings, int segments,
			Func<Vector2, float> height)
		{
			int columns = segments + 1;
			Vector3[] points = new Vector3[(rings + 1) * columns];
			Vector3[] normals = new Vector3[points.Length];
			Vector2[] uv = new Vector2[points.Length];
			for (int i = 0; i <= rings; i++)
			{
				float radius = Mathf.Lerp(inner, outer, i / (float)rings);
				for (int j = 0; j <= segments; j++)
				{
					// 끝 열은 첫 열과 같은 각도라 이음새 위치와 법선이 정확히 겹침
					float angle = Mathf.PI * 2f * ((j % segments) / (float)segments);
					Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
					int index = i * columns + j;
					points[index] = new Vector3(point.x, height(point), point.y);
					uv[index] = point / UV_METERS;
				}
			}
			for (int i = 0; i <= rings; i++)
			{
				for (int j = 0; j <= segments; j++)
				{
					int column = j % segments;
					Vector3 outward = points[Mathf.Min(i + 1, rings) * columns + column] - points[Mathf.Max(i - 1, 0) * columns + column];
					Vector3 around = points[i * columns + (column + 1) % segments] - points[i * columns + (column + segments - 1) % segments];
					// 시계 반대 방향 × 바깥 방향이 위
					normals[i * columns + j] = Vector3.Cross(around, outward).normalized;
				}
			}

			int[] triangles = new int[rings * segments * 6];
			int cursor = 0;
			for (int i = 0; i < rings; i++)
			{
				for (int j = 0; j < segments; j++)
				{
					int a = i * columns + j;
					int b = (i + 1) * columns + j;
					int c = (i + 1) * columns + j + 1;
					int d = i * columns + j + 1;
					cursor = AddTriangle(triangles, cursor, a, c, b);
					cursor = AddTriangle(triangles, cursor, a, d, c);
				}
			}
			return Assemble(name, points, normals, uv, triangles);
		}

		private static int AddTriangle(int[] triangles, int cursor, int first, int second, int third)
		{
			triangles[cursor] = first;
			triangles[cursor + 1] = second;
			triangles[cursor + 2] = third;
			return cursor + 3;
		}

		private static Mesh Assemble(string name, Vector3[] points, Vector3[] normals, Vector2[] uv, int[] triangles)
		{
			Mesh mesh = new() { name = name, indexFormat = IndexFormat.UInt32 };
			mesh.SetVertices(points);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uv);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
			return mesh;
		}
	}
}
