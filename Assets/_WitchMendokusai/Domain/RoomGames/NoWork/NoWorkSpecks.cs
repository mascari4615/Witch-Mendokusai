using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>카메라를 보는 작은 네모 여럿을 메시 하나로. 매 프레임 Begin, Add, End 로 다시 채움</summary>
	public sealed class NoWorkSpecks : IDisposable
	{
		private const int CORNERS = 4;
		private const float REACH = 200f;

		private readonly Mesh mesh;
		private readonly Vector3[] positions;
		private readonly Color32[] colors;
		private readonly Vector3 right;
		private readonly Vector3 up;
		private int count;

		public NoWorkSpecks(Transform parent, int capacity, Material material, float pitch)
		{
			positions = new Vector3[capacity * CORNERS];
			colors = new Color32[capacity * CORNERS];
			right = parent.InverseTransformDirection(Vector3.right).normalized / 2f;
			up = parent.InverseTransformDirection(Quaternion.Euler(pitch, 0f, 0f) * Vector3.up).normalized / 2f;
			int[] triangles = new int[capacity * 6];
			for (int i = 0; i < capacity; i++)
			{
				int first = i * CORNERS;
				int index = i * 6;
				triangles[index] = first;
				triangles[index + 1] = first + 1;
				triangles[index + 2] = first + 2;
				triangles[index + 3] = first;
				triangles[index + 4] = first + 2;
				triangles[index + 5] = first + 3;
			}
			mesh = new Mesh { name = "NoWorkSpecks", hideFlags = HideFlags.DontSave };
			mesh.MarkDynamic();
			mesh.vertices = positions;
			mesh.uv = new Vector2[positions.Length];
			mesh.colors32 = colors;
			mesh.triangles = triangles;
			mesh.bounds = new Bounds(Vector3.zero, Vector3.one * REACH);
			RoomShapes.AddRenderer(parent, mesh, material);
		}

		public void Begin() => count = 0;

		public void Add(Vector3 position, float width, float height, Color32 color)
		{
			int first = count * CORNERS;
			Vector3 side = right * width;
			Vector3 rise = up * height;
			positions[first] = position - side - rise;
			positions[first + 1] = position - side + rise;
			positions[first + 2] = position + side + rise;
			positions[first + 3] = position + side - rise;
			for (int i = 0; i < CORNERS; i++)
				colors[first + i] = color;
			count++;
		}

		public void End()
		{
			int used = count * CORNERS;
			Array.Clear(positions, used, positions.Length - used);
			mesh.vertices = positions;
			mesh.colors32 = colors;
		}

		public void Dispose() => UnityEngine.Object.Destroy(mesh);
	}
}
