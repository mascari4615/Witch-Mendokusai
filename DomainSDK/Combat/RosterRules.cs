using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	// 몬스터 분류. 출현 로스터가 분류별 가중치로 먼저 한 분류를 뽑고, 그 안에서 종을 뽑음
	public enum MonsterCategory
	{
		// 흔한 잡몹
		Basic = 0,
		// 중간 크기 위협
		Mini = 1,
		// 보스급
		Champion = 2,
	}

	// 로스터 한 칸의 판정 입력. 몬스터 에셋 없이 시험할 수 있게 값만 뽑은 것
	public readonly struct RosterCandidate
	{
		public MonsterCategory Category { get; }
		public float Weight { get; }
		public int MinMinute { get; }

		public RosterCandidate(MonsterCategory category, float weight, int minMinute)
		{
			Category = category;
			Weight = weight;
			MinMinute = minMinute;
		}
	}

	// 분류별 가중치. 0 이하인 분류는 뽑히지 않음
	public readonly struct CategoryWeights
	{
		public float Basic { get; }
		public float Mini { get; }
		public float Champion { get; }

		public CategoryWeights(float basic, float mini, float champion)
		{
			Basic = basic;
			Mini = mini;
			Champion = champion;
		}

		public float Of(MonsterCategory category)
		{
			switch (category)
			{
				case MonsterCategory.Basic:
					return Basic;
				case MonsterCategory.Mini:
					return Mini;
				case MonsterCategory.Champion:
					return Champion;
				default:
					throw new ArgumentOutOfRangeException(nameof(category), category, "알 수 없는 분류");
			}
		}
	}

	// 출현 로스터에서 한 마리 고르는 순수 판정. 엔진 무관, 무작위 값은 밖에서 받아 결과가 정해져 있음
	public static class RosterRules
	{
		public const int NONE = -1;
		private const int CATEGORY_COUNT = 3;

		// 후보가 없는 분류는 가중치와 상관없이 빠지고 남은 분류끼리 다시 비율을 잡음
		// 반환은 candidates 의 번호. 고를 수 있는 것이 없으면 NONE
		// categoryRoll, entryRoll 은 0 이상 1 미만
		public static int Pick(IReadOnlyList<RosterCandidate> candidates, CategoryWeights categoryWeights, int minute, float categoryRoll, float entryRoll)
		{
			float totalCategoryWeight = 0f;
			for (int categoryIndex = 0; categoryIndex < CATEGORY_COUNT; categoryIndex++)
			{
				totalCategoryWeight += SelectableCategoryWeight(candidates, categoryWeights, (MonsterCategory)categoryIndex, minute);
			}
			if (totalCategoryWeight <= 0f)
			{
				return NONE;
			}

			MonsterCategory picked = PickCategory(candidates, categoryWeights, minute, Clamp01(categoryRoll) * totalCategoryWeight);
			return PickEntry(candidates, picked, minute, entryRoll);
		}

		// 분류가 정하는 체력 배율. 중간 분류만 키우고 나머지는 자산 체력 그대로
		// miniMultiplier 는 1 이상이어야 함 (작아지는 중간 분류는 뜻이 없음)
		public static float HealthMultiplier(MonsterCategory category, float miniMultiplier)
		{
			if (miniMultiplier < 1f)
			{
				throw new ArgumentOutOfRangeException(nameof(miniMultiplier), miniMultiplier, "중간 분류 체력 배율은 1 이상이어야 함");
			}
			return category == MonsterCategory.Mini ? miniMultiplier : 1f;
		}

		// 분류가 정하는 몸 크기 배율. 중간 분류만 키우고 나머지는 자산 크기 그대로
		// miniMultiplier 는 1 이상이어야 함 (작아지는 중간 분류는 뜻이 없음)
		public static float SizeMultiplier(MonsterCategory category, float miniMultiplier)
		{
			if (miniMultiplier < 1f)
			{
				throw new ArgumentOutOfRangeException(nameof(miniMultiplier), miniMultiplier, "중간 분류 크기 배율은 1 이상이어야 함");
			}
			return category == MonsterCategory.Mini ? miniMultiplier : 1f;
		}

		public static bool IsAvailable(RosterCandidate candidate, int minute) => candidate.Weight > 0f && minute >= candidate.MinMinute;

		private static float SelectableCategoryWeight(IReadOnlyList<RosterCandidate> candidates, CategoryWeights categoryWeights, MonsterCategory category, int minute)
		{
			if (EntryWeightSum(candidates, category, minute) <= 0f)
			{
				return 0f;
			}
			return Math.Max(0f, categoryWeights.Of(category));
		}

		private static float EntryWeightSum(IReadOnlyList<RosterCandidate> candidates, MonsterCategory category, int minute)
		{
			float sum = 0f;
			for (int index = 0; index < candidates.Count; index++)
			{
				if (candidates[index].Category == category && IsAvailable(candidates[index], minute))
				{
					sum += candidates[index].Weight;
				}
			}
			return sum;
		}

		private static MonsterCategory PickCategory(IReadOnlyList<RosterCandidate> candidates, CategoryWeights categoryWeights, int minute, float target)
		{
			MonsterCategory lastSelectable = MonsterCategory.Basic;
			float cumulative = 0f;
			for (int categoryIndex = 0; categoryIndex < CATEGORY_COUNT; categoryIndex++)
			{
				MonsterCategory category = (MonsterCategory)categoryIndex;
				float weight = SelectableCategoryWeight(candidates, categoryWeights, category, minute);
				if (weight <= 0f)
				{
					continue;
				}
				lastSelectable = category;
				cumulative += weight;
				if (target < cumulative)
				{
					return category;
				}
			}
			// 부동소수 오차로 목표가 합을 넘은 경우
			return lastSelectable;
		}

		private static int PickEntry(IReadOnlyList<RosterCandidate> candidates, MonsterCategory category, int minute, float entryRoll)
		{
			float target = Clamp01(entryRoll) * EntryWeightSum(candidates, category, minute);
			int lastAvailable = NONE;
			float cumulative = 0f;
			for (int index = 0; index < candidates.Count; index++)
			{
				if (candidates[index].Category != category || IsAvailable(candidates[index], minute) == false)
				{
					continue;
				}
				lastAvailable = index;
				cumulative += candidates[index].Weight;
				if (target < cumulative)
				{
					return index;
				}
			}
			return lastAvailable;
		}

		private static float Clamp01(float value) => Math.Min(1f, Math.Max(0f, value));
	}
}
