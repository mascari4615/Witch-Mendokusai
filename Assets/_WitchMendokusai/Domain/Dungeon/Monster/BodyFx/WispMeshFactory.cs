using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 위스프 몸의 모양 값. 몸은 아래가 둥근 덩이 (몸통) 이고 그 위로 가늘어지는 꼬리 한 가닥이 곡선 길이를 따라 올라가다 한쪽으로 말려 내려오는 갈고리 불꽃
	// 꼬리 중심선은 몸통 중심에서 시작하는 3차 베지어 곡선 (XY 평면). 좌표는 몸 로컬, 높이는 맨 아래 기준 절대값 (m)
	[Serializable]
	public struct WispShape
	{
		[Min(0.05f), Tooltip("몸통 반지름 (m). 몸통 중심은 높이 = 이 값 (맨 아래가 피벗)")] public float BulbRadius;
		[Min(0.2f), Tooltip("어깨 (몸통에서 꼬리로 가늘어지는 구간) 곡선 지수. 클수록 어깨가 빨리 좁아진다")] public float TailPower;
		[Range(0.1f, 0.9f), Tooltip("어깨가 끝나는 곳 (꼬리 곡선 진행도 0..1). 이 뒤로는 꼬리 굵기가 거의 일정")] public float ShoulderEnd;
		[Min(0.01f), Tooltip("어깨 뒤 꼬리의 반지름 (m). 끝으로 갈수록 절반까지 가늘어짐")] public float TailRadius;
		[Range(0.02f, 0.5f), Tooltip("꼬리 끝을 둥글게 닫는 구간 길이 (진행도 비율). 클수록 끝이 뭉툭")] public float TipCap;
		[Tooltip("꼬리 중심선 제어점 1 (x, 높이). 몸통 중심 바로 위에 두면 꼬리가 곧게 오른다")] public Vector2 HookControl1;
		[Tooltip("꼬리 중심선 제어점 2 (x, 높이). 꼬리가 휘는 쪽 위에 두면 위로 솟은 뒤 휘어 넘어간다")] public Vector2 HookControl2;
		[Tooltip("꼬리 끝점 (x, 높이). 최고점보다 낮으면 끝이 말려 내려온다. 앞 (+Z) 이 카메라를 보면 -X 가 화면 오른쪽")] public Vector2 HookEnd;
		[Min(3), Tooltip("둘레 분할 수")] public int Segments;
		[Min(2), Tooltip("몸통 아래 반구 고리 수")] public int BulbRings;
		[Min(4), Tooltip("꼬리 고리 수")] public int TailRings;

		public static WispShape Default => new WispShape
		{
			// 2D 별빛 위스프 (StarWisp.png 39x48) 를 재어 옮긴 값: 몸통이 키의 약 76%, 꼬리는 곧게 오르다 정점 (키 1.0) 에서 오른쪽으로 넘어가 끝이 오른쪽 아래를 향함
			BulbRadius = 0.42f,
			TailPower = 1.4f,
			ShoulderEnd = 0.48f,
			TailRadius = 0.095f,
			TipCap = 0.12f,
			HookControl1 = new Vector2(-0.01f, 0.7f),
			HookControl2 = new Vector2(-0.1f, 1.12f),
			HookEnd = new Vector2(-0.3f, 0.9f),
			Segments = 24,
			BulbRings = 8,
			TailRings = 22,
		};

		public float BulbCenterHeight => BulbRadius;
	}

	// 별빛 위스프 몸 메시를 코드로 만듦. 몸통 아래 반구와 꼬리를 하나의 고리 격자로: 고리마다 (중심, 반지름, 접선) 을 정하고 접선에 수직인 원을 둘레로 그림
	// - 피벗은 맨 아래 (y 가 0), 앞은 +Z, 몸통 중심은 (0, BulbRadius, 0)
	// - 눈, 별, 빛 모양은 메시에 없고 셰이더 (WM/Wisp Glow) 가 몸통 중심 기준 방향으로 그림
	public static class WispMeshFactory
	{
		public static Mesh Build(WispShape shape)
		{
			int ringCount = shape.BulbRings + shape.TailRings + 1;
			int columns = shape.Segments + 1;
			Vector2[] centers = new Vector2[ringCount];
			float[] radii = new float[ringCount];
			FillRings(shape, centers, radii);

			Vector3[] vertices = new Vector3[ringCount * columns];
			Vector3[] normals = new Vector3[ringCount * columns];
			Vector2[] uvs = new Vector2[ringCount * columns];
			for (int ring = 0; ring < ringCount; ring++)
			{
				Vector2 tangent = TangentAt(centers, ring);
				Vector2 side = new Vector2(tangent.y, -tangent.x);
				// 이웃 고리 사이 반지름 변화율 (중심선 길이당). 극에서는 한쪽 차분이라 법선이 축 방향으로 향함
				int previous = Mathf.Max(ring - 1, 0);
				int next = Mathf.Min(ring + 1, ringCount - 1);
				float slope = (radii[next] - radii[previous]) / Mathf.Max((centers[next] - centers[previous]).magnitude, 1e-6f);
				for (int column = 0; column < columns; column++)
				{
					float around = (float)column / shape.Segments * Mathf.PI * 2f;
					Vector3 direction = new Vector3(side.x * Mathf.Sin(around), side.y * Mathf.Sin(around), Mathf.Cos(around));
					int index = ring * columns + column;
					vertices[index] = new Vector3(centers[ring].x, centers[ring].y, 0f) + direction * radii[ring];
					normals[index] = (direction - slope * new Vector3(tangent.x, tangent.y, 0f)).normalized;
					uvs[index] = new Vector2((float)column / shape.Segments, (float)ring / (ringCount - 1));
				}
			}

			int[] triangles = new int[(ringCount - 1) * shape.Segments * 6];
			int write = 0;
			for (int ring = 0; ring < ringCount - 1; ring++)
			{
				for (int column = 0; column < shape.Segments; column++)
				{
					int lowerLeft = ring * columns + column;
					int lowerRight = lowerLeft + 1;
					int upperLeft = lowerLeft + columns;
					int upperRight = upperLeft + 1;
					triangles[write++] = lowerLeft;
					triangles[write++] = lowerRight;
					triangles[write++] = upperLeft;
					triangles[write++] = lowerRight;
					triangles[write++] = upperRight;
					triangles[write++] = upperLeft;
				}
			}

			Mesh mesh = new Mesh { name = "WispBody" };
			mesh.vertices = vertices;
			mesh.normals = normals;
			mesh.uv = uvs;
			mesh.triangles = triangles;
			mesh.RecalculateBounds();
			return mesh;
		}

		// 이웃 고리 중심을 잇는 방향 (중심선 접선). 극은 한쪽 차분
		private static Vector2 TangentAt(Vector2[] centers, int ring)
		{
			int previous = Mathf.Max(ring - 1, 0);
			int next = Mathf.Min(ring + 1, centers.Length - 1);
			return (centers[next] - centers[previous]).normalized;
		}

		// 맨 아래 (반지름 0) 에서 몸통 중심까지는 반구, 중심에서 꼬리 끝까지는 베지어 중심선 위의 고리. 꼬리 반지름은 TailRadiusAt
		private static void FillRings(WispShape shape, Vector2[] centers, float[] radii)
		{
			for (int ring = 0; ring <= shape.BulbRings; ring++)
			{
				float angle = (float)ring / shape.BulbRings * Mathf.PI * 0.5f - Mathf.PI * 0.5f;
				centers[ring] = new Vector2(0f, shape.BulbCenterHeight + shape.BulbRadius * Mathf.Sin(angle));
				radii[ring] = shape.BulbRadius * Mathf.Cos(angle);
			}
			// 맨 아래 극은 반지름이 정확히 0 이어야 닫힘 (코사인 부동소수 오차 제거)
			radii[0] = 0f;
			Vector2 start = new Vector2(0f, shape.BulbCenterHeight);
			for (int tail = 1; tail <= shape.TailRings; tail++)
			{
				float progress = (float)tail / shape.TailRings;
				int ring = shape.BulbRings + tail;
				centers[ring] = Bezier(start, shape.HookControl1, shape.HookControl2, shape.HookEnd, progress);
				radii[ring] = TailRadiusAt(shape, progress);
			}
			// 꼬리 끝도 정확히 0 (코사인 오차)
			radii[radii.Length - 1] = 0f;
		}

		// 어깨: 몸통 반지름에서 꼬리 반지름까지 코사인 곡선 (몸통 중심에서 기울기 0). 그 뒤 끝까지 절반으로 가늘어지고, 끝 구간은 둥근 모자로 닫힘
		private static float TailRadiusAt(WispShape shape, float progress)
		{
			// 진행도가 어깨 끝이면 코사인이 -4e-8 쯤 음수가 되어 거듭제곱이 NaN 이 되므로 0 으로 자름
			float shoulder = Mathf.Max(0f, Mathf.Cos(Mathf.Min(progress / shape.ShoulderEnd, 1f) * Mathf.PI * 0.5f));
			float radius = shape.TailRadius + (shape.BulbRadius - shape.TailRadius) * Mathf.Pow(shoulder, shape.TailPower);
			radius *= 1f - 0.5f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shape.ShoulderEnd, 1f, progress));
			float capStart = 1f - shape.TipCap;
			if (progress > capStart)
			{
				float cap = (progress - capStart) / shape.TipCap;
				radius *= Mathf.Sqrt(Mathf.Max(0f, 1f - cap * cap));
			}
			return radius;
		}

		private static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
		{
			float u = 1f - t;
			return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
		}
	}
}
