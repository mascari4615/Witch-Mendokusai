using UnityEngine;

namespace WitchMendokusai
{
	// 도전의 종 30초 웨이브 증폭 타이머, 오버타임/일일 챌린지 배율 통합
	public partial class MonsterSpawner
	{
		private float challengeBellRemainingSeconds;
		private int challengeBellTier;
		private Vector3 challengeBellOrigin;
		private int lastChallengeTickSecond = -1;

		public bool IsChallengeBellActive => challengeBellRemainingSeconds > 0f;
		public int ChallengeBellRemainingWholeSeconds => Mathf.CeilToInt(challengeBellRemainingSeconds);

		private void ResetChallengeBell()
		{
			challengeBellRemainingSeconds = 0f;
			challengeBellTier = 0;
			challengeBellOrigin = Vector3.zero;
			lastChallengeTickSecond = -1;
		}

		private void StartChallengeBell(Vector3 origin)
		{
			if (IsChallengeBellActive)
				challengeBellTier++;
			else
				challengeBellTier = 0;
			challengeBellRemainingSeconds = ChallengeBellRules.DEFAULT_DURATION_SECONDS;
			challengeBellOrigin = origin;
			lastChallengeTickSecond = -1;
			CombatSfx.Play(CombatSfxEvent.ClearBlast, origin);
			if (UIManager.TryGetExistingInstance(out UIManager bellUi))
				bellUi.PopText("도전의 종! 30초 2배 웨이브", TextType.Warning, origin + Vector3.up * 2.0f);
		}

		private void UpdateChallengeBell()
		{
			if (challengeBellRemainingSeconds <= 0f)
				return;

			float step = DungeonContext.TimeUpdateInterval.Milliseconds / 1000f;
			if (ChallengeBellRules.StepChallenge(ref challengeBellRemainingSeconds, step) == false)
			{
				int wholeSec = ChallengeBellRemainingWholeSeconds;
				if (wholeSec <= 5 && wholeSec > 0 && wholeSec != lastChallengeTickSecond)
				{
					lastChallengeTickSecond = wholeSec;
					UiSfx.Play(UiSfxEvent.Confirm);
				}
				return;
			}

			int chestCount = ChallengeBellRules.GuaranteedChestCount(challengeBellTier);
			Vector3 dropPos = playerProvider != null && playerProvider.Current != null
				? playerProvider.Current.transform.position
				: challengeBellOrigin;
			for (int i = 0; i < chestCount; i++)
				gameLogic.SpawnChest(dropPos);
			CombatSfx.Play(CombatSfxEvent.ClearBlast, dropPos);
			if (UIManager.TryGetExistingInstance(out UIManager clearUi))
				clearUi.PopText("도전 완료! 상자 보상", TextType.Warning, dropPos + Vector3.up * 2.0f);
			challengeBellTier = 0;
			lastChallengeTickSecond = -1;
		}

		private float ExtraSpawnRateMultiplier()
		{
			float mult = 1f;
			if (dungeonManager != null)
			{
				if (dungeonManager.Context != null && dungeonManager.Context.IsOvertime)
					mult *= dungeonManager.Context.OvertimeScaling.SpawnRateMultiplier;
				mult *= dungeonManager.DailySpawnRateMultiplier;
			}
			if (IsChallengeBellActive)
				mult *= ChallengeBellRules.SPAWN_RATE_MULTIPLIER;
			return mult;
		}

		private float OvertimeHealthMultiplier()
		{
			if (dungeonManager != null && dungeonManager.Context != null && dungeonManager.Context.IsOvertime)
				return dungeonManager.Context.OvertimeScaling.HealthMultiplier;
			return 1f;
		}
	}
}
