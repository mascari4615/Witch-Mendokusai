using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 중심선과 반지름 목록으로 관 메시를 만드는 일. 고리를 이어 붙이고 양 끝은 둥글게 막음. 매 프레임 같은 메시를 다시 채움 (버퍼 재사용)
	/// - 고리 방향은 이전 고리에서 비틀림 없이 옮겨 (평행 이동) 관이 꼬이지 않음
	/// </summary>
	public sealed class TubeMeshBuilder
	{
		// 끝 마개가 관 반지름의 이 비율만큼 튀어나옴 (둥근 끝)
		private static readonly float CAP_LENGTH_RATIO = 0.8f;
		// 접선 길이의 제곱이 이보다 작으면 방향 없음으로 봄 (NaN 막이, 조정값 아님)
		private static readonly float MIN_SQUARE_LENGTH = 0.00000001f;

		private readonly List<Vector3> vertices = new();
		private readonly List<Vector3> normals = new();
		private readonly List<int> triangles = new();

		/// <summary> center 의 각 점에 고리 하나, radii 는 점마다 반지름. sides 는 고리 둘레 분할 수 (3 이상) </summary>
		public void Build(Mesh mesh, IReadOnlyList<Vector3> center, IReadOnlyList<float> radii, int sides)
		{
			vertices.Clear();
			normals.Clear();
			triangles.Clear();
			int count = center.Count;
			if (count >= 2 && sides >= 3)
			{
				Vector3 previousNormal = Vector3.zero;
				for (int i = 0; i < count; i++)
				{
					Vector3 tangent = Tangent(center, i);
					Vector3 normal = Frame(tangent, previousNormal);
					previousNormal = normal;
					Vector3 binormal = Vector3.Cross(tangent, normal);
					for (int side = 0; side < sides; side++)
					{
						float angle = side * Mathf.PI * 2f / sides;
						Vector3 outward = normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);
						vertices.Add(center[i] + outward * radii[i]);
						normals.Add(outward);
					}
				}
				for (int ring = 0; ring < count - 1; ring++)
				{
					for (int side = 0; side < sides; side++)
					{
						int next = (side + 1) % sides;
						int a = ring * sides + side;
						int b = ring * sides + next;
						int c = (ring + 1) * sides + side;
						int d = (ring + 1) * sides + next;
						triangles.Add(a);
						triangles.Add(c);
						triangles.Add(b);
						triangles.Add(b);
						triangles.Add(c);
						triangles.Add(d);
					}
				}
				AddCap(center, radii, sides, 0, -1f);
				AddCap(center, radii, sides, count - 1, 1f);
			}
			mesh.Clear();
			mesh.SetVertices(vertices);
			mesh.SetNormals(normals);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateBounds();
		}

		// direction 1 이면 끝쪽, -1 이면 뿌리쪽으로 튀어나온 점에 모으는 부채꼴
		private void AddCap(IReadOnlyList<Vector3> center, IReadOnlyList<float> radii, int sides, int ringIndex, float direction)
		{
			Vector3 tangent = Tangent(center, ringIndex);
			int apex = vertices.Count;
			vertices.Add(center[ringIndex] + tangent * (direction * radii[ringIndex] * CAP_LENGTH_RATIO));
			normals.Add(tangent * direction);
			for (int side = 0; side < sides; side++)
			{
				int next = (side + 1) % sides;
				int a = ringIndex * sides + side;
				int b = ringIndex * sides + next;
				if (direction > 0f)
				{
					triangles.Add(a);
					triangles.Add(apex);
					triangles.Add(b);
				}
				else
				{
					triangles.Add(a);
					triangles.Add(b);
					triangles.Add(apex);
				}
			}
		}

		private static Vector3 Tangent(IReadOnlyList<Vector3> center, int index)
		{
			int last = center.Count - 1;
			Vector3 delta = center[Mathf.Min(index + 1, last)] - center[Mathf.Max(index - 1, 0)];
			return delta.sqrMagnitude < MIN_SQUARE_LENGTH ? Vector3.up : delta.normalized;
		}

		// 이전 고리의 법선을 새 접선에 수직이 되게 투영해 옮김. 첫 고리는 접선과 가장 안 겹치는 축에서 시작
		private static Vector3 Frame(Vector3 tangent, Vector3 previousNormal)
		{
			Vector3 reference = previousNormal.sqrMagnitude < MIN_SQUARE_LENGTH
				? (Mathf.Abs(tangent.y) < 0.9f ? Vector3.up : Vector3.right)
				: previousNormal;
			Vector3 projected = reference - tangent * Vector3.Dot(reference, tangent);
			return projected.sqrMagnitude < MIN_SQUARE_LENGTH ? Vector3.Cross(tangent, Vector3.right).normalized : projected.normalized;
		}
	}
}
