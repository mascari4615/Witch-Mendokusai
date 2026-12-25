using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 공개 한 번의 시각표. 기대, 멈춤, 터짐 뒤에 카드가 날아와 드러남
	// - 뒷면이 있으면 모두 자리 잡은 뒤 일반, 희귀, 영웅 순서로 뒤집힘. 영웅 여럿이면 마지막 한 장만 뜸을 들임
	// - 뒷면이 없으면 자리 잡는 순간이 드러나는 순간
	public sealed class RewardRevealBeats
	{
		private readonly float[] flyAt;
		private readonly float[] flipAt;
		private readonly float[] revealAt;
		private readonly float fly;

		public CardRevealTier Best { get; }
		public float HoldAt { get; }
		public float BurstAt { get; }
		// 뜸 들이는 카드. 없으면 -1
		public int HeldIndex { get; } = -1;
		public float HeldAt { get; }
		public float End { get; }

		public RewardRevealBeats(RewardRevealTiming timing, IReadOnlyList<CardRevealTier> tiers, bool hasBack)
		{
			if (tiers.Count == 0)
				throw new ArgumentException("공개할 카드가 없음", nameof(tiers));

			for (int i = 0; i < tiers.Count; i++)
			{
				if (tiers[i] > Best)
					Best = tiers[i];
				if (hasBack && tiers[i] >= CardRevealTier.Epic)
					HeldIndex = i;
			}

			fly = timing.Fly;
			BurstAt = RewardRevealTiming.ByTier(timing.BurstAt, Best);
			HoldAt = Mathf.Max(0f, BurstAt - timing.Hold);

			flyAt = new float[tiers.Count];
			flipAt = new float[tiers.Count];
			revealAt = new float[tiers.Count];
			for (int i = 0; i < tiers.Count; i++)
			{
				flyAt[i] = BurstAt + timing.Stagger * i;
				flipAt[i] = revealAt[i] = LandAt(i);
			}

			float last = LandAt(tiers.Count - 1);
			if (hasBack)
			{
				float start = last + timing.FlipDelay;
				bool hasCommon = false;
				foreach (CardRevealTier tier in tiers)
					hasCommon |= tier == CardRevealTier.Common;
				float rareAt = hasCommon ? start + timing.RareDelay : start;

				last = start;
				for (int i = 0; i < tiers.Count; i++)
				{
					if (i == HeldIndex)
						continue;
					flipAt[i] = tiers[i] == CardRevealTier.Common ? start : rareAt;
					last = Mathf.Max(last, flipAt[i] + timing.Flip);
				}
				if (HeldIndex >= 0)
				{
					HeldAt = last;
					flipAt[HeldIndex] = HeldAt + timing.EpicHold;
					last = flipAt[HeldIndex] + timing.Flip;
				}
				for (int i = 0; i < tiers.Count; i++)
					revealAt[i] = flipAt[i] + timing.Flip * 0.5f;
			}
			End = last + timing.Settle;
			// 동전 소리가 도중에 끊기지 않게
			if (HeldIndex >= 0)
				End = Mathf.Max(End, revealAt[HeldIndex] + timing.CoinSounds * timing.CoinSoundGap);
		}

		public float FlyAt(int index) => flyAt[index];
		public float LandAt(int index) => flyAt[index] + fly;
		public float FlipAt(int index) => flipAt[index];
		// 앞면이 처음 보이는 순간. 등급 소리와 불꽃이 나는 때
		public float RevealAt(int index) => revealAt[index];
	}
}
