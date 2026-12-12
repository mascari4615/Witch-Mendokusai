namespace WitchMendokusai
{
	// 카드 계열 시너지 세트와 만렙 오버클럭 능력치 실시간 동기화
	public partial class CardManager
	{
		private CardSynergyBonuses appliedSynergyAndOverclock;
		private int overclockStacks;
		private string cachedSynergyBadgeText = string.Empty;

		public int OverclockStacks => overclockStacks;
		public CardSynergyBonuses AppliedSynergyAndOverclock => appliedSynergyAndOverclock;
		public string ActiveSynergyBadgeText => cachedSynergyBadgeText;

		private void SyncSynergyAndOverclockBonuses()
		{
			UnitStat playerStat = playerProvider?.Current?.UnitStat;
			if (playerStat == null || soManager == null || soManager.SelectedCardBuffer == null)
				return;

			CardSynergyBonuses synergy = CardSynergyRules.ComputeTotalBonuses(soManager.SelectedCardBuffer.Data);
			CardSynergyBonuses overclock = CardOverclockRules.ComputeBonuses(overclockStacks);
			CardSynergyBonuses target = new(
				synergy.DamageBonus + overclock.DamageBonus,
				synergy.AttackSpeedBonus + overclock.AttackSpeedBonus,
				synergy.CriticalChance + overclock.CriticalChance,
				synergy.MovementSpeed + overclock.MovementSpeed);

			ApplySynergyDelta(playerStat, target);
			cachedSynergyBadgeText = CardSynergyRules.FormatActiveBadges(soManager.SelectedCardBuffer.Data, overclockStacks);
		}

		private void GrantOverclock(int stacks)
		{
			if (stacks <= 0)
				return;
			overclockStacks += stacks;
			SyncSynergyAndOverclockBonuses();
		}

		private void ResetSynergyAndOverclockBonuses()
		{
			overclockStacks = 0;
			cachedSynergyBadgeText = string.Empty;
			UnitStat playerStat = playerProvider?.Current?.UnitStat;
			if (playerStat != null)
				ApplySynergyDelta(playerStat, default);
			else
				appliedSynergyAndOverclock = default;
		}

		private void ApplySynergyDelta(UnitStat playerStat, CardSynergyBonuses target)
		{
			int damageDelta = target.DamageBonus - appliedSynergyAndOverclock.DamageBonus;
			int attackSpeedDelta = target.AttackSpeedBonus - appliedSynergyAndOverclock.AttackSpeedBonus;
			int critDelta = target.CriticalChance - appliedSynergyAndOverclock.CriticalChance;
			int moveDelta = target.MovementSpeed - appliedSynergyAndOverclock.MovementSpeed;

			if (damageDelta != 0)
				playerStat[UnitStatType.DAMAGE_BONUS] += damageDelta;
			if (attackSpeedDelta != 0)
				playerStat[UnitStatType.ATTACK_SPEED_BONUS] += attackSpeedDelta;
			if (critDelta != 0)
				playerStat[UnitStatType.CRITICAL_CHANCE] += critDelta;
			if (moveDelta != 0)
				playerStat[UnitStatType.MOVEMENT_SPEED] += moveDelta;

			appliedSynergyAndOverclock = target;
		}
	}
}
