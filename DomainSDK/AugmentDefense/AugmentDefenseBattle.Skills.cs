using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	// 유닛마다 하나뿐인 능력. 상태는 AugmentDefenseBattle.cs
	public sealed partial class AugmentDefenseBattle
	{
		/// <summary>체력 비율 차이가 이보다 작으면 앞선 적부터</summary>
		public const double SAME_HEALTH = 0.001;

		/// <summary>기본은 가장 앞선 적. 사냥꾼들은 자기 먹잇감부터</summary>
		private static AugmentDefenseEnemy ChooseTarget(AugmentDefenseUnit unit, List<AugmentDefenseEnemy> candidates)
		{
			AugmentDefenseEnemy best = null;
			foreach (AugmentDefenseEnemy candidate in candidates)
			{
				if (best == null || IsBetterTarget(unit.Definition.Skill.Kind, candidate, best))
					best = candidate;
			}
			return best;
		}

		private static bool IsBetterTarget(AugmentDefenseSkillKind skill, AugmentDefenseEnemy candidate, AugmentDefenseEnemy best)
		{
			if (skill == AugmentDefenseSkillKind.HuntBurning && candidate.Burn > 0 != best.Burn > 0)
				return candidate.Burn > 0;
			if (skill == AugmentDefenseSkillKind.HuntArmored && candidate.IsArmored != best.IsArmored)
				return candidate.IsArmored;
			if (skill == AugmentDefenseSkillKind.ChaseWounded)
			{
				double difference = (candidate.Health / candidate.MaxHealth) - (best.Health / best.MaxHealth);
				if (Math.Abs(difference) > SAME_HEALTH)
					return difference < 0;
			}
			return candidate.Traveled > best.Traveled;
		}

		/// <summary>쏘기 전에 묻히는 표식과 피해 배수</summary>
		private double PrepareSkill(AugmentDefenseUnit unit, AugmentDefenseEnemy target)
		{
			AugmentDefenseSkillDefinition skill = unit.Definition.Skill;
			double multiplier = 1;
			switch (skill.Kind)
			{
				case AugmentDefenseSkillKind.HealOnKill:
					target.BloodOwnerId = unit.Id;
					target.BloodUntil = Time + skill.Duration;
					break;
				case AugmentDefenseSkillKind.Soak:
					Soak(target, skill);
					break;
				case AugmentDefenseSkillKind.HuntArmored:
					if (target.IsArmored)
						multiplier = skill.Power;
					break;
			}
			return multiplier * AuraOf(unit);
		}

		/// <summary>가까운 지원 유닛 중 가장 센 하나만</summary>
		public double AuraOf(AugmentDefenseUnit unit)
		{
			double bonus = 0;
			foreach (AugmentDefenseUnit ally in board.Units)
			{
				AugmentDefenseSkillDefinition skill = ally.Definition.Skill;
				if (skill.Kind != AugmentDefenseSkillKind.AllyAura || ally.Id == unit.Id)
					continue;
				if (AugmentDefensePoint.Distance(ally.Position, unit.Position) <= skill.Radius)
					bonus = Math.Max(bonus, ally.Level > 1 ? skill.UpgradedPower : skill.Power);
			}
			return 1 + bonus;
		}

		private static double CooldownOf(AugmentDefenseUnit unit, double interval)
		{
			AugmentDefenseSkillDefinition skill = unit.Definition.Skill;
			if (unit.IsQuickReady)
			{
				unit.IsQuickReady = false;
				return skill.Duration;
			}
			return unit.Frenzy > 0 ? interval / (1 + (unit.Frenzy * skill.Power)) : interval;
		}

		private void RewardKill(AugmentDefenseEnemy enemy, AugmentDefenseUnit source)
		{
			if (source != null && source.Definition.Skill.Kind == AugmentDefenseSkillKind.KillFrenzy)
			{
				source.Frenzy = Math.Min(source.Definition.Skill.Cap, source.Frenzy + 1);
				ShowHalo(source);
			}
			if (source != null && source.Definition.Skill.Kind == AugmentDefenseSkillKind.ChaseWounded)
			{
				source.IsQuickReady = true;
				source.Cooldown = Math.Min(source.Cooldown, source.Definition.Skill.Duration);
				ShowHalo(source);
			}

			AugmentDefenseUnit healer = enemy.BloodUntil > Time ? board.FindUnit(enemy.BloodOwnerId) : null;
			if (healer != null && healer.Heals < healer.Definition.Skill.Cap && ledger.Lives < Rules.MaxLives)
			{
				ledger.HealLives(1);
				healer.Heals++;
				ShowHalo(healer);
			}
		}

		/// <summary>몇 번째 공격마다 터지는 능력. 대상이 이미 쓰러졌으면 사거리 안의 다음 적</summary>
		private void CastSkill(AugmentDefenseUnit unit, AugmentDefenseEnemy target, double damage)
		{
			AugmentDefenseSkillDefinition skill = unit.Definition.Skill;
			if (skill.Every == 0 || unit.Shots % skill.Every != 0)
				return;
			if (skill.Kind == AugmentDefenseSkillKind.EarnGold)
			{
				EarnGold(unit);
				return;
			}

			AugmentDefenseEnemy live = target.IsDead ? ChooseTarget(unit, AliveWithin(unit.Position, RangeOf(unit.Definition))) : target;
			if (live == null)
				return;

			switch (skill.Kind)
			{
				case AugmentDefenseSkillKind.FreezeTarget:
					Freeze(live, skill);
					ShowMark(unit, live);
					break;
				case AugmentDefenseSkillKind.FrostGround:
				case AugmentDefenseSkillKind.FireGround:
					AddZone(unit, live.Position, damage * skill.Power);
					ShowMark(unit, live);
					break;
				case AugmentDefenseSkillKind.BreakArmor:
					live.ArmorBreakUntil = Time + skill.Duration;
					ShowMark(unit, live);
					break;
				case AugmentDefenseSkillKind.MarkVulnerable:
					live.VulnerableUntil = Time + skill.Duration;
					live.VulnerablePower = skill.Power;
					ShowMark(unit, live);
					break;
				case AugmentDefenseSkillKind.PushBack:
					PushBack(unit, live, damage);
					break;
				case AugmentDefenseSkillKind.FreezeArea:
					FreezeArea(unit, live, damage);
					break;
				case AugmentDefenseSkillKind.FireFan:
					SweepFan(unit, live, damage);
					break;
				case AugmentDefenseSkillKind.Soak:
					SoakArea(unit, live);
					break;
				case AugmentDefenseSkillKind.Stitch:
					StitchPair(unit, live);
					break;
			}
		}

		private void EarnGold(AugmentDefenseUnit unit)
		{
			if (unit.Earned >= unit.Definition.Skill.Cap)
				return;
			ledger.Gold++;
			unit.Earned++;
			ShowHalo(unit);
		}

		private void Soak(AugmentDefenseEnemy enemy, AugmentDefenseSkillDefinition skill)
		{
			enemy.WetUntil = Time + skill.Duration;
			enemy.WetPower = skill.Power;
		}

		private void SoakArea(AugmentDefenseUnit unit, AugmentDefenseEnemy center)
		{
			AugmentDefenseSkillDefinition skill = unit.Definition.Skill;
			foreach (AugmentDefenseEnemy enemy in AliveWithin(center.Position, skill.Radius))
			{
				Soak(enemy, skill);
				enemy.Slow = Math.Max(enemy.Slow, skill.Slow);
			}
			ShowCast(AugmentDefenseEffectKind.Ring, unit, center.Position).Radius = skill.Radius;
		}

		private static void Freeze(AugmentDefenseEnemy enemy, AugmentDefenseSkillDefinition skill) =>
			enemy.Freeze = Math.Max(enemy.Freeze, enemy.IsBoss ? skill.BossDuration : skill.Duration);

		private void PushBack(AugmentDefenseUnit unit, AugmentDefenseEnemy center, double damage)
		{
			AugmentDefenseSkillDefinition skill = unit.Definition.Skill;
			foreach (AugmentDefenseEnemy enemy in AliveWithin(center.Position, skill.Radius))
			{
				MoveTo(enemy, enemy.Traveled - (skill.Push * enemy.Definition.PushFactor));
				Hit(enemy, damage * skill.Power, AugmentDefenseDamageKind.Storm, unit);
			}
			ShowCast(AugmentDefenseEffectKind.Ring, unit, center.Position).Radius = skill.Radius;
		}

		private void FreezeArea(AugmentDefenseUnit unit, AugmentDefenseEnemy center, double damage)
		{
			AugmentDefenseSkillDefinition skill = unit.Definition.Skill;
			foreach (AugmentDefenseEnemy enemy in AliveWithin(center.Position, skill.Radius))
			{
				Freeze(enemy, skill);
				Hit(enemy, damage * skill.Power, AugmentDefenseDamageKind.Ice, unit);
			}
			ShowCast(AugmentDefenseEffectKind.Moon, unit, center.Position).Radius = skill.Radius;
		}

		private void SweepFan(AugmentDefenseUnit unit, AugmentDefenseEnemy toward, double damage)
		{
			AugmentDefenseSkillDefinition skill = unit.Definition.Skill;
			AugmentDefensePoint origin = unit.Position;
			double deltaX = toward.Position.X - origin.X;
			double deltaY = toward.Position.Y - origin.Y;
			double length = AugmentDefensePoint.Distance(toward.Position, origin);
			if (length <= 0)
				length = 1;

			List<AugmentDefenseEnemy> targets = AliveWithin(origin, skill.Radius).FindAll(enemy =>
			{
				double dot = ((enemy.Position.X - origin.X) * deltaX) + ((enemy.Position.Y - origin.Y) * deltaY);
				return dot / (Math.Max(1, AugmentDefensePoint.Distance(enemy.Position, origin)) * length) >= skill.Cone;
			});
			double burn = skill.Burn * Math.Pow(Rules.LevelBurn, unit.Level - 1);
			foreach (AugmentDefenseEnemy enemy in MostAdvanced(targets, skill.Cap))
			{
				Ignite(enemy, burn, unit);
				Hit(enemy, damage * skill.Power, AugmentDefenseDamageKind.Fire, unit);
			}

			AugmentDefenseEffect effect = ShowCast(AugmentDefenseEffectKind.Fan, unit, origin);
			effect.To = toward.Position;
			effect.Radius = skill.Radius;
		}

		private void StitchPair(AugmentDefenseUnit unit, AugmentDefenseEnemy first)
		{
			AugmentDefenseSkillDefinition skill = unit.Definition.Skill;
			List<AugmentDefenseEnemy> others = AliveWithin(first.Position, skill.Radius).FindAll(enemy => enemy.Id != first.Id);
			if (others.Count == 0)
				return;
			AugmentDefenseEnemy second = MostAdvanced(others, 1)[0];

			Unstitch(first);
			Unstitch(second);
			Stitch(first, second, unit);
			Stitch(second, first, unit);

			AugmentDefenseEffect effect = ShowCast(AugmentDefenseEffectKind.Stitch, unit, first.Position);
			effect.To = second.Position;
			effect.SourceEnemyId = first.Id;
			effect.TargetEnemyId = second.Id;
			effect.Life = skill.Duration;
			effect.TimeLeft = skill.Duration;
		}

		/// <summary>옛 짝을 풂. 남겨 두면 안 보이는 세 번째 실이 피해를 나눔</summary>
		private void Unstitch(AugmentDefenseEnemy enemy)
		{
			AugmentDefenseEnemy partner = enemies.Find(other => other.Id == enemy.StitchPartnerId);
			if (partner != null && partner.StitchPartnerId == enemy.Id)
				partner.StitchUntil = 0;
		}

		private void Stitch(AugmentDefenseEnemy enemy, AugmentDefenseEnemy partner, AugmentDefenseUnit owner)
		{
			enemy.StitchPartnerId = partner.Id;
			enemy.StitchOwnerId = owner.Id;
			enemy.StitchPower = owner.Definition.Skill.Power;
			enemy.StitchUntil = Time + owner.Definition.Skill.Duration;
		}

		private static List<AugmentDefenseEnemy> MostAdvanced(List<AugmentDefenseEnemy> candidates, int count)
		{
			List<AugmentDefenseEnemy> left = new(candidates);
			List<AugmentDefenseEnemy> picked = new();
			while (picked.Count < count && left.Count > 0)
			{
				int best = 0;
				for (int i = 1; i < left.Count; i++)
				{
					if (left[i].Traveled > left[best].Traveled)
						best = i;
				}
				picked.Add(left[best]);
				left.RemoveAt(best);
			}
			return picked;
		}

		private AugmentDefenseEffect ShowCast(AugmentDefenseEffectKind kind, AugmentDefenseUnit unit, AugmentDefensePoint at)
		{
			unit.SkillCasts++;
			AugmentDefenseEffect effect = Show(kind, at, SHORT_EFFECT, unit.Definition.Family);
			effect.SourceUnitId = unit.Id;
			return effect;
		}

		private void ShowHalo(AugmentDefenseUnit unit) => ShowCast(AugmentDefenseEffectKind.Halo, unit, unit.Position);

		private void ShowMark(AugmentDefenseUnit unit, AugmentDefenseEnemy target) =>
			ShowCast(AugmentDefenseEffectKind.Mark, unit, target.Position).TargetEnemyId = target.Id;
	}
}
