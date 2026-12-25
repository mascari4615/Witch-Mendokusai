using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 물 자리의 바닥을 파고 수면을 얹음. 수면은 반투명이라 파낸 바닥이 비침
	// 충돌 바닥도 파낸 모양 그대로라 걸어 들어감. 가장 깊은 곳도 고개가 물 위에 남는 깊이로 (헤엄 없음)
	public sealed partial class VillageGround
	{
		[Header("Water")]
		[SerializeField, Min(0.1f)] private float waterMaxDepth = 0.6f;
		[SerializeField, Min(0f)] private float waterLevel = 0.2f;
		[SerializeField, Min(0.1f)] private float bankWidth = 2.4f;
		[SerializeField] private float bankNoiseScale = 0.45f;
		[SerializeField] private float bankNoiseStrength = 1.1f;
		[SerializeField, Min(0.1f)] private float waterCell = 0.35f;
		[Tooltip("물 밖 바닥 격자 최대 간격 (m). 휘어도 바닥이 소품 아래로 처지지 않게 작게. 처짐 = 휨 x (간격 / 2)^2")]
		[SerializeField, Min(0.5f)] private float floorCell = 2f;
		[SerializeField] private Vector2 bedRange = new(-0.4f, 0.7f);

		// 평지에서 파낸 깊이 (m). 물 밖은 0
		private float DugDepth(float x, float z)
		{
			float inside = -WaterDistance(x, z);
			if (inside <= 0f)
				return 0f;
			return Mathf.SmoothStep(0f, 1f, inside / bankWidth) * (waterMaxDepth + waterLevel);
		}

		// 물 자리 윤곽까지의 거리. 안쪽 음수. 원을 이어 붙인 티가 나지 않게 흔듦
		private float WaterDistance(float x, float z)
		{
			float distance = Nearest(waters, x, z);
			if (distance > bankWidth * 2f)
				return distance;
			return distance + (ForestFloor.Fractal(x * bankNoiseScale, z * bankNoiseScale, noiseSeed + 11, 2) - 0.5f) * bankNoiseStrength;
		}

		// 물과 물가. 놓을 수 없는 자리
		public bool IsWet(float x, float z) => WaterDistance(x, z) < 1f;

		private Rect WaterBounds()
		{
			float margin = bankWidth;
			float xMin = float.MaxValue;
			float zMin = float.MaxValue;
			float xMax = float.MinValue;
			float zMax = float.MinValue;
			foreach ((Vector2 center, float radius) in waters)
			{
				xMin = Mathf.Min(xMin, center.x - radius - margin);
				xMax = Mathf.Max(xMax, center.x + radius + margin);
				zMin = Mathf.Min(zMin, center.y - radius - margin);
				zMax = Mathf.Max(zMax, center.y + radius + margin);
			}
			return Rect.MinMaxRect(xMin, zMin, xMax, zMax);
		}

		// 물 둘레는 waterCell, 그 밖은 coarseCell 이하 간격으로. 둥근 지평선은 정점마다 내려서 삼각형 안은 직선으로 이어지므로,
		// 큰 판이면 휜 땅 (진짜 곡선) 위에 선 소품과 풀보다 바닥이 아래로 처져 따로 논다. 처짐은 휨 x (간격 / 2)^2
		private static List<float> Lines(float from, float denseFrom, float denseTo, float to, float step, float coarseStep)
		{
			List<float> lines = new();
			AddSpan(lines, from, denseFrom, coarseStep);
			int count = Mathf.CeilToInt((denseTo - denseFrom) / step);
			for (int i = 0; i < count; i++)
				lines.Add(denseFrom + i * step);
			AddSpan(lines, denseFrom + count * step, to, coarseStep);
			lines.Add(to);
			return lines;
		}

		// from 에서 to 앞까지 coarseStep 이하로 균등하게 쪼갠 선들. 끝점 to 는 부르는 쪽이 넣음
		private static void AddSpan(List<float> lines, float from, float to, float coarseStep)
		{
			int pieces = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / coarseStep));
			for (int i = 0; i < pieces; i++)
				lines.Add(from + (to - from) * i / pieces);
		}

		// 물 둘레는 waterCell, 나머지는 floorCell 격자
		private Mesh FloorMesh()
		{
			Rect water = WaterBounds();
			List<float> columns = Lines(paintArea.xMin, water.xMin, water.xMax, paintArea.xMax, waterCell, floorCell);
			List<float> rows = Lines(paintArea.yMin, water.yMin, water.yMax, paintArea.yMax, waterCell, floorCell);
			List<Vector3> vertices = new();
			List<Vector3> normals = new();
			List<int> triangles = new();
			foreach (float z in rows)
			{
				foreach (float x in columns)
				{
					vertices.Add(new Vector3(x, -DugDepth(x, z), z));
					float slopeX = DugDepth(x + waterCell, z) - DugDepth(x - waterCell, z);
					float slopeZ = DugDepth(x, z + waterCell) - DugDepth(x, z - waterCell);
					normals.Add(new Vector3(slopeX, waterCell * 2f, slopeZ).normalized);
				}
			}
			AddGrid(triangles, columns.Count, rows.Count, _ => true);
			Mesh mesh = new() { name = "VillageFloor", hideFlags = HideFlags.DontSave };
			mesh.SetVertices(vertices);
			mesh.SetNormals(normals);
			mesh.SetTriangles(triangles, 0);
			return mesh;
		}

		private static void AddGrid(List<int> triangles, int columns, int rows, System.Predicate<int> isUsed)
		{
			for (int row = 0; row < rows - 1; row++)
			{
				for (int column = 0; column < columns - 1; column++)
				{
					int corner = row * columns + column;
					if (isUsed(corner) == false && isUsed(corner + 1) == false && isUsed(corner + columns) == false && isUsed(corner + columns + 1) == false)
						continue;
					triangles.Add(corner);
					triangles.Add(corner + columns);
					triangles.Add(corner + columns + 1);
					triangles.Add(corner);
					triangles.Add(corner + columns + 1);
					triangles.Add(corner + 1);
				}
			}
		}

		public GameObject BuildWaterSurface(Transform parent, Material material)
		{
			Rect water = WaterBounds();
			int columns = Mathf.CeilToInt(water.width / waterCell) + 1;
			int rows = Mathf.CeilToInt(water.height / waterCell) + 1;
			List<Vector3> vertices = new();
			List<Color> colors = new();
			List<int> triangles = new();
			for (int row = 0; row < rows; row++)
			{
				for (int column = 0; column < columns; column++)
				{
					float x = water.xMin + column * waterCell;
					float z = water.yMin + row * waterCell;
					vertices.Add(new Vector3(x, -waterLevel, z));
					colors.Add(new Color((DugDepth(x, z) - waterLevel) / waterMaxDepth, 0f, 0f, 1f));
				}
			}
			AddGrid(triangles, columns, rows, index => colors[index].r > 0f);
			Mesh mesh = new() { name = "VillageWater", hideFlags = HideFlags.DontSave };
			mesh.SetVertices(vertices);
			mesh.SetColors(colors);
			mesh.SetTriangles(triangles, 0);
			generated.Add(mesh);
			GameObject surface = new("WaterSurface");
			surface.transform.SetParent(parent, false);
			surface.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer surfaceRenderer = surface.AddComponent<MeshRenderer>();
			surfaceRenderer.sharedMaterial = material;
			surfaceRenderer.shadowCastingMode = ShadowCastingMode.Off;
			return surface;
		}

		// 물가와 물 밑은 자갈 (제어 텍스처 A)
		private float BedWeight(float x, float z, float noise) =>
			1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(bedRange.x, bedRange.y, WaterDistance(x, z) + noise * 0.3f));

		public Vector3 ShorePoint(Vector3 center, float angle, float offset)
		{
			Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
			float distance = 0f;
			while (distance < paintArea.width && DugDepth(center.x + direction.x * distance, center.z + direction.y * distance) > waterLevel)
				distance += waterCell * 0.5f;
			distance += offset;
			float x = center.x + direction.x * distance;
			float z = center.z + direction.y * distance;
			return new Vector3(x, -DugDepth(x, z), z);
		}
	}
}
