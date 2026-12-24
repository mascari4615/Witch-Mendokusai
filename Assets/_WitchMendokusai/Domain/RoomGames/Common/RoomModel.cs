using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>무대에 선 모형 하나. 움직이는 부분은 이름으로 찾음 (머리, 팔, 돌아가는 판)</summary>
	public sealed class RoomModel
	{
		private static readonly int TINT = Shader.PropertyToID("_Tint");
		private static MaterialPropertyBlock block;

		private readonly Dictionary<string, Transform> nodes = new();
		private readonly Renderer[] renderers;

		public RoomModel(Transform[] parts)
		{
			Root = parts[0];
			for (int i = 1; i < parts.Length; i++)
				nodes.Add(parts[i].name, parts[i]);
			renderers = Root.GetComponentsInChildren<Renderer>();
		}

		public Transform Root { get; }

		public bool TryGetNode(string name, out Transform node) => nodes.TryGetValue(name, out node);

		/// <summary>통째로 곱하는 색. 감마 값</summary>
		public void SetTint(Color color)
		{
			foreach (Renderer renderer in renderers)
				Tint(renderer, color);
		}

		public void Destroy() => Object.Destroy(Root.gameObject);

		public static void Tint(Renderer renderer, Color color)
		{
			block ??= new MaterialPropertyBlock();
			block.Clear();
			block.SetVector(TINT, color);
			renderer.SetPropertyBlock(block);
		}
	}
}
