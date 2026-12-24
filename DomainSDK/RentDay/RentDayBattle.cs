using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	public sealed class RentDayFoe
	{
		public int Id { get; set; }
		public RentDayFoeDefinition Definition { get; set; }
		public double Health { get; set; }
		public double MaxHealth { get; set; }
		public double X { get; set; }
		public double Y { get; set; }
		public double AttackDelay { get; set; }
		public double Slow { get; set; }
		public double CallDelay { get; set; }
		public bool IsDead { get; set; }
		public bool HasRammed { get; set; }
	}

	/// <summary>밤 동안의 물건 상태</summary>
	public sealed class RentDayFighter
	{
		public double Health { get; set; } = 1;
		public double MaxHealth { get; set; } = 1;
		public bool IsDown { get; set; }
		public double ShotDelay { get; set; }
		public double Power { get; set; }
	}

	public sealed class RentDayBattleEvent
	{
		public RentDayBattleEventKind Kind { get; set; }
		public RentDayPiece Piece { get; set; }
		public RentDayFoe Foe { get; set; }
		public List<RentDayFoe> Targets { get; set; } = new();
		public RentDayStyleKind Style { get; set; }
		public double Amount { get; set; }
		public bool IsAlongRow { get; set; }

		/// <summary>나에게 부딪혀 사라진 적</summary>
		public bool IsContact { get; set; }
	}

	/// <summary>
	/// 한 밤. 시작할 때 한 번 정산하고 그 값으로 끝까지 때림.
	/// 좌표는 칸 단위, x 는 오른쪽, y 는 앞쪽
	/// </summary>
	public sealed class RentDayBattle
	{
		private readonly RentDayContent content;
		private readonly RentDayRun run;
		private readonly RentDayRandom random;
		private readonly RentDayRoom room;
		private readonly RentDayRoomSize size;
		private readonly Dictionary<RentDayPiece, RentDayFighter> fighters = new();
		private readonly List<RentDayBattleEvent> events = new();
		private double time;
		private int lastFoeId;

		public List<RentDayFoe> Foes { get; } = new();
		public List<RentDayCell> Cells { get; private set; } = new();

		/// <summary>밤이 시작되기 전에는 null</summary>
		public RentDaySettlement Settlement { get; private set; }
		public bool? IsWon { get; private set; }
		public double TotalDamage { get; private set; }
		public double Hurt { get; private set; }
		public Dictionary<RentDayItemKind, RentDayTally> Tally { get; } = new();

		private RentDayBattleRules Rules => content.Battle;

		public RentDayBattle(RentDayContent content, RentDayRun run, RentDayRandom random)
		{
			this.content = content;
			this.run = run;
			this.random = random;
			room = new RentDayRoom(content, run);
			size = room.Size;
			foreach (RentDayWaveFoe waiting in run.Wave)
				Foes.Add(Spawn(content.Foe(waiting.Kind), waiting.IsFromRight, waiting.Lane, waiting.Order));
		}

		/// <summary>지난번에 꺼낸 뒤로 일어난 일</summary>
		public List<RentDayBattleEvent> TakeEvents()
		{
			List<RentDayBattleEvent> taken = new(events);
			events.Clear();
			return taken;
		}

		public bool TryGetFighter(RentDayPiece piece, out RentDayFighter fighter) => fighters.TryGetValue(piece, out fighter);

		private RentDayFoe Spawn(RentDayFoeDefinition definition, bool isFromRight, double lane, int order)
		{
			int night = run.Rent;
			double health = (definition.IsBoss ? Rules.BossHealth + (night * Rules.BossHealthPerNight) : definition.Health) * Rules.FoeHealth * Math.Pow(Rules.FoeHealthGrowth, night);
			double along = lane * ((isFromRight ? size.Rows : size.Columns) - 1);
			double distance = Rules.SpawnDistance + (order * Rules.SpawnGap);
			return new RentDayFoe
			{
				Id = ++lastFoeId,
				Definition = definition,
				Health = health,
				MaxHealth = health,
				X = isFromRight ? size.Columns - 1 + distance : along,
				Y = isFromRight ? along : size.Rows - 1 + distance,
				AttackDelay = Rules.FirstAttackDelay,
				CallDelay = Rules.BossCallFirst,
			};
		}

		private RentDayFighter FighterOf(RentDayPiece piece)
		{
			if (fighters.TryGetValue(piece, out RentDayFighter fighter) == false)
			{
				fighter = new RentDayFighter { ShotDelay = random.Next() * Rules.FirstShotSpread };
				fighters.Add(piece, fighter);
			}
			return fighter;
		}

		public void Step(double seconds)
		{
			if (IsWon.HasValue)
				return;
			if (Settlement == null)
			{
				Begin();
				return;
			}
			time += seconds;
			MoveFoes(seconds);
			if (IsWon.HasValue)
				return;
			Shoot(seconds);
			if (Foes.TrueForAll(foe => foe.IsDead))
				IsWon = true;
		}

		private void Begin()
		{
			List<RentDayCell> cells = new();
			foreach (RentDayPiece piece in run.Pieces.FindAll(piece => piece.IsPlaced))
			{
				FighterOf(piece);
				cells.Add(new RentDayCell(content, piece, piece.Place));
			}
			Settlement = RentDaySettler.Settle(content, run, random, cells);
			Cells = cells.FindAll(cell => cell.IsGone == false);
			foreach (RentDayPiece born in Settlement.Born)
				Cells.Add(new RentDayCell(content, born, born.Place));
			foreach (RentDayCell cell in Cells)
			{
				RentDayFighter fighter = FighterOf(cell.Piece);
				fighter.Power = cell.Value;
				fighter.MaxHealth = Rules.PieceHealth + (run.Rent * Rules.PieceHealthPerNight) + (Math.Max(0, cell.Value) * Rules.PieceHealthPerValue);
				fighter.Health = fighter.MaxHealth;
			}
		}

		private void MoveFoes(double seconds)
		{
			RentDayPiece me = run.Me;
			double meX = room.ColumnOf(me.Place);
			double meY = room.RowOf(me.Place);
			double late = time > Rules.LateSeconds ? 1 + ((time - Rules.LateSeconds) * Rules.LateGrowth) : 1;

			// 부른 적이 뒤에 붙고 같은 걸음에 같이 움직임
			for (int i = 0; i < Foes.Count; i++)
			{
				RentDayFoe foe = Foes[i];
				if (foe.IsDead)
					continue;
				foe.Slow = Math.Max(0, foe.Slow - seconds);
				foe.AttackDelay -= seconds;
				if (foe.Definition.IsBoss)
					Call(foe, seconds);

				double distance = Distance(foe.X, foe.Y, meX, meY);
				double directionX = (meX - foe.X) / distance;
				double directionY = (meY - foe.Y) / distance;
				RentDayPiece blocker = distance < Rules.ContactRange ? me : foe.Definition.IsFlying ? null : FindBlocker(foe, me, directionX, directionY);
				if (blocker == null)
				{
					double step = foe.Definition.Speed * (foe.Slow > 0 ? Rules.SlowedSpeed : 1) * Math.Min(late, Rules.LateSpeedLimit) * seconds;
					foe.X += directionX * step;
					foe.Y += directionY * step;
					continue;
				}
				if (foe.AttackDelay > 0)
					continue;
				Attack(foe, blocker, blocker == me, late);
				if (IsWon.HasValue)
					return;
			}
		}

		private void Call(RentDayFoe boss, double seconds)
		{
			boss.CallDelay -= seconds;
			if (boss.CallDelay > 0 || Foes.Count >= Rules.FoeLimit)
				return;
			boss.CallDelay = Rules.BossCallInterval;
			bool isFromRight = random.Next() < 0.5;
			RentDayFoe called = Spawn(content.Foe(RentDayFoeKind.Alarm), isFromRight, random.Next(), 0);
			Foes.Add(called);
			events.Add(new RentDayBattleEvent { Kind = RentDayBattleEventKind.Call, Foe = called });
		}

		/// <summary>가는 길 앞쪽에 닿은 물건 가운데 제일 가까운 것</summary>
		private RentDayPiece FindBlocker(RentDayFoe foe, RentDayPiece me, double directionX, double directionY)
		{
			const double AHEAD = 0.25;
			double nearest = Rules.ContactRange;
			RentDayPiece blocker = null;
			foreach (RentDayCell cell in Cells)
			{
				if (cell.Piece == me || FighterOf(cell.Piece).IsDown)
					continue;
				double x = room.ColumnOf(cell.Piece.Place);
				double y = room.RowOf(cell.Piece.Place);
				double distance = Distance(foe.X, foe.Y, x, y);
				if (distance < nearest && ((x - foe.X) * directionX) + ((y - foe.Y) * directionY) > AHEAD * distance)
				{
					nearest = distance;
					blocker = cell.Piece;
				}
			}
			return blocker;
		}

		private void Attack(RentDayFoe foe, RentDayPiece target, bool isMe, double late)
		{
			RentDayFoeDefinition definition = foe.Definition;
			foe.AttackDelay = Rules.AttackInterval;
			double ram = definition.Kind == RentDayFoeKind.Train && foe.HasRammed == false ? Rules.RamTimes : 1;
			double attack = definition.Attack * Rules.FoeAttack * Math.Pow(Rules.FoeAttackGrowth, run.Rent) * late * ram;
			foe.HasRammed = true;

			if (isMe)
			{
				double hurt = Math.Max(1, RentDayCell.Round(definition.Attack * Rules.HurtPerAttack * late));
				run.Health -= hurt;
				Hurt += hurt;
				events.Add(new RentDayBattleEvent { Kind = RentDayBattleEventKind.MeHit, Foe = foe, Piece = target, Amount = hurt });
				if (run.Health <= 0)
				{
					run.Health = 0;
					IsWon = false;
					return;
				}
				if (definition.IsBoss)
					return;
				foe.Health = 0;
				foe.IsDead = true;
				events.Add(new RentDayBattleEvent { Kind = RentDayBattleEventKind.FoeDown, Foe = foe, IsContact = true });
				return;
			}

			RentDayFighter fighter = FighterOf(target);
			fighter.Health -= attack;
			events.Add(new RentDayBattleEvent { Kind = RentDayBattleEventKind.PieceHit, Foe = foe, Piece = target });
			if (fighter.Health > 0)
				return;
			fighter.Health = 0;
			fighter.IsDown = true;
			events.Add(new RentDayBattleEvent { Kind = RentDayBattleEventKind.PieceDown, Piece = target });
		}

		private void Shoot(double seconds)
		{
			foreach (RentDayCell cell in Cells)
			{
				RentDayFighter fighter = FighterOf(cell.Piece);
				if (fighter.IsDown || fighter.Power <= 0)
					continue;
				fighter.ShotDelay -= seconds;
				if (fighter.ShotDelay > 0)
					continue;
				List<RentDayFoe> alive = Foes.FindAll(foe => foe.IsDead == false);
				if (alive.Count == 0)
					return;

				RentDayStyleDefinition style = content.Style(cell.Definition.Style);
				double x = room.ColumnOf(cell.Piece.Place);
				double y = room.RowOf(cell.Piece.Place);
				List<RentDayFoe> targets = style.Kind == RentDayStyleKind.Beam ? AimLine(alive, x, y) : AimNearest(alive, x, y, style);
				if (targets.Count == 0)
				{
					fighter.ShotDelay = Rules.RetrySeconds;
					continue;
				}

				fighter.ShotDelay = style.Interval;
				double damage = fighter.Power * style.Power;
				foreach (RentDayFoe target in targets)
				{
					if (style.Kind == RentDayStyleKind.Chill)
						target.Slow = Rules.SlowSeconds;
					Damage(cell, target, damage);
				}
				events.Add(new RentDayBattleEvent
				{
					Kind = RentDayBattleEventKind.Shot,
					Piece = cell.Piece,
					Style = style.Kind,
					Targets = targets,
					Amount = damage,
					IsAlongRow = style.Kind == RentDayStyleKind.Beam && Math.Abs(targets[0].Y - y) < Rules.LaneHalfWidth,
				});
			}
		}

		private List<RentDayFoe> AimLine(List<RentDayFoe> alive, double x, double y)
		{
			List<RentDayFoe> row = alive.FindAll(foe => Math.Abs(foe.Y - y) < Rules.LaneHalfWidth);
			List<RentDayFoe> column = alive.FindAll(foe => Math.Abs(foe.X - x) < Rules.LaneHalfWidth);
			return row.Count >= column.Count ? row : column;
		}

		private static List<RentDayFoe> AimNearest(List<RentDayFoe> alive, double x, double y, RentDayStyleDefinition style)
		{
			RentDayFoe first = alive.Where(foe => Distance(foe.X, foe.Y, x, y) <= style.Reach).OrderBy(foe => Distance(foe.X, foe.Y, x, y)).FirstOrDefault();
			List<RentDayFoe> targets = new();
			if (first == null)
				return targets;
			targets.Add(first);
			if (style.Area > 0)
				targets.AddRange(alive.Where(foe => foe != first && Distance(foe.X, foe.Y, first.X, first.Y) <= style.Area));
			return targets;
		}

		/// <summary>피해를 누구 덕인지 나눠 적음. 값이 오른 몫만큼 나눔</summary>
		private void Damage(RentDayCell cell, RentDayFoe foe, double damage)
		{
			double real = Math.Min(foe.Health, damage);
			foe.Health -= damage;
			TotalDamage += real;
			List<RentDayCredit> credits = cell.Credits();
			double sum = credits.Sum(credit => credit.Amount);
			if (sum > 0)
			{
				foreach (RentDayCredit credit in credits)
					RentDayCell.Credit(Tally, credit.Kind, credit.Amount / sum * real, credit.IsOwn);
			}
			else
			{
				RentDayCell.Credit(Tally, cell.Kind, real, true);
			}
			if (foe.Health > 0 || foe.IsDead)
				return;
			foe.IsDead = true;
			events.Add(new RentDayBattleEvent { Kind = RentDayBattleEventKind.FoeDown, Foe = foe });
		}

		private static double Distance(double firstX, double firstY, double secondX, double secondY)
		{
			double x = firstX - secondX;
			double y = firstY - secondY;
			return Math.Sqrt((x * x) + (y * y));
		}
	}
}
