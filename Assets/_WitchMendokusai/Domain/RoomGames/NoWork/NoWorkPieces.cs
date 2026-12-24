using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	/// <summary>튀는 조각. 모니터에서 방 안쪽으로, 상자와 바닥에서 사방으로</summary>
	public sealed class NoWorkPieces : IDisposable
	{
		private const int LIMIT = 240;
		private const float SIZE = 0.13f;
		private const float GRAVITY = 11f;
		private const float FLOOR = 0.08f;
		private const float BOUNCE = -0.4f;
		private const float DRAG = 0.7f;

		public static readonly Color32 GOLD = new(255, 224, 138, 255);
		public static readonly Color32 RED = new(255, 127, 142, 255);
		public static readonly Color32 MINT = new(143, 227, 214, 255);
		public static readonly Color32 WHITE = new(255, 255, 255, 255);
		public static readonly Color32 WATER = new(143, 211, 238, 255);
		public static readonly Color32 FOOD = new(217, 138, 74, 255);

		private static readonly Color32[] MIXED = { GOLD, RED, MINT, WHITE };
		private static readonly Vector3 MONITOR_FACE = new(-4f, 2.4f, 0f);

		private struct Piece
		{
			public Vector3 Position;
			public Vector3 Velocity;
			public Color32 Color;
			public float Left;
		}

		private readonly NoWorkSpecks specks;
		private readonly List<Piece> pieces = new(LIMIT);

		public NoWorkPieces(Transform room, Material material, float pitch) => specks = new NoWorkSpecks(room, LIMIT, material, pitch);

		public int Count => pieces.Count;

		/// <summary>색을 안 주면 섞음</summary>
		public void FromMonitor(float depth, int count, Color32? color = null)
		{
			Vector3 from = new(MONITOR_FACE.x, MONITOR_FACE.y, depth);
			for (int i = 0; i < count; i++)
				Throw(from, new Vector3(Random.Range(1f, 5f), Random.Range(3f, 7f), Random.Range(-2.5f, 2.5f)), 2.2f, color);
		}

		public void FromParcel(Vector3 position)
		{
			for (int i = 0; i < 40; i++)
				Throw(position + (Vector3.up * 0.6f), new Vector3(Random.Range(-3f, 3f), Random.Range(3f, 8f), Random.Range(-3f, 3f)), 1.8f, null);
		}

		/// <summary>산 물건이 바닥에 닿은 순간</summary>
		public void FromLanding(Vector3 position)
		{
			for (int i = 0; i < 26; i++)
				Throw(new Vector3(position.x, 0.4f, position.z), new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(2f, 6f), Random.Range(-3.5f, 3.5f)), 1.3f, null);
		}

		/// <summary>김, 물방울, 먹이처럼 그 자리에서 살짝</summary>
		public void Puff(Vector3 position, int count, Color32 color)
		{
			for (int i = 0; i < count; i++)
				Throw(position, new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0f, 1.2f), Random.Range(-0.8f, 0.8f)), 0.9f, color);
		}

		public void Tick(float seconds)
		{
			specks.Begin();
			for (int i = pieces.Count - 1; i >= 0; i--)
			{
				Piece piece = pieces[i];
				piece.Left -= seconds;
				if (piece.Left < 0f)
				{
					pieces.RemoveAt(i);
					continue;
				}
				piece.Velocity.y -= GRAVITY * seconds;
				piece.Position += piece.Velocity * seconds;
				if (piece.Position.y < FLOOR)
				{
					piece.Position.y = FLOOR;
					piece.Velocity = new Vector3(piece.Velocity.x * DRAG, piece.Velocity.y * BOUNCE, piece.Velocity.z * DRAG);
				}
				pieces[i] = piece;
				specks.Add(piece.Position, SIZE, SIZE, piece.Color);
			}
			specks.End();
		}

		public void Dispose() => specks.Dispose();

		private void Throw(Vector3 position, Vector3 velocity, float seconds, Color32? color)
		{
			if (pieces.Count >= LIMIT)
				return;
			pieces.Add(new Piece { Position = position, Velocity = velocity, Color = color ?? NoWorkRig.Pick(MIXED), Left = seconds });
		}
	}
}
