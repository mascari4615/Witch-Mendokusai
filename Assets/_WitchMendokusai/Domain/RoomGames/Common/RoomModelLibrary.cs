using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 방 놀이의 모형 묶음 (RoomModels.bytes). 처음에는 이름과 자리만 훑고, 메시는 쓰는 순간에 지음.
	/// 메시는 여기가 주인이라 놀이를 닫을 때 Dispose 로 한꺼번에 지움
	/// </summary>
	public sealed class RoomModelLibrary : IDisposable
	{
		private const int MAGIC = 0x31474D52;
		private const int TRANSFORM_BYTES = sizeof(float) * 10;

		[StructLayout(LayoutKind.Sequential)]
		private readonly struct PackedVertex
		{
			public readonly Vector3 Position;
			public readonly Vector2 Uv;
			public readonly Color32 Color;
		}

		private sealed class Node
		{
			public string Name;
			public int Parent;
			public Vector3 Position;
			public Quaternion Rotation;
			public Vector3 Scale;
			public Mesh Solid;
			public Mesh Glass;
		}

		private readonly byte[] bytes;
		private readonly Material solid;
		private readonly Material glass;
		private readonly Dictionary<string, int> offsets = new();
		private readonly Dictionary<string, List<Node>> models = new();
		private int cursor;

		public RoomModelLibrary(TextAsset asset, Material solid, Material glass)
		{
			bytes = asset.bytes;
			this.solid = solid;
			this.glass = glass;
			if (ReadInt() != MAGIC)
				throw new InvalidDataException($"{asset.name} 은 방 놀이 모형 파일이 아님");
			int count = ReadInt();
			for (int i = 0; i < count; i++)
			{
				string name = ReadText();
				offsets.Add(name, cursor);
				SkipNodes();
			}
		}

		public bool Has(string name) => offsets.ContainsKey(name);

		public RoomModel Create(string name, Transform parent)
		{
			List<Node> nodes = NodesOf(name);
			Transform[] made = new Transform[nodes.Count];
			for (int i = 0; i < nodes.Count; i++)
			{
				Node node = nodes[i];
				Transform transform = new GameObject(i == 0 ? name : node.Name).transform;
				transform.SetParent(node.Parent < 0 ? parent : made[node.Parent], false);
				transform.localPosition = node.Position;
				transform.localRotation = node.Rotation;
				transform.localScale = node.Scale;
				AddRenderer(transform, node.Solid, solid);
				AddRenderer(transform, node.Glass, glass);
				made[i] = transform;
			}
			return new RoomModel(made);
		}

		public void Dispose()
		{
			foreach (List<Node> nodes in models.Values)
			{
				foreach (Node node in nodes)
				{
					UnityEngine.Object.Destroy(node.Solid);
					UnityEngine.Object.Destroy(node.Glass);
				}
			}
			models.Clear();
		}

		private static void AddRenderer(Transform parent, Mesh mesh, Material material)
		{
			if (mesh == null)
				return;
			RoomShapes.AddRenderer(parent, mesh, material);
		}

		private List<Node> NodesOf(string name)
		{
			if (models.TryGetValue(name, out List<Node> nodes))
				return nodes;
			if (offsets.TryGetValue(name, out int offset) == false)
				throw new KeyNotFoundException($"방 놀이 모형에 없는 이름, {name}");
			cursor = offset;
			int count = ReadInt();
			nodes = new List<Node>(count);
			for (int i = 0; i < count; i++)
			{
				Node node = new()
				{
					Name = ReadText(),
					Parent = ReadInt(),
					Position = ReadVector(),
					Rotation = new Quaternion(ReadFloat(), ReadFloat(), ReadFloat(), ReadFloat()),
					Scale = ReadVector(),
				};
				node.Solid = ReadMesh(name);
				node.Glass = ReadMesh(name);
				nodes.Add(node);
			}
			models.Add(name, nodes);
			return nodes;
		}

		private Mesh ReadMesh(string name)
		{
			int vertexCount = ReadInt();
			ReadOnlySpan<PackedVertex> packed = MemoryMarshal.Cast<byte, PackedVertex>(Take(vertexCount * Marshal.SizeOf<PackedVertex>()));
			int indexCount = ReadInt();
			ushort[] indices = MemoryMarshal.Cast<byte, ushort>(Take(indexCount * sizeof(ushort))).ToArray();
			if (vertexCount == 0)
				return null;

			Vector3[] positions = new Vector3[vertexCount];
			Vector2[] uvs = new Vector2[vertexCount];
			Color32[] colors = new Color32[vertexCount];
			for (int i = 0; i < vertexCount; i++)
			{
				positions[i] = packed[i].Position;
				uvs[i] = packed[i].Uv;
				colors[i] = packed[i].Color;
			}
			Mesh mesh = new() { name = name, hideFlags = HideFlags.DontSave };
			mesh.SetVertices(positions);
			mesh.SetUVs(0, uvs);
			mesh.SetColors(colors);
			mesh.SetTriangles(indices, 0);
			mesh.UploadMeshData(true);
			return mesh;
		}

		private void SkipNodes()
		{
			int count = ReadInt();
			for (int i = 0; i < count; i++)
			{
				Take(ReadInt());
				ReadInt();
				Take(TRANSFORM_BYTES);
				for (int part = 0; part < 2; part++)
				{
					Take(ReadInt() * Marshal.SizeOf<PackedVertex>());
					Take(ReadInt() * sizeof(ushort));
				}
			}
		}

		private ReadOnlySpan<byte> Take(int length)
		{
			ReadOnlySpan<byte> taken = new(bytes, cursor, length);
			cursor += length;
			return taken;
		}

		private int ReadInt() => MemoryMarshal.Read<int>(Take(sizeof(int)));
		private float ReadFloat() => MemoryMarshal.Read<float>(Take(sizeof(float)));
		private Vector3 ReadVector() => new(ReadFloat(), ReadFloat(), ReadFloat());
		private string ReadText() => Encoding.UTF8.GetString(Take(ReadInt()));
	}
}
