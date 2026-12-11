using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class CardSynergyRulesTests
	{
		private readonly List<CardData> createdCards = new();

		[TearDown]
		public void TearDown()
		{
			for (int i = 0; i < createdCards.Count; i++)
			{
				if (createdCards[i] != null)
					Object.DestroyImmediate(createdCards[i]);
			}
			createdCards.Clear();
		}

		private CardData MakeCard(int id, string name, SurvivalUIKind kind, int maxStack = 5)
		{
			CardData card = CardData.CreateRuntime(id, name, "테스트 설명", null, new List<EffectInfo>(), maxStack, CardRarity.Common, kind);
			createdCards.Add(card);
			return card;
		}

		[Test]
		public void TierForCount_FollowsTwoAndFourSetThresholds()
		{
			Assert.AreEqual(0, CardSynergyRules.TierForCount(0));
			Assert.AreEqual(0, CardSynergyRules.TierForCount(1));
			Assert.AreEqual(1, CardSynergyRules.TierForCount(2));
			Assert.AreEqual(1, CardSynergyRules.TierForCount(3));
			Assert.AreEqual(2, CardSynergyRules.TierForCount(4));
			Assert.AreEqual(2, CardSynergyRules.TierForCount(5));
			Assert.AreEqual(3, CardSynergyRules.TierForCount(6));
			Assert.AreEqual(3, CardSynergyRules.TierForCount(8));
		}

		[Test]
		public void ComputeTotalBonuses_AggregatesMultipleKinds()
		{
			List<CardData> selected = new()
			{
				MakeCard(1, "화력A", SurvivalUIKind.Damage),
				MakeCard(2, "화력B", SurvivalUIKind.Damage),
				MakeCard(3, "속도A", SurvivalUIKind.Speed),
				MakeCard(4, "속도B", SurvivalUIKind.Speed),
				MakeCard(5, "속도C", SurvivalUIKind.Speed),
				MakeCard(6, "속도D", SurvivalUIKind.Speed),
			};

			CardSynergyBonuses bonuses = CardSynergyRules.ComputeTotalBonuses(selected);

			Assert.AreEqual(10, bonuses.DamageBonus);
			Assert.AreEqual(12, bonuses.AttackSpeedBonus);
			Assert.AreEqual(0, bonuses.CriticalChance);
			Assert.AreEqual(16, bonuses.MovementSpeed);
		}

		[Test]
		public void TryFormatSynergyPreview_HighlightsActivationAtTwoAndFourSet()
		{
			CardData cardA = MakeCard(10, "연쇄A", SurvivalUIKind.Count);
			CardData cardB = MakeCard(11, "연쇄B", SurvivalUIKind.Count);
			List<CardData> selected = new() { cardA };

			bool hasPreview = CardSynergyRules.TryFormatSynergyPreview(cardB, selected, out string text, out bool activates);

			Assert.IsTrue(hasPreview);
			Assert.IsTrue(activates);
			StringAssert.Contains("시너지 발동!", text);
			StringAssert.Contains("연쇄 2세트", text);
		}

		[Test]
		public void TryFormatSynergyPreview_ShowsProgressBeforeThreshold()
		{
			CardData cardA = MakeCard(12, "강타A", SurvivalUIKind.Damage);
			List<CardData> selected = new();

			bool hasPreview = CardSynergyRules.TryFormatSynergyPreview(cardA, selected, out string text, out bool activates);

			Assert.IsTrue(hasPreview);
			Assert.IsFalse(activates);
			StringAssert.Contains("강타 시너지 0 → 1 / 2", text);
		}

		[Test]
		public void CardOverclockRules_ScalesLinearlyWithStacks()
		{
			CardSynergyBonuses zero = CardOverclockRules.ComputeBonuses(0);
			CardSynergyBonuses three = CardOverclockRules.ComputeBonuses(3);

			Assert.AreEqual(0, zero.DamageBonus);
			Assert.AreEqual(0, zero.CriticalChance);
			Assert.AreEqual(18, three.DamageBonus);
			Assert.AreEqual(12, three.CriticalChance);
		}
	}
}
