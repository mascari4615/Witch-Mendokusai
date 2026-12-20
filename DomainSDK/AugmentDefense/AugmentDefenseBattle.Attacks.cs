using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	// 기본 공격의 모양과 순간 연출. 상태는 AugmentDefenseBattle.cs
	public sealed partial class AugmentDefenseBattle
	{
		// 연출이 남는 시간 (초). 규칙은 이 값을 안 봄
		public const double SHORT_EFFECT = 0.42;
		public const double BOLT_EFFECT = 0.18;
		public const double LIGHTNING_EFFECT = 0.24;
		public const double LEAK_EFFECT = 1;

		private void Attack(AugmentDefenseUnit unit, AugmentDefenseEnemy target, bool isEcho)
		{
			AugmentDefenseUnit previousAttacker = currentAttacker;
			currentAttacker = unit;

			AugmentDefenseAttackDefinition attack = content.Attack(unit.Definition.Attack);
			double damage = content.DamageOf(unit.Definition, unit.Level) * PrepareSkill(unit, target);
			ShowLine(AugmentDefenseEffectKind.Bolt, unit.Position, target, BOLT_EFFECT, unit);

			switch (attack.Kind)
			{
				case AugmentDefenseAttackKind.Fire:
					BurnArea(unit, target, attack, damage);
					break;
				case AugmentDefenseAttackKind.Flare:
					Hit(target, damage * (target.Burn > 0 ? attack.BurningMultiplier : 1), AugmentDefenseDamageKind.Fire, unit);
					break;
				case AugmentDefenseAttackKind.Ice:
				case AugmentDefenseAttackKind.Frost:
					Chill(unit, target, attack, damage);
					break;
				case AugmentDefenseAttackKind.Storm:
				case AugmentDefenseAttackKind.Spark:
					ChainLightning(unit, target, attack, damage);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(unit), attack.Kind, "모르는 공격 모양");
			}

			if (isEcho == false)
			{
				unit.Shots++;
				CastSkill(unit, target, damage);
				DropMeteor(unit, target);
				Echo(unit);
			}
			currentAttacker = previousAttacker;
		}

		private void BurnArea(AugmentDefenseUnit unit, AugmentDefenseEnemy target, AugmentDefenseAttackDefinition attack, double damage)
		{
			ShowRing(target.Position, attack.Radius, unit.Definition.Family);
			double burn = attack.Burn * Math.Pow(Rules.LevelBurn, unit.Level - 1);
			foreach (AugmentDefenseEnemy enemy in AliveWithin(target.Position, attack.Radius))
			{
				Ignite(enemy, burn, unit);
				Hit(enemy, damage, AugmentDefenseDamageKind.Fire, unit);
			}
		}

		private void Chill(AugmentDefenseUnit unit, AugmentDefenseEnemy target, AugmentDefenseAttackDefinition attack, double damage)
		{
			AugmentDefenseSynergyDefinition synergy = content.Synergy(AugmentDefenseFamily.Ice);
			bool freezes = ledger.Has(AugmentDefenseAugmentKind.Permafrost) || synergyTiers[AugmentDefenseFamily.Ice] > 0;
			bool isArea = attack.Radius > 0;
			List<AugmentDefenseEnemy> targets = isArea ? AliveWithin(target.Position, attack.Radius) : new List<AugmentDefenseEnemy> { target };
			foreach (AugmentDefenseEnemy enemy in targets)
			{
				enemy.Slow = attack.Slow;
				enemy.IceHits++;
				if (freezes && enemy.IceHits % synergy.Every == 0)
					enemy.Freeze = enemy.IsBoss ? synergy.BossDuration : synergy.Duration;
				Hit(enemy, damage, AugmentDefenseDamageKind.Ice, unit);
			}
			if (isArea)
				ShowRing(target.Position, attack.Radius, unit.Definition.Family);
		}

		private void ChainLightning(AugmentDefenseUnit unit, AugmentDefenseEnemy target, AugmentDefenseAttackDefinition attack, double damage)
		{
			AugmentDefenseAugmentDefinition chain = ledger.Find(AugmentDefenseAugmentKind.Chain);
			int count = attack.ChainCount + (chain?.Count ?? 0);
			if (synergyTiers[AugmentDefenseFamily.Storm] == 2)
				count += (int)content.Synergy(AugmentDefenseFamily.Storm).SecondPower;
			double reach = chain?.Radius ?? Rules.ChainRange;

			HashSet<int> visited = new();
			AugmentDefensePoint from = unit.Position;
			AugmentDefenseEnemy current = target;
			for (int i = 0; i < count && current != null; i++)
			{
				visited.Add(current.Id);
				ShowLine(AugmentDefenseEffectKind.Lightning, from, current, LIGHTNING_EFFECT, unit);
				Hit(current, damage * Math.Pow(Rules.ChainFalloff, i), AugmentDefenseDamageKind.Storm, unit);
				from = current.Position;
				current = Nearest(from, reach, visited);
			}
		}

		private AugmentDefenseEnemy Nearest(AugmentDefensePoint from, double reach, HashSet<int> excluded)
		{
			AugmentDefenseEnemy nearest = null;
			double nearestDistance = reach;
			foreach (AugmentDefenseEnemy enemy in enemies)
			{
				if (enemy.IsDead || excluded.Contains(enemy.Id))
					continue;
				double distance = AugmentDefensePoint.Distance(from, enemy.Position);
				if (distance >= nearestDistance)
					continue;
				nearest = enemy;
				nearestDistance = distance;
			}
			return nearest;
		}

		private void DropMeteor(AugmentDefenseUnit unit, AugmentDefenseEnemy target)
		{
			AugmentDefenseAugmentDefinition meteor = ledger.Find(AugmentDefenseAugmentKind.Meteor);
			if (meteor == null || unit.Shots % meteor.Every != 0)
				return;
			ShowRing(target.Position, meteor.Radius, AugmentDefenseFamily.Fire);
			foreach (AugmentDefenseEnemy enemy in AliveWithin(target.Position, meteor.Radius, includesEdge: false))
				Hit(enemy, meteor.Power, AugmentDefenseDamageKind.Fire, unit);
		}

		/// <summary>메아리 증강과 번개 시너지. 되풀이한 공격은 횟수에 안 들어가 다시 메아리치지 않음</summary>
		private void Echo(AugmentDefenseUnit unit)
		{
			AugmentDefenseAugmentDefinition echo = ledger.Find(AugmentDefenseAugmentKind.Echo);
			bool hasSynergy = unit.Definition.Family == AugmentDefenseFamily.Storm && synergyTiers[AugmentDefenseFamily.Storm] > 0;
			if (echo == null && hasSynergy == false)
				return;
			int every = echo?.Every ?? content.Synergy(AugmentDefenseFamily.Storm).Every;
			if (unit.Shots % every != 0)
				return;
			List<AugmentDefenseEnemy> candidates = InRange(unit);
			if (candidates.Count > 0)
				Attack(unit, candidates[0], isEcho: true);
		}

		private AugmentDefenseEffect Show(AugmentDefenseEffectKind kind, AugmentDefensePoint at, double life, AugmentDefenseFamily? family)
		{
			AugmentDefenseEffect effect = new() { Kind = kind, From = at, To = at, Life = life, TimeLeft = life, Family = family };
			effects.Add(effect);
			return effect;
		}

		private void ShowRing(AugmentDefensePoint at, double radius, AugmentDefenseFamily family) =>
			Show(AugmentDefenseEffectKind.Ring, at, SHORT_EFFECT, family).Radius = radius;

		private void ShowLine(AugmentDefenseEffectKind kind, AugmentDefensePoint from, AugmentDefenseEnemy target, double life, AugmentDefenseUnit unit)
		{
			AugmentDefenseEffect effect = Show(kind, from, life, unit.Definition.Family);
			effect.To = target.Position;
			effect.TargetEnemyId = target.Id;
			effect.SourceUnitId = unit.Id;
		}
	}
}
