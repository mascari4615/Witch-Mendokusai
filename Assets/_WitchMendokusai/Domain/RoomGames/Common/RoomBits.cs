using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>튀는 작은 조각. 무대 좌표로 던지고 바닥에서 한 번 튐</summary>
	public sealed class RoomBits
	{
		private const int LIMIT = 260;
		private const float SIZE = 0.13f;
		private const float GRAVITY = 13f;
		private const float SPREAD = 6f;
		private const float FLOOR = 0.08f;
		private const float BOUNCE = -0.4f;

		private static readonly Color[] COLORS =
		{
			new Color32(255, 224, 138, 255),
			new Color32(255, 127, 142, 255),
			new Color32(143, 227, 214, 255),
			new Color32(255, 255, 255, 255),
		};

		public const int GOLD = 0;
		public const int RED = 1;
		public const int MINT = 2;
		public const int WHITE = 3;

		private sealed class Bit
		{
			public MeshRenderer Renderer;
			public Vector3 Velocity;
			public float Left;
		}

		private readonly Transform parent;
		private readonly Mesh cube;
		private readonly Material material;
		private readonly List<Bit> live = new();
		private readonly Stack<Bit> idle = new();

		public RoomBits(Transform parent, Mesh cube, Material material)
		{
			this.parent = parent;
			this.cube = cube;
			this.material = material;
		}

		/// <summary>color 를 안 주면 색을 섞음</summary>
		public void Burst(Vector3 position, int count, int? color = null)
		{
			for (int i = 0; i < count && live.Count < LIMIT; i++)
			{
				Bit bit = idle.Count > 0 ? idle.Pop() : new Bit { Renderer = RoomShapes.AddRenderer(parent, cube, material) };
				bit.Renderer.gameObject.SetActive(true);
				bit.Renderer.transform.localScale = Vector3.one * SIZE;
				bit.Renderer.transform.localPosition = position + (Vector3.up * 0.7f);
				RoomModel.Tint(bit.Renderer, COLORS[color ?? Random.Range(0, COLORS.Length)]);
				bit.Velocity = new Vector3(Random.Range(-0.5f, 0.5f) * SPREAD, Random.Range(2f, 6f), Random.Range(-0.5f, 0.5f) * SPREAD);
				bit.Left = Random.Range(0.7f, 1.3f);
				live.Add(bit);
			}
		}

		public void Tick(float seconds)
		{
			for (int i = live.Count - 1; i >= 0; i--)
			{
				Bit bit = live[i];
				bit.Left -= seconds;
				bit.Velocity.y -= GRAVITY * seconds;
				Vector3 position = bit.Renderer.transform.localPosition + (bit.Velocity * seconds);
				if (position.y < FLOOR)
				{
					position.y = FLOOR;
					bit.Velocity.y *= BOUNCE;
				}
				bit.Renderer.transform.localPosition = position;
				if (bit.Left > 0f)
					continue;
				bit.Renderer.gameObject.SetActive(false);
				idle.Push(bit);
				live.RemoveAt(i);
			}
		}
	}
}
