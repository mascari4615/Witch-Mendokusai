using System;

namespace WitchMendokusai
{
	// 화상, 피해, 쓰러짐과 그 연쇄. 상태는 AugmentDefenseBattle.cs
	public sealed partial class AugmentDefenseBattle
	{
		private void Ignite(AugmentDefenseEnemy enemy, double power, AugmentDefenseUnit source)
		{
			if (enemy.IsDead)
				return;
			enemy.Burn = ledger.Find(AugmentDefenseAugmentKind.Embers)?.Duration ?? Rules.BurnDuration;
			if (power < enemy.BurnPower)
				return;
			enemy.BurnPower = power;
			enemy.BurnSourceId = source?.Id ?? 0;
		}

		private void Hit(AugmentDefenseEnemy enemy, double damage, AugmentDefenseDamageKind kind, AugmentDefenseUnit source)
		{
			if (enemy.IsDead)
				return;
			double dealt = TakeDamage(enemy, Amplify(enemy, damage, kind), source ?? currentAttacker, canExecute: true);

			// 꿰맨 짝에게 나눔. 나눈 피해는 다시 나누지 않음
			if (enemy.StitchUntil <= Time)
				return;
			AugmentDefenseEnemy partner = enemies.Find(other => other.Id == enemy.StitchPartnerId && other.IsDead == false);
			if (partner != null)
				TakeDamage(partner, dealt * enemy.StitchPower, board.FindUnit(enemy.StitchOwnerId), canExecute: false);
		}

		private double Amplify(AugmentDefenseEnemy enemy, double damage, AugmentDefenseDamageKind kind)
		{
			if (kind == AugmentDefenseDamageKind.Storm)
			{
				if (enemy.Slow > 0)
					damage *= ledger.Find(AugmentDefenseAugmentKind.Conduct)?.Power ?? 1;
				if (enemy.WetUntil > Time)
				{
					damage *= enemy.WetPower;
					enemy.WetUntil = 0;
				}
			}
			if (enemy.VulnerableUntil > Time)
				damage *= enemy.VulnerablePower;
			if (enemy.Slow > 0 && synergyTiers[AugmentDefenseFamily.Ice] == 2)
				damage *= content.Synergy(AugmentDefenseFamily.Ice).SecondPower;

			damage *= ledger.Find(AugmentDefenseAugmentKind.Overload)?.Power ?? 1;
			damage *= ledger.Find(AugmentDefenseAugmentKind.Reserve)?.Power ?? 1;
			return enemy.ArmorBreakUntil > Time ? damage : damage * enemy.Definition.ArmorFactor;
		}

		/// <returns>실제로 깎은 체력</returns>
		private double TakeDamage(AugmentDefenseEnemy enemy, double damage, AugmentDefenseUnit source, bool canExecute)
		{
			double before = enemy.Health;
			enemy.Health -= damage;
			AugmentDefenseAugmentDefinition execute = ledger.Find(AugmentDefenseAugmentKind.Execute);
			if (canExecute && execute != null && enemy.IsBoss == false && enemy.Health < enemy.MaxHealth * execute.Power)
				enemy.Health = 0;

			double dealt = Math.Max(0, before - Math.Max(0, enemy.Health));
			if (source != null)
				source.RoundDamage += dealt;
			if (enemy.Health <= 0)
				Fall(enemy, source);
			return dealt;
		}

		private void Fall(AugmentDefenseEnemy enemy, AugmentDefenseUnit source)
		{
			enemy.IsDead = true;
			enemy.KillerId = source?.Id ?? 0;
			if (source != null)
				source.RoundKills++;
			ledger.Kills++;
			fallen.Add(enemy);
			RewardKill(enemy, source);

			AugmentDefenseFamily? family = null;
			if (enemy.Burn > 0)
				family = AugmentDefenseFamily.Fire;
			else if (enemy.Slow > 0)
				family = AugmentDefenseFamily.Ice;
			Show(AugmentDefenseEffectKind.Pop, enemy.Position, SHORT_EFFECT, family);
		}

		/// <summary>쓰러진 자리의 연쇄. 파편에 또 쓰러지면 같은 줄 끝에 붙어 이어짐</summary>
		private void ResolveFallen()
		{
			AugmentDefenseAugmentDefinition wildfire = ledger.Find(AugmentDefenseAugmentKind.Wildfire);
			AugmentDefenseAugmentDefinition shatter = ledger.Find(AugmentDefenseAugmentKind.Shatter);
			bool spreadsFire = wildfire != null || synergyTiers[AugmentDefenseFamily.Fire] > 0;
			double fireRadius = wildfire?.Radius ?? content.Synergy(AugmentDefenseFamily.Fire).Radius;

			for (int i = 0; i < fallen.Count; i++)
			{
				AugmentDefenseEnemy enemy = fallen[i];
				if (enemy.Burn > 0 && spreadsFire)
				{
					AugmentDefenseUnit burnSource = board.FindUnit(enemy.BurnSourceId);
					foreach (AugmentDefenseEnemy other in AliveWithin(enemy.Position, fireRadius, includesEdge: false))
						Ignite(other, enemy.BurnPower, burnSource);
					ShowRing(enemy.Position, fireRadius, AugmentDefenseFamily.Fire);
				}
				if (enemy.Slow > 0 && shatter != null)
				{
					AugmentDefenseUnit killer = board.FindUnit(enemy.KillerId);
					foreach (AugmentDefenseEnemy other in AliveWithin(enemy.Position, shatter.Radius, includesEdge: false))
						Hit(other, shatter.Power, AugmentDefenseDamageKind.Ice, killer);
					ShowRing(enemy.Position, shatter.Radius, AugmentDefenseFamily.Ice);
				}
			}
			fallen.Clear();
		}
	}
}
