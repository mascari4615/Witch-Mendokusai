using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	/// <summary>코드로 그리는 간단한 모양. 바닥 표시, 체력 막대, 날아가는 조각. 크기 1 로 만들고 부르는 쪽이 늘림</summary>
	public sealed class RoomShapes : IDisposable
	{
		private const int ROUND_SEGMENTS = 40;
		private const float SIDE_LIGHT = 0.86f;
		private const float FRONT_LIGHT = 0.72f;

		private readonly List<Mesh> meshes = new();

		public RoomShapes()
		{
			Cube = BuildCube();
			Plate = BuildFan(4, 0f, Mathf.Sqrt(0.5f), Mathf.PI / 4f);
			Disc = BuildFan(ROUND_SEGMENTS, 0f, 1f, 0f);
		}

		/// <summary>면마다 밝기가 다른 상자</summary>
		public Mesh Cube { get; }

		/// <summary>바닥에 눕힌 한 변 1 의 네모</summary>
		public Mesh Plate { get; }

		/// <summary>바닥에 눕힌 반지름 1 의 동그라미</summary>
		public Mesh Disc { get; }

		/// <summary>바닥에 눕힌 고리. 바깥 반지름 1</summary>
		public Mesh Ring(float inner) => BuildFan(ROUND_SEGMENTS, inner, 1f, 0f);

		public void Dispose()
		{
			foreach (Mesh mesh in meshes)
				UnityEngine.Object.Destroy(mesh);
			meshes.Clear();
		}

		public static MeshRenderer AddRenderer(Transform parent, Mesh mesh, Material material)
		{
			GameObject part = new("Mesh");
			part.transform.SetParent(parent, false);
			part.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			renderer.lightProbeUsage = LightProbeUsage.Off;
			renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			return renderer;
		}

		private Mesh BuildCube()
		{
			List<Vector3> positions = new();
			List<Color> colors = new();
			List<int> triangles = new();
			foreach (Vector3 normal in new[] { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.back, Vector3.forward })
			{
				Vector3 side = Mathf.Abs(normal.y) > 0f ? Vector3.right : Vector3.up;
				Vector3 other = Vector3.Cross(normal, side);
				float light = Mathf.Abs(normal.y) > 0f ? 1f : Mathf.Abs(normal.x) > 0f ? SIDE_LIGHT : FRONT_LIGHT;
				int first = positions.Count;
				positions.Add((normal - side - other) / 2f);
				positions.Add((normal + side - other) / 2f);
				positions.Add((normal + side + other) / 2f);
				positions.Add((normal - side + other) / 2f);
				for (int i = 0; i < 4; i++)
					colors.Add(new Color(light, light, light));
				triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
			}
			return Build("RoomCube", positions, colors, triangles);
		}

		private Mesh BuildFan(int segments, float inner, float outer, float turn)
		{
			List<Vector3> positions = new();
			List<Color> colors = new();
			List<int> triangles = new();
			for (int i = 0; i <= segments; i++)
			{
				float angle = turn + (Mathf.PI * 2f * i / segments);
				Vector3 direction = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
				positions.Add(direction * inner);
				positions.Add(direction * outer);
				colors.Add(Color.white);
				colors.Add(Color.white);
				if (i == segments)
					break;
				int first = i * 2;
				triangles.AddRange(new[] { first, first + 1, first + 3, first, first + 3, first + 2 });
			}
			return Build("RoomFan", positions, colors, triangles);
		}

		private Mesh Build(string name, List<Vector3> positions, List<Color> colors, List<int> triangles)
		{
			Mesh mesh = new() { name = name, hideFlags = HideFlags.DontSave };
			mesh.SetVertices(positions);
			mesh.SetUVs(0, new Vector2[positions.Count]);
			mesh.SetColors(colors);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateBounds();
			meshes.Add(mesh);
			return mesh;
		}
	}
}
