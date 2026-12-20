using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	/// <summary>
	/// 정점 색 메시를 손으로 그리는 펜. 안뜰은 한 번, 조각과 연출은 매 프레임 다시 그림.
	/// 조각마다 오브젝트를 만들고 지우는 대신 한 장을 새로 그려서, 화면이 판과 어긋날 자리가 없음
	/// </summary>
	public sealed class AugmentDefenseMeshPen
	{
		private readonly List<Vector3> vertices = new();
		private readonly List<Color> colors = new();
		private readonly List<int> triangles = new();
		private readonly List<int> lines = new();

		public void Clear()
		{
			vertices.Clear();
			colors.Clear();
			triangles.Clear();
			lines.Clear();
		}

		public void Apply(Mesh mesh)
		{
			mesh.Clear();
			mesh.indexFormat = IndexFormat.UInt32;
			mesh.SetVertices(vertices);
			mesh.SetColors(colors);
			mesh.subMeshCount = 2;
			mesh.SetTriangles(triangles, 0);
			mesh.SetIndices(lines, MeshTopology.Lines, 1);
			mesh.RecalculateBounds();
		}

		public void Quad(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth, Color color) =>
			Quad(first, second, third, fourth, color, color);

		/// <summary>앞 두 점과 뒤 두 점의 색이 다른 면</summary>
		public void Quad(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth, Color near, Color far)
		{
			int start = vertices.Count;
			Add(first, near);
			Add(second, near);
			Add(third, far);
			Add(fourth, far);
			Triangle(start, start + 1, start + 2);
			Triangle(start, start + 2, start + 3);
		}

		public void Line(Vector3 from, Vector3 to, Color color)
		{
			lines.Add(vertices.Count);
			Add(from, color);
			lines.Add(vertices.Count);
			Add(to, color);
		}

		/// <summary>바닥에 누운 네모. Rect 의 y 가 무대의 z</summary>
		public void Floor(Rect area, float height, Color color) => Quad(
			new Vector3(area.xMin, height, area.yMin), new Vector3(area.xMin, height, area.yMax),
			new Vector3(area.xMax, height, area.yMax), new Vector3(area.xMax, height, area.yMin), color);

		/// <summary>볼록한 면. 첫 점에서 부채꼴로 채움</summary>
		public void Fan(Color color, params Vector3[] points)
		{
			int start = vertices.Count;
			foreach (Vector3 point in points)
				Add(point, color);
			for (int i = 2; i < points.Length; i++)
				Triangle(start, start + i - 1, start + i);
		}

		public void Box(Bounds bounds, Func<Vector3, Color> shade, Color? outline = null)
		{
			Vector3[] bottom = Corners(bounds, bounds.min.y);
			Vector3[] top = Corners(bounds, bounds.max.y);
			Quad(top[0], top[1], top[2], top[3], shade(Vector3.up));
			Vector3[] normals = { Vector3.left, Vector3.forward, Vector3.right, Vector3.back };
			for (int i = 0; i < normals.Length; i++)
			{
				int next = (i + 1) % normals.Length;
				Quad(bottom[i], bottom[next], top[next], top[i], shade(normals[i]));
				if (outline == null)
					continue;
				Line(bottom[i], bottom[next], outline.Value);
				Line(top[i], top[next], outline.Value);
				Line(bottom[i], top[i], outline.Value);
			}
		}

		/// <summary>좌우로 긴 맞배지붕. 자리의 높이는 처마</summary>
		public void Gable(Vector3 eave, Vector3 size, Func<Vector3, Color> shade, Color outline)
		{
			Vector3 half = size / 2f;
			Vector3 ridgeLeft = eave + new Vector3(-half.x, size.y, 0f);
			Vector3 ridgeRight = eave + new Vector3(half.x, size.y, 0f);
			Vector3 frontLeft = eave + new Vector3(-half.x, 0f, -half.z);
			Vector3 frontRight = eave + new Vector3(half.x, 0f, -half.z);
			Vector3 backLeft = eave + new Vector3(-half.x, 0f, half.z);
			Vector3 backRight = eave + new Vector3(half.x, 0f, half.z);
			Quad(frontLeft, ridgeLeft, ridgeRight, frontRight, shade(new Vector3(0f, half.z, -size.y).normalized));
			Quad(backRight, ridgeRight, ridgeLeft, backLeft, shade(new Vector3(0f, half.z, size.y).normalized));
			Fan(shade(Vector3.left), backLeft, ridgeLeft, frontLeft);
			Fan(shade(Vector3.right), frontRight, ridgeRight, backRight);
			Line(frontLeft, frontRight, outline);
			Line(ridgeLeft, ridgeRight, outline);
			Line(backLeft, backRight, outline);
		}

		public void Prism(Vector3 bottom, float bottomRadius, float topRadius, float height, int sides, Func<Vector3, Color> shade)
		{
			Vector3 up = Vector3.up * height;
			Vector3[] cap = new Vector3[sides];
			for (int i = 0; i < sides; i++)
			{
				Vector3 here = Around(i, sides);
				Vector3 next = Around(i + 1, sides);
				cap[i] = bottom + up + (here * topRadius);
				Quad(bottom + (here * bottomRadius), bottom + (next * bottomRadius), bottom + up + (next * topRadius), cap[i], shade((here + next).normalized));
			}
			Fan(shade(Vector3.up), cap);
		}

		/// <summary>위아래로 뾰족한 네모 보석</summary>
		public void Gem(Vector3 center, float radius, float height, Func<Vector3, Color> shade)
		{
			const int SIDES = 4;
			for (int i = 0; i < SIDES; i++)
			{
				Vector3 here = Around(i, SIDES);
				Vector3 next = Around(i + 1, SIDES);
				Vector3 outward = (here + next).normalized;
				Fan(shade((outward + (Vector3.up * 2f)).normalized), center + (here * radius), center + (Vector3.up * height), center + (next * radius));
				Fan(shade((outward + Vector3.down).normalized), center + (next * radius), center + (Vector3.down * height), center + (here * radius));
			}
		}

		public void Disk(Vector3 center, float radius, int sides, Color inner, Color outer) => Ring(center, 0f, radius, sides, inner, outer);

		/// <summary>바닥에 누운 고리. 안팎 색이 달라 가장자리를 흐릴 수 있음</summary>
		public void Ring(Vector3 center, float innerRadius, float outerRadius, int sides, Color inner, Color outer) =>
			Arc(center, innerRadius, outerRadius, 0f, Mathf.PI * 2f, sides, inner, outer);

		/// <summary>고리의 일부. 각은 라디안, 0 이 오른쪽이고 무대 뒤로 돎</summary>
		public void Arc(Vector3 center, float innerRadius, float outerRadius, float fromAngle, float sweep, int segments, Color inner, Color outer)
		{
			for (int i = 0; i < segments; i++)
			{
				Vector3 here = Direction(fromAngle + (sweep * i / segments));
				Vector3 next = Direction(fromAngle + (sweep * (i + 1) / segments));
				Quad(center + (here * innerRadius), center + (next * innerRadius), center + (next * outerRadius), center + (here * outerRadius), inner, outer);
			}
		}

		/// <summary>카메라를 보는 띠. 양 끝 굵기와 색이 다름</summary>
		public void Ribbon(Vector3 from, Vector3 to, float fromWidth, float toWidth, Color fromColor, Color toColor, Vector3 view)
		{
			Vector3 side = Vector3.Cross(to - from, view).normalized / 2f;
			Quad(from - (side * fromWidth), from + (side * fromWidth), to + (side * toWidth), to - (side * toWidth), fromColor, toColor);
		}

		/// <summary>카메라를 보는 네모</summary>
		public void Billboard(Vector3 center, Vector2 size, Color color, Quaternion facing)
		{
			Vector3 right = facing * Vector3.right * (size.x / 2f);
			Vector3 up = facing * Vector3.up * (size.y / 2f);
			Quad(center - right - up, center - right + up, center + right + up, center + right - up, color);
		}

		public static Vector3 Direction(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

		private static Vector3 Around(int index, int sides) => Direction(Mathf.PI * 2f * index / sides);

		private static Vector3[] Corners(Bounds bounds, float height) => new[]
		{
			new Vector3(bounds.min.x, height, bounds.min.z), new Vector3(bounds.min.x, height, bounds.max.z),
			new Vector3(bounds.max.x, height, bounds.max.z), new Vector3(bounds.max.x, height, bounds.min.z),
		};

		// 정점 색은 색 공간 변환을 안 거침. 여기서 한 번에
		private void Add(Vector3 position, Color color)
		{
			vertices.Add(position);
			colors.Add(color.linear);
		}

		private void Triangle(int first, int second, int third)
		{
			triangles.Add(first);
			triangles.Add(second);
			triangles.Add(third);
		}
	}
}
