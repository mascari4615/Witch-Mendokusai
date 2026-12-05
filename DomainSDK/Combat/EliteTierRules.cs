using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	// 정예 층 한 칸의 판정 입력. 에셋 없이 시험할 수 있게 값만 뽑은 것
	public readonly struct EliteTierCandidate
	{
		public float Weight { get; }
		public int MinMinute { get; }
		public float CostMultiplier { get; }

		public EliteTierCandidate(float weight, int minMinute, float costMultiplier)
		{
			Weight = weight;
			MinMinute = minMinute;
			CostMultiplier = costMultiplier;
		}
	}

	// 예산 방식에서 뽑힌 몬스터가 일반으로 나올지 어느 정예 층으로 나올지 정하는 순수 판정. 엔진 무관
	public static class EliteTierRules
	{
		public const int REGULAR = -1;

		// 일반 가중치와 후보 층 가중치로 한 칸을 뽑음. 반환은 tiers 의 번호, 일반이면 REGULAR
		// 후보 층은 가중치가 있고 최소 분이 지났고 (기본 값 x 배율) 이 상한을 넘지 않을 때만. 넘으면 감독관이 영영 못 사므로 처음부터 뺌
		// roll 은 0 이상 1 이하. 합이 0 이하면 일반
		public static int Pick(IReadOnlyList<EliteTierCandidate> tiers, float regularWeight, int minute, float baseCost, float creditCap, float roll)
		{
			float regular = Math.Max(0f, regularWeight);
			float total = regular;
			for (int index = 0; index < tiers.Count; index++)
			{
				if (IsSelectable(tiers[index], minute, baseCost, creditCap))
				{
					total += tiers[index].Weight;
				}
			}
			if (total <= 0f)
			{
				return REGULAR;
			}

			float target = Math.Min(1f, Math.Max(0f, roll)) * total;
			if (target < regular)
			{
				return REGULAR;
			}

			float cumulative = regular;
			int lastSelectable = REGULAR;
			for (int index = 0; index < tiers.Count; index++)
			{
				if (IsSelectable(tiers[index], minute, baseCost, creditCap) == false)
				{
					continue;
				}
				lastSelectable = index;
				cumulative += tiers[index].Weight;
				if (target < cumulative)
				{
					return index;
				}
			}
			// 부동소수 오차로 목표가 합을 넘은 경우
			return lastSelectable;
		}

		// 층의 한 마리 값. 배율은 1 미만으로 내려가지 않음
		public static float Cost(float baseCost, float costMultiplier) => baseCost * Math.Max(1f, costMultiplier);

		private static bool IsSelectable(EliteTierCandidate tier, int minute, float baseCost, float creditCap) =>
			tier.Weight > 0f && minute >= tier.MinMinute && Cost(baseCost, tier.CostMultiplier) <= creditCap;
	}
}
