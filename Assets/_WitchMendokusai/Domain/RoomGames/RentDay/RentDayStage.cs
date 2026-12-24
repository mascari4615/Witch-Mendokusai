using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>집 한 채와 그 안의 물건들</summary>
	public sealed class RentDayStage
	{
		private const int HOUSE_ART_COUNT = 6;
		private const float DROP_GAP = 0.05f;
		private const float SCATTER_GAP = 0.045f;
		private const float LANDING_SHAKE = 0.06f;
		private static readonly Bounds BODY = new(new Vector3(0f, 0.95f, 0f), new Vector3(1.5f, 1.9f, 1.5f));
		private static readonly Vector3 LABEL_OFFSET = new(0f, 0.15f, -0.55f);

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly Transform root;
		private readonly List<RentDayActor> actors = new();
		private RoomModel house;

		public RentDayStage(RoomGameContext context, RentDayContent content, RoomLabels labels)
		{
			this.context = context;
			this.content = content;
			Labels = labels;
			root = context.Stage;
			Floor = new RentDayFloor(context.Settings.RentDayLook, root, context.Shapes, context.Settings.Overlay, content);
			Bits = new RoomBits(root, context.Shapes.Cube, context.Settings.Plain);
		}

		public RentDayFloor Floor { get; }
		public RoomBits Bits { get; }
		public RoomLabels Labels { get; }

		/// <summary>화면을 흔드는 세기. 저절로 줄어듦</summary>
		public float Shake { get; set; }
		public IReadOnlyList<RentDayActor> Actors => actors;

		public void ShowHouse(int number)
		{
			house?.Destroy();
			house = context.Models.Create($"house/{number % HOUSE_ART_COUNT}", root);
		}

		public RentDayActor ActorOf(RentDayPiece piece) => actors.Find(actor => actor.Piece == piece && actor.IsLeaving == false);

		/// <summary>손으로 놓는 방. 보관함에 간 것은 사라지고 새로 놓인 것은 떨어짐</summary>
		public void Sync(RentDayRun run)
		{
			foreach (RentDayActor actor in actors)
			{
				if (actor.IsLeaving == false && (actor.Piece.IsPlaced == false || run.Pieces.Contains(actor.Piece) == false))
					Leave(actor);
			}
			int added = 0;
			foreach (RentDayPiece piece in run.Pieces.Where(piece => piece.IsPlaced))
			{
				RentDayActor actor = ActorOf(piece);
				if (actor == null)
					Add(piece, piece.Place, DROP_GAP * added++);
				else
					actor.MoveTo(piece.Place, Floor.PositionOf(piece.Place));
			}
		}

		/// <summary>떨어지는 방. 전날 것을 치우고 그날 칸대로 쏟음</summary>
		public void Scatter(IReadOnlyList<RentDayCell> cells)
		{
			foreach (RentDayActor actor in actors)
				Leave(actor);
			for (int i = 0; i < cells.Count; i++)
				Add(cells[i].Piece, cells[i].Index, context.Settings.RentDayLook.ScatterDelay + (SCATTER_GAP * i));
		}

		/// <summary>떨어지는 방을 막 열었을 때 비어 보이지 않게 아무 데나 놓음. 규칙의 난수는 안 씀</summary>
		public void Decorate(RentDayRun run)
		{
			List<int> cells = Enumerable.Range(0, content.Rules.CellCount).OrderBy(_ => UnityEngine.Random.value).ToList();
			for (int i = 0; i < Math.Min(cells.Count, run.Pieces.Count); i++)
				Add(run.Pieces[i], cells[i], DROP_GAP * i);
		}

		public void Clear()
		{
			foreach (RentDayActor actor in actors)
			{
				DropLabel(actor);
				actor.Destroy();
			}
			actors.Clear();
		}

		public void Leave(RentDayActor actor)
		{
			DropLabel(actor);
			actor.Shrink();
		}

		public void SetValue(RentDayActor actor, double value)
		{
			string text = $"{value:N0}";
			string look = value < 0d ? "bad" : value >= 100d ? "hot" : value >= 30d ? "mid" : string.Empty;
			if (actor.Label == null)
				actor.Label = Labels.Add(text, actor.Position + LABEL_OFFSET, look);
			else
				RoomLabels.Set(actor.Label, text, look);
		}

		public void DropLabel(RentDayActor actor)
		{
			if (actor.Label == null)
				return;
			Labels.Remove(actor.Label);
			actor.Label = null;
		}

		public void DropLabels()
		{
			foreach (RentDayActor actor in actors)
				DropLabel(actor);
		}

		public void Float(RentDayActor actor, string text, float seconds, string look = "") =>
			Labels.Float(text, actor.Position + (Vector3.up * 2.1f), seconds, look);

		public void Tick(float seconds, float speed, bool isSpinning)
		{
			for (int i = actors.Count - 1; i >= 0; i--)
			{
				RentDayActor actor = actors[i];
				if (actor.Tick(seconds * speed, isSpinning))
					Shake = Mathf.Max(Shake, LANDING_SHAKE);
				if (actor.IsGone)
					actors.RemoveAt(i);
			}
			Bits.Tick(seconds);
			Shake = Mathf.Max(0f, Shake - seconds);
		}

		/// <summary>시선에 처음 닿는 물건</summary>
		public bool TryPick(Ray world, out RentDayActor picked)
		{
			Ray ray = ToStage(world);
			picked = null;
			float nearest = float.MaxValue;
			foreach (RentDayActor actor in actors)
			{
				Bounds body = new(BODY.center + actor.Position, BODY.size);
				if (actor.IsLeaving || actor.IsHeld || body.IntersectRay(ray, out float distance) == false || distance >= nearest)
					continue;
				nearest = distance;
				picked = actor;
			}
			return picked != null;
		}

		/// <summary>시선이 바닥에 닿는 무대 기준 자리</summary>
		public Vector3 PointOnFloor(Ray world)
		{
			Ray ray = ToStage(world);
			return ray.GetPoint(-ray.origin.y / ray.direction.y);
		}

		private Ray ToStage(Ray world) => new(root.InverseTransformPoint(world.origin), root.InverseTransformDirection(world.direction));

		private void Add(RentDayPiece piece, int cell, float delay) =>
			actors.Add(new RentDayActor(context.Settings.RentDayLook, context.Models, root, content.Item(piece.Kind).Art, piece, cell, Floor.PositionOf(cell), delay));
	}
}
