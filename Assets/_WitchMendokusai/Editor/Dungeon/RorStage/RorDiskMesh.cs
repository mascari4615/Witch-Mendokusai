using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	// 하늘에 뜬 땅 한 덩이를 원형 격자로 굽는다. 윗면과 키 모양 밑면이 윤곽 고리에서 정확히 만남
	public static class RorDiskMesh
	{
		private const int UNDERSIDE_U_REPEAT = 88;
		private const float UNDERSIDE_V_METERS = 6f;
		private const float TOP_UV_METERS = 8f;
		private const float LIP_BAND = 0.045f;
		private const float STRATA_METERS = 2.6f;
		private const float STRATA_INSET = 0.7f;
		private const float STRATA_STEP_START = 0.78f;
		private const float CRACK_FREQUENCY = 9f;
		private const float CRACK_RIDGE_START = 0.82f;
		private const float CRACK_DEPTH = 1.6f;
		private const float CENTER_RELIEF_LIMIT = 0.3f;
		private const float TERRACE_RISER = 0.4f;
		private const float TERRACE_WOBBLE_LAYERS = 0.9f;
		private const float TERRACE_NOISE_SCALE = 0.045f;

		public static void Build(RorLandmass land, Func<Vector2, float> top, int rings, int segments,
			out Mesh topMesh, out Mesh underMesh)
		{
			int columns = segments + 1;
			int count = (rings + 1) * columns;
			Vector3[] topPoints = new Vector3[count];
			Vector3[] underPoints = new Vector3[count];
			Vector2[] topUv = new Vector2[count];
			Vector2[] underUv = new Vector2[count];

			for (int i = 0; i <= rings; i++)
			{
				float fraction = i / (float)rings;
				for (int j = 0; j <= segments; j++)
				{
					float angle = Mathf.PI * 2f * (j / (float)segments);
					Vector2 point = RorTerrainField.OutlinePoint(land, fraction, angle);
					float height = top(point);
					float inward = 1f - fraction;
					float craggy = Mathf.PerlinNoise(point.x * 0.06f + land.Seed * 7f, point.y * 0.06f + 13f);
					float thickness = land.Lip * Mathf.SmoothStep(0f, 1f, inward / LIP_BAND)
						+ land.Keel * Mathf.Pow(inward, 1.25f) * (0.7f + 0.6f * craggy)
						+ (Mathf.PerlinNoise(point.x * 0.15f + 5f, point.y * 0.15f + 9f) - 0.5f) * 3f
							* Mathf.SmoothStep(0f, 0.3f, inward);
					Vector2 direction = new Vector2(Mathf.Cos(angle) * land.Radii.x, Mathf.Sin(angle) * land.Radii.y).normalized;
					float inset = thickness * 0.12f * craggy + UndersideRelief(land, angle, thickness, fraction, inward);
					Vector2 underPoint = point - direction * inset;
					int index = i * columns + j;
					topPoints[index] = new Vector3(point.x, height, point.y);
					float terraced = TerracedThickness(point, thickness, inward);
					underPoints[index] = new Vector3(underPoint.x, height - terraced, underPoint.y);
					topUv[index] = point / TOP_UV_METERS;
					underUv[index] = new Vector2(j / (float)segments * UNDERSIDE_U_REPEAT, (height - terraced) / UNDERSIDE_V_METERS);
				}
			}

			List<int> topTriangles = new();
			List<int> underTriangles = new();
			for (int i = 0; i < rings; i++)
			{
				for (int j = 0; j < segments; j++)
				{
					int a = i * columns + j;
					int b = (i + 1) * columns + j;
					int c = (i + 1) * columns + j + 1;
					int d = i * columns + j + 1;
					AddOriented(topTriangles, topPoints, a, b, c, true);
					AddOriented(topTriangles, topPoints, a, c, d, true);
					AddOriented(underTriangles, underPoints, a, b, c, false);
					AddOriented(underTriangles, underPoints, a, c, d, false);
				}
			}

			topMesh = Assemble(land.Name + " top", topPoints, topUv, topTriangles, columns, rings);
			underMesh = Assemble(land.Name + " underside", underPoints, underUv, underTriangles, columns, rings);
		}

		// 밑면을 안쪽으로 미는 거리 (m). 지층마다 아래 끝에서 한 턱 들어가 아래로 좁아지는 뿔, 각도 잡음 골은 세로 틈
		// 지층 턱은 깊이에 대해 늘기만 해 아래를 보는 처마로 생김. 윤곽 고리 (inward 0) 와 가운데 (fraction 0) 는 0
		private static float UndersideRelief(RorLandmass land, float angle, float depth, float fraction, float inward)
		{
			float layers = depth / STRATA_METERS;
			float lower = Mathf.Floor(layers);
			float jut = Mathf.PerlinNoise(Mathf.Cos(angle) * 2.2f + lower * 0.37f + land.Seed, Mathf.Sin(angle) * 2.2f + 41f);
			float ledge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(STRATA_STEP_START, 1f, layers - lower));
			float step = (lower + ledge * jut) * STRATA_INSET;
			float crackNoise = Mathf.PerlinNoise(Mathf.Cos(angle) * CRACK_FREQUENCY + land.Seed * 3f + depth * 0.02f, Mathf.Sin(angle) * CRACK_FREQUENCY + 17f);
			float ridge = 1f - Mathf.Abs(crackNoise * 2f - 1f);
			float crack = Mathf.SmoothStep(CRACK_RIDGE_START, 1f, ridge) * CRACK_DEPTH;
			float edgeFade = RimFade(inward);
			// 가운데로 갈수록 반지름이 작아 미는 거리를 반지름 비율로 묶음. 밑면이 가운데를 넘어 접히지 않게
			float limit = fraction * Mathf.Min(land.Radii.x, land.Radii.y) * CENTER_RELIEF_LIMIT;
			return Mathf.Min((step + crack) * edgeFade, limit);
		}

		// 윤곽 고리 (0) 에서 안쪽 (1) 으로 켜지는 비율. 윗면과 만나는 고리는 지형을 건드리지 않음
		private static float RimFade(float inward) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LIP_BAND, LIP_BAND * 4f, inward));

		// 밑면 두께를 지층 계단으로 깎음. 층마다 아래로 평평한 선반과 짧고 가파른 턱이 번갈아 생겨 아래서도 층이 보임
		// 계단 경계는 위치 잡음으로 흔들어 등고선이 구불구불. 두께가 단조라 접히지 않음
		private static float TerracedThickness(Vector2 point, float thickness, float inward)
		{
			float wobble = (Mathf.PerlinNoise(point.x * TERRACE_NOISE_SCALE + 3f, point.y * TERRACE_NOISE_SCALE + 29f) - 0.5f) * TERRACE_WOBBLE_LAYERS;
			float layers = Mathf.Max(0f, thickness / STRATA_METERS + wobble);
			float lower = Mathf.Floor(layers);
			float riser = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f - TERRACE_RISER, 1f, layers - lower));
			float stepped = (lower + riser) * STRATA_METERS;
			return Mathf.Lerp(thickness, stepped, RimFade(inward));
		}

		private static void AddOriented(List<int> triangles, Vector3[] points, int a, int b, int c, bool facesUp)
		{
			Vector3 normal = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
			if (normal.sqrMagnitude < 0.0000001f)
				return;
			// 앞면은 시계 방향, 외적이 앞면 법선 방향
			bool pointsUp = normal.y > 0f;
			if (pointsUp == facesUp)
			{
				triangles.Add(a);
				triangles.Add(b);
				triangles.Add(c);
			}
			else
			{
				triangles.Add(a);
				triangles.Add(c);
				triangles.Add(b);
			}
		}

		private static Mesh Assemble(string name, Vector3[] points, Vector2[] uv, List<int> triangles, int columns, int rings)
		{
			Mesh mesh = new() { name = name, indexFormat = IndexFormat.UInt32 };
			mesh.SetVertices(points);
			mesh.SetUVs(0, uv);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateNormals();
			// 한 바퀴 이음새의 법선을 맞춰 줄이 보이지 않게
			Vector3[] normals = mesh.normals;
			for (int i = 0; i <= rings; i++)
			{
				int first = i * columns;
				int last = first + columns - 1;
				Vector3 merged = (normals[first] + normals[last]).normalized;
				normals[first] = merged;
				normals[last] = merged;
			}
			mesh.normals = normals;
			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
			return mesh;
		}
	}
}
