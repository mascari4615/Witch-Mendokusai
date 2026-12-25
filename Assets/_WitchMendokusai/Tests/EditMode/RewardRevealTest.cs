using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public class RewardRevealTest
	{
		private readonly RewardRevealTiming timing = new();
		private readonly List<CardData> created = new();

		[TearDown]
		public void TearDown()
		{
			foreach (CardData card in created)
				Object.DestroyImmediate(card);
			created.Clear();
		}

		private CardData Card(int id)
		{
			CardData card = CardData.CreateRuntime(id, "card", "", null, new List<EffectInfo>(), 5, CardRarity.Common, SurvivalUIKind.Count);
			created.Add(card);
			return card;
		}

		[Test]
		public void Beats_go_anticipation_hold_burst_then_cards()
		{
			RewardRevealBeats beats = new(timing, new[] { CardRevealTier.Common, CardRevealTier.Rare }, true);

			Assert.AreEqual(CardRevealTier.Rare, beats.Best);
			Assert.Greater(beats.HoldAt, 0f);
			Assert.Greater(beats.BurstAt, beats.HoldAt);
			Assert.AreEqual(timing.BurstAt.y, beats.BurstAt, 0.0001f);
			Assert.GreaterOrEqual(beats.FlyAt(0), beats.BurstAt);
			Assert.Greater(beats.RevealAt(0), beats.LandAt(1));
			Assert.Greater(beats.RevealAt(1), beats.RevealAt(0));
			Assert.Greater(beats.End, beats.RevealAt(1));
		}

		[Test]
		public void Only_the_last_epic_is_held_and_revealed_last()
		{
			RewardRevealBeats beats = new(timing, new[] { CardRevealTier.Epic, CardRevealTier.Common, CardRevealTier.Epic, CardRevealTier.Rare }, true);

			Assert.AreEqual(2, beats.HeldIndex);
			for (int i = 0; i < 4; i++)
				if (i != beats.HeldIndex)
					Assert.Less(beats.RevealAt(i), beats.HeldAt);
			Assert.AreEqual(beats.HeldAt + timing.EpicHold, beats.FlipAt(2), 0.0001f);
			Assert.GreaterOrEqual(beats.End, beats.RevealAt(2) + timing.CoinSounds * timing.CoinSoundGap - 0.0001f);
		}

		[Test]
		public void Without_a_back_landing_is_the_reveal()
		{
			RewardRevealBeats beats = new(timing, new[] { CardRevealTier.Common, CardRevealTier.Epic }, false);

			Assert.AreEqual(-1, beats.HeldIndex);
			Assert.AreEqual(beats.LandAt(1), beats.RevealAt(1), 0.0001f);
		}

		[Test]
		public void Unskippable_reveal_only_consumes_input()
		{
			RewardInputGate gate = new();
			gate.StartReveal(0.2f, false, 0.25f);

			Assert.IsFalse(gate.Press(10f, 5f, false));
			Assert.IsTrue(gate.Blocks(10f, 1));
			gate.Finish();
			Assert.IsFalse(gate.Blocks(10f, 2));
		}

		[Test]
		public void Skip_waits_for_the_guard_and_then_locks_choices()
		{
			RewardInputGate gate = new();
			gate.StartReveal(0.2f, true, 0.25f);

			Assert.IsFalse(gate.Press(10f, 0.1f, false));
			Assert.IsTrue(gate.Press(10.2f, 0.3f, false));
			gate.Finish();
			Assert.IsTrue(gate.Blocks(10.4f, 5));
			Assert.IsFalse(gate.Blocks(10.5f, 6));
		}

		[Test]
		public void Click_held_through_the_reveal_does_not_choose_on_release()
		{
			RewardInputGate gate = new();
			gate.StartReveal(0f, false, 0f);
			gate.Press(1f, 1f, true);
			gate.Finish();

			gate.Track(true, 10);
			Assert.IsTrue(gate.Blocks(2f, 10));
			gate.Track(false, 11);
			Assert.IsTrue(gate.Blocks(2f, 11));
			Assert.IsFalse(gate.Blocks(2f, 12));
		}

		[Test]
		public void Held_cards_before_a_chest_reward_exclude_it_and_later_rewards()
		{
			CardData first = Card(1);
			CardData second = Card(2);
			ChestReward[] rewards = { new() { Card = first }, new() { Nyang = 20 }, new() { Card = first }, new() { Card = second } };
			CardData[] held = { first, first, first, second };

			Assert.AreEqual(1, ChestRewardScreen.HeldBefore(rewards, held, 0).Count);
			Assert.AreEqual(2, ChestRewardScreen.HeldBefore(rewards, held, 2).Count);
			Assert.AreEqual(3, ChestRewardScreen.HeldBefore(rewards, held, 3).Count);
		}
	}
}
