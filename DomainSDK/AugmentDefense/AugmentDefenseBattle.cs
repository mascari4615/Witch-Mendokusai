using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>
	/// 라운드 하나의 싸움. 적이 길을 걷고 유닛이 쏨. 걸음 (<see cref="Step"/>) 마다 같은 순서라 같은 씨앗은 같은 결과
	/// 피해 계산은 Damage, 공격 모양은 Attacks, 유닛 고유 능력은 Skills 조각 파일
	/// </summary>
	public sealed partial class AugmentDefenseBattle
	{
		private readonly AugmentDefenseContent content;
		private readonly AugmentDefenseField field;
		private readonly AugmentDefenseBoard board;
		private readonly AugmentDefenseLedger ledger;
		private readonly List<AugmentDefenseEnemy> enemies = new();
		private readonly List<AugmentDefenseEffect> effects = new();
		private readonly List<AugmentDefenseZone> zones = new();
		private readonly List<AugmentDefenseEnemy> fallen = new();
		// 편성은 준비 중에만 바뀌므로 라운드 시작에 한 번만 셈
		private readonly Dictionary<AugmentDefenseFamily, int> synergyTiers = new();

		private AugmentDefenseUnit currentAttacker;
		private double spawnClock;

		public AugmentDefenseBattle(AugmentDefenseContent content, AugmentDefenseField field, AugmentDefenseBoard board, AugmentDefenseLedger ledger)
		{
			this.content = content;
			this.field = field;
			this.board = board;
			this.ledger = ledger;
		}

		public IReadOnlyList<AugmentDefenseEnemy> Enemies => enemies;
		public IReadOnlyList<AugmentDefenseEffect> Effects => effects;
		public int Wave { get; private set; }
		public int Spawned { get; private set; }
		public int Total { get; private set; }
		public int Leaks { get; private set; }
		/// <summary>판 전체에서 싸운 시간 (초)</summary>
		public double Time { get; private set; }
		public bool IsCleared => Spawned == Total && enemies.Count == 0;
		public int ZoneCount => zones.Count;

		private AugmentDefenseRules Rules => content.Rules;

		internal void Begin(int wave)
		{
			Wave = wave;
			Spawned = 0;
			Total = WaveSize(wave);
			spawnClock = 0;
			Leaks = 0;
			zones.Clear();
			effects.Clear();
			foreach (AugmentDefenseSynergyDefinition synergy in content.Synergies)
				synergyTiers[synergy.Family] = board.SynergyTier(synergy.Family);
			foreach (AugmentDefenseUnit unit in board.Units)
				unit.ResetRound();
		}

		internal void End()
		{
			zones.Clear();
			effects.Clear();
		}

		public int WaveSize(int wave) => Rules.WaveEnemyBase + (wave * Rules.WaveEnemyStep);

		/// <summary>그 라운드의 몇 번째 적이 무엇인가. 예고 화면도 이 규칙을 읽음</summary>
		public AugmentDefenseEnemyKind KindAt(int wave, int index)
		{
			bool isBossWave = wave % Rules.BossEvery == 0;
			if (isBossWave && index == WaveSize(wave) - 1)
				return AugmentDefenseEnemyKind.Boss;
			if (isBossWave && index % Rules.MixEvery == 1)
				return AugmentDefenseEnemyKind.Armored;
			if (wave % Rules.FastEvery == 0 && index % Rules.MixEvery != 0)
				return AugmentDefenseEnemyKind.Fast;
			return AugmentDefenseEnemyKind.Normal;
		}

		public double RangeOf(AugmentDefenseUnitDefinition unit) =>
			content.Attack(unit.Attack).Range * (ledger.Find(AugmentDefenseAugmentKind.Reach)?.Power ?? 1);

		internal void Step(double deltaTime)
		{
			deltaTime = Math.Min(deltaTime, Rules.MaxStep);
			Time += deltaTime;
			fallen.Clear();
			StepEffects(deltaTime);
			StepZones(deltaTime);
			StepSpawn(deltaTime);
			StepEnemies(deltaTime);
			ResolveFallen();
			StepUnits(deltaTime);
			enemies.RemoveAll(enemy => enemy.IsDead);
		}

		private void StepEffects(double deltaTime)
		{
			foreach (AugmentDefenseEffect effect in effects)
				effect.TimeLeft -= deltaTime;
			effects.RemoveAll(effect => effect.TimeLeft <= 0);
		}

		private void StepSpawn(double deltaTime)
		{
			spawnClock -= deltaTime;
			if (Spawned >= Total || spawnClock > 0)
				return;

			AugmentDefenseEnemyDefinition definition = content.Enemy(KindAt(Wave, Spawned));
			double health = Rules.EnemyHealth * Math.Pow(Rules.EnemyHealthGrowth, Wave - 1) * Rules.Waves[Wave - 1].HealthScale * definition.HealthScale;
			enemies.Add(new AugmentDefenseEnemy(ledger.NextId(), definition, health, field.PositionAt(0)));
			Spawned++;
			spawnClock = Rules.SpawnInterval;
		}

		private void StepEnemies(double deltaTime)
		{
			double slowFactor = ledger.Find(AugmentDefenseAugmentKind.Permafrost)?.Power ?? Rules.SlowFactor;
			double burnPower = ledger.Find(AugmentDefenseAugmentKind.Embers)?.Power ?? 1;
			if (synergyTiers[AugmentDefenseFamily.Fire] == 2)
				burnPower *= content.Synergy(AugmentDefenseFamily.Fire).SecondPower;
			double hurry = ledger.Find(AugmentDefenseAugmentKind.Overload)?.Penalty ?? 1;

			foreach (AugmentDefenseEnemy enemy in enemies)
			{
				if (enemy.IsDead)
					continue;
				if (enemy.Burn > 0)
				{
					enemy.Burn -= deltaTime;
					Hit(enemy, enemy.BurnPower * burnPower * deltaTime, AugmentDefenseDamageKind.Burn, board.FindUnit(enemy.BurnSourceId));
				}
				if (enemy.IsDead)
					continue;

				enemy.Slow = Math.Max(0, enemy.Slow - deltaTime);
				enemy.Freeze = Math.Max(0, enemy.Freeze - deltaTime);
				double pace = 1;
				if (enemy.Freeze > 0)
					pace = 0;
				else if (enemy.Slow > 0)
					pace = slowFactor;
				MoveTo(enemy, enemy.Traveled + (enemy.Definition.Speed * pace * hurry * deltaTime));

				if (enemy.Traveled >= field.PathLength)
					Leak(enemy);
			}
		}

		private void MoveTo(AugmentDefenseEnemy enemy, double traveled)
		{
			enemy.Traveled = Math.Max(0, traveled);
			enemy.Position = field.PositionAt(enemy.Traveled);
		}

		private void Leak(AugmentDefenseEnemy enemy)
		{
			enemy.IsDead = true;
			Leaks++;
			ledger.LoseLives(enemy.Definition.LeakDamage);
			Show(AugmentDefenseEffectKind.Leak, enemy.Position, LEAK_EFFECT, null).Amount = enemy.Definition.LeakDamage;
		}

		private void StepUnits(double deltaTime)
		{
			double haste = ledger.Find(AugmentDefenseAugmentKind.Haste)?.Power ?? 1;
			foreach (AugmentDefenseUnit unit in board.Units)
			{
				unit.Cooldown -= deltaTime;
				if (unit.Cooldown > 0)
					continue;
				AugmentDefenseEnemy target = ChooseTarget(unit, InRange(unit));
				if (target == null)
					continue;
				Attack(unit, target, isEcho: false);
				ResolveFallen();
				unit.Cooldown = CooldownOf(unit, content.Attack(unit.Definition.Attack).Interval / haste);
			}
		}

		private void StepZones(double deltaTime)
		{
			foreach (AugmentDefenseZone zone in zones)
			{
				zone.Life -= deltaTime;
				zone.Clock -= deltaTime;
				if (zone.Life <= 0 || zone.Clock > 0)
					continue;
				zone.Clock += Rules.ZoneTick;
				AugmentDefenseUnit source = board.FindUnit(zone.SourceId);
				foreach (AugmentDefenseEnemy enemy in AliveWithin(zone.Center, zone.Radius))
				{
					if (zone.Family == AugmentDefenseFamily.Ice)
					{
						enemy.Slow = Math.Max(enemy.Slow, Rules.ZoneSlow);
						continue;
					}
					Ignite(enemy, zone.Power * Rules.ZoneBurn, source);
					Hit(enemy, zone.Power * Rules.ZoneHit, AugmentDefenseDamageKind.Fire, source);
				}
			}
			zones.RemoveAll(zone => zone.Life <= 0);
		}

		private void AddZone(AugmentDefenseUnit source, AugmentDefensePoint center, double power)
		{
			// 한 유닛의 장판은 정해진 수까지. 넘치면 가장 오래된 것부터 걷음
			List<AugmentDefenseZone> previous = zones.FindAll(zone => zone.SourceId == source.Id);
			if (previous.Count >= Rules.ZonesPerUnit)
			{
				previous[0].Life = 0;
				previous[0].Effect.TimeLeft = 0;
			}

			AugmentDefenseSkillDefinition skill = source.Definition.Skill;
			AugmentDefenseEffect effect = Show(AugmentDefenseEffectKind.Ground, center, skill.Duration, source.Definition.Family);
			effect.Radius = skill.Radius;
			zones.Add(new AugmentDefenseZone
			{
				Family = source.Definition.Family,
				Center = center,
				Radius = skill.Radius,
				Life = skill.Duration,
				Power = power,
				SourceId = source.Id,
				Effect = effect,
			});
		}

		private List<AugmentDefenseEnemy> AliveWithin(AugmentDefensePoint center, double radius, bool includesEdge = true)
		{
			return enemies.FindAll(enemy =>
			{
				if (enemy.IsDead)
					return false;
				double distance = AugmentDefensePoint.Distance(enemy.Position, center);
				return includesEdge ? distance <= radius : distance < radius;
			});
		}

		private List<AugmentDefenseEnemy> InRange(AugmentDefenseUnit unit) => AliveWithin(unit.Position, RangeOf(unit.Definition), includesEdge: false);
	}
}
