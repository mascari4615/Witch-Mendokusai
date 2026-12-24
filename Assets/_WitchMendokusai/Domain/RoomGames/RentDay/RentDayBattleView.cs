using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>밤의 그림. 적, 날아가는 것, 물건의 체력. 규칙이 낸 사건을 받아 그리기만</summary>
	public sealed class RentDayBattleView
	{
		private const int SHOT_LIMIT = 70;
		private const int NUMBER_LIMIT = 34;
		private const float NUMBER_SECONDS = 0.72f;
		private static readonly Color HEALTH = new(0.5f, 0.88f, 0.66f, 1f);
		private static readonly Color RING = new(1f, 0.69f, 0.23f, 0.9f);

		private readonly struct ShotLook
		{
			public readonly Color Color;
			public readonly float Seconds;
			public readonly float Arc;
			public readonly int Bits;

			public ShotLook(Color color, float seconds, float arc, int bits)
			{
				Color = color;
				Seconds = seconds;
				Arc = arc;
				Bits = bits;
			}
		}

		private static readonly Dictionary<RentDayStyleKind, ShotLook> LOOKS = new()
		{
			{ RentDayStyleKind.Beam, new ShotLook(new Color(1f, 0.5f, 0.56f), 0.16f, 0f, RoomBits.RED) },
			{ RentDayStyleKind.Pounce, new ShotLook(Color.white, 0.1f, 0.2f, RoomBits.WHITE) },
			{ RentDayStyleKind.Blast, new ShotLook(new Color(1f, 0.69f, 0.23f), 0.26f, 2.4f, RoomBits.GOLD) },
			{ RentDayStyleKind.Chill, new ShotLook(new Color(0.56f, 0.89f, 1f), 0.17f, 0.3f, RoomBits.MINT) },
			{ RentDayStyleKind.Toss, new ShotLook(new Color(1f, 0.88f, 0.54f), 0.17f, 1f, RoomBits.GOLD) },
		};

		private sealed class Shot
		{
			public MeshRenderer Renderer;
			public RentDayStyleKind Style;
			public bool IsRing;
			public bool IsAlongRow;
			public Vector3 From;
			public Vector3 To;
			public Vector3 Size;
			public float Age;
			public float Seconds;
		}

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly RentDayStage stage;
		private readonly Mesh ring;
		private readonly List<RentDayFoeView> foes = new();
		private readonly List<Shot> shots = new();
		private readonly Dictionary<RentDayActor, RentDayBar> bars = new();

		public RentDayBattleView(RoomGameContext context, RentDayContent content, RentDayStage stage)
		{
			this.context = context;
			this.content = content;
			this.stage = stage;
			ring = context.Shapes.Ring(0.82f);
		}

		public void Show(RentDayBattle battle)
		{
			Clear();
			foreach (RentDayFoe foe in battle.Foes)
				foes.Add(new RentDayFoeView(context, foe));
		}

		public void Clear()
		{
			foreach (RentDayFoeView foe in foes)
				foe.Destroy();
			foes.Clear();
			foreach (Shot shot in shots)
				Object.Destroy(shot.Renderer.gameObject);
			shots.Clear();
			bars.Clear();
		}

		public void Draw(RentDayBattleEvent happened)
		{
			RentDayFoeView foe = happened.Foe == null ? null : foes.Find(view => view.Foe == happened.Foe);
			RentDayActor actor = happened.Piece == null ? null : stage.ActorOf(happened.Piece);
			switch (happened.Kind)
			{
				case RentDayBattleEventKind.Shot:
					Shoot(happened, actor);
					break;
				case RentDayBattleEventKind.Call:
					foes.Add(new RentDayFoeView(context, happened.Foe));
					break;
				case RentDayBattleEventKind.FoeDown:
					FoeDown(happened, foe);
					break;
				case RentDayBattleEventKind.PieceHit:
				case RentDayBattleEventKind.MeHit:
					foe?.Lunge();
					Hit(happened, actor);
					break;
				case RentDayBattleEventKind.PieceDown:
					if (actor == null)
						break;
					actor.IsLying = true;
					stage.DropLabel(actor);
					stage.Bits.Burst(actor.Position, 10, RoomBits.WHITE);
					stage.Float(actor, "쓰러짐", NUMBER_SECONDS, "bad");
					break;
			}
		}

		public void Tick(float seconds, bool isNight, Vector3 me)
		{
			for (int i = foes.Count - 1; i >= 0; i--)
			{
				RentDayFoeView foe = foes[i];
				foe.Tick(seconds, isNight, me);
				double number = foe.TakeNumber();
				if (number > 0d && stage.Labels.FloatingCount < NUMBER_LIMIT)
				{
					string look = number >= foe.Foe.MaxHealth * 0.5d ? "big" : number >= foe.Foe.MaxHealth * 0.15d ? "gold" : string.Empty;
					Vector3 above = foe.Root.localPosition + new Vector3(Random.Range(-0.3f, 0.3f), 2f, 0f);
					stage.Labels.Float(RentDayText.Short(number), above, NUMBER_SECONDS, look);
				}
				if (foe.IsGone == false)
					continue;
				foe.Destroy();
				foes.RemoveAt(i);
			}
			for (int i = shots.Count - 1; i >= 0; i--)
			{
				if (Fly(shots[i], seconds) == false)
					continue;
				Object.Destroy(shots[i].Renderer.gameObject);
				shots.RemoveAt(i);
			}
		}

		public void Face(RentDayBattle battle, Camera camera)
		{
			foreach (RentDayFoeView foe in foes)
				foe.Face(camera);
			foreach (RentDayActor actor in stage.Actors)
			{
				bool isHurt = battle.TryGetFighter(actor.Piece, out RentDayFighter fighter) && fighter.MaxHealth > 1d && fighter.Health < fighter.MaxHealth && fighter.IsDown == false;
				if (bars.TryGetValue(actor, out RentDayBar bar) == false)
				{
					if (isHurt == false)
						continue;
					bar = new RentDayBar(actor.Root, context, context.Settings.RentDayLook.HealthHeight, 1f, HEALTH);
					bars.Add(actor, bar);
				}
				if (actor.IsGone == false)
					bar.Refresh(isHurt, isHurt ? (float)(fighter.Health / fighter.MaxHealth) : 0f, camera);
			}
		}

		/// <summary>밤이 끝나면 쓰러진 것이 일어나고 막대가 사라짐</summary>
		public void EndNight()
		{
			foreach (RentDayActor actor in stage.Actors)
				actor.IsLying = false;
		}

		private void Hit(RentDayBattleEvent happened, RentDayActor actor)
		{
			if (actor == null)
				return;
			actor.Squash = 1.2f;
			if (happened.Kind != RentDayBattleEventKind.MeHit)
				return;
			stage.Float(actor, $"-{happened.Amount:0.#}", NUMBER_SECONDS, "hot");
			stage.Shake = Mathf.Max(stage.Shake, 0.25f);
			CombatSfx.Play(CombatSfxEvent.PlayerHit);
		}

		private void FoeDown(RentDayBattleEvent happened, RentDayFoeView foe)
		{
			if (foe == null)
				return;
			foe.Die();
			bool isBoss = foe.Foe.Definition.IsBoss;
			stage.Bits.Burst(foe.Root.localPosition, isBoss ? 90 : 12, isBoss ? null : RoomBits.GOLD);
			if (isBoss)
				stage.Shake = 0.8f;
			if (happened.IsContact == false)
				CombatSfx.Play(isBoss ? CombatSfxEvent.BossKill : CombatSfxEvent.MonsterDie);
		}

		private void Shoot(RentDayBattleEvent happened, RentDayActor actor)
		{
			foreach (RentDayFoe target in happened.Targets)
				foes.Find(view => view.Foe == target)?.Hurt(happened.Amount, happened.Style == RentDayStyleKind.Chill);
			if (actor == null)
				return;
			actor.Hop = Mathf.Max(actor.Hop, 0.45f);
			actor.Squash = 0.6f;
			if (shots.Count > SHOT_LIMIT)
				return;

			ShotLook look = LOOKS[happened.Style];
			float size = Mathf.Clamp(0.12f + (Mathf.Log10(1f + (float)happened.Amount) * 0.09f), 0.14f, 0.6f);
			Vector3 from = actor.Position + (Vector3.up * context.Settings.RentDayLook.MuzzleHeight);
			Shot shot = new() { Style = happened.Style, From = from, Seconds = look.Seconds, IsAlongRow = happened.IsAlongRow, Size = Vector3.one * size };
			if (happened.Style == RentDayStyleKind.Beam)
			{
				float far = 0f;
				foreach (RentDayFoe target in happened.Targets)
				{
					float offset = happened.IsAlongRow ? RentDayFloor.ToX(target.X) - from.x : RentDayFloor.ToZ(target.Y) - from.z;
					if (Mathf.Abs(offset) > Mathf.Abs(far))
						far = offset;
				}
				float length = Mathf.Abs(far) + 1f;
				Vector3 along = happened.IsAlongRow ? Vector3.right : Vector3.forward;
				shot.From = from + (along * (Mathf.Sign(far) * length / 2f));
				shot.Size = (Vector3.one * (size * 0.7f)) + (along * (length - (size * 0.7f)));
			}
			else
			{
				RentDayFoe target = happened.Targets[0];
				shot.To = new Vector3(RentDayFloor.ToX(target.X), target.Definition.IsFlying ? 1.5f : 0.8f, RentDayFloor.ToZ(target.Y));
				if (happened.Style == RentDayStyleKind.Pounce)
					shot.Size = new Vector3(size * 2.4f, size * 0.5f, size * 0.5f);
			}
			shot.Renderer = RoomShapes.AddRenderer(context.Stage, context.Shapes.Cube, context.Settings.Plain);
			shot.Renderer.transform.localPosition = shot.From;
			shot.Renderer.transform.localScale = shot.Size;
			RoomModel.Tint(shot.Renderer, look.Color);
			shots.Add(shot);
		}

		/// <summary>다 날아갔으면 참</summary>
		private bool Fly(Shot shot, float seconds)
		{
			shot.Age += seconds;
			float progress = Mathf.Min(1f, shot.Age / shot.Seconds);
			Transform body = shot.Renderer.transform;
			if (shot.IsRing)
			{
				body.localScale = shot.Size * (0.1f + (0.9f * progress));
				RoomModel.Tint(shot.Renderer, new Color(RING.r, RING.g, RING.b, RING.a * (1f - progress)));
				return progress >= 1f;
			}
			if (shot.Style == RentDayStyleKind.Beam)
			{
				float width = 1f - (progress * 0.8f);
				body.localScale = Vector3.Scale(shot.Size, shot.IsAlongRow ? new Vector3(1f, width, width) : new Vector3(width, width, 1f));
				return progress >= 1f;
			}
			body.localPosition = Vector3.Lerp(shot.From, shot.To, progress) + (Vector3.up * (Mathf.Sin(progress * Mathf.PI) * LOOKS[shot.Style].Arc));
			body.localRotation = Quaternion.Euler(progress * 344f, progress * 516f, 0f);
			if (progress < 1f)
				return false;
			stage.Bits.Burst(shot.To - (Vector3.up * 0.7f), shot.Style == RentDayStyleKind.Blast ? 9 : 3, LOOKS[shot.Style].Bits);
			if (shot.Style == RentDayStyleKind.Blast)
				Explode(shot.To);
			return true;
		}

		private void Explode(Vector3 position)
		{
			MeshRenderer renderer = RoomShapes.AddRenderer(context.Stage, ring, context.Settings.Overlay);
			renderer.transform.localPosition = new Vector3(position.x, Mathf.Max(0.08f, position.y - 0.7f), position.z);
			float radius = (float)content.Style(RentDayStyleKind.Blast).Area * RentDayFloor.CELL;
			shots.Add(new Shot { Renderer = renderer, IsRing = true, Size = Vector3.one * radius, Seconds = 0.3f });
			stage.Shake = Mathf.Max(stage.Shake, 0.05f);
		}
	}
}
