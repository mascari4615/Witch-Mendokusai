using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class Wave5MetaSystemsTests
	{
		private readonly List<CardData> createdCards = new();

		[TearDown]
		public void TearDown()
		{
			for (int i = 0; i < createdCards.Count; i++)
			{
				if (createdCards[i] != null)
					UnityEngine.Object.DestroyImmediate(createdCards[i]);
			}
			createdCards.Clear();
		}

		[Test]
		public void DailyChallenge_IsDeterministicPerDateAndVariesAcrossDates()
		{
			DateTime dayA = new(2026, 12, 11);
			DateTime dayB = new(2026, 12, 12);

			DailyChallengeSpec specA1 = DailyChallengeRules.SpecForDate(dayA);
			DailyChallengeSpec specA2 = DailyChallengeRules.SpecForDate(dayA);
			DailyChallengeSpec specB = DailyChallengeRules.SpecForDate(dayB);

			Assert.AreEqual(20261211, specA1.DateKey);
			Assert.AreEqual(specA1.Seed, specA2.Seed);
			Assert.AreEqual(specA1.ModifierId, specA2.ModifierId);
			Assert.AreNotEqual(specA1.Seed, specB.Seed);
			Assert.IsFalse(string.IsNullOrEmpty(specA1.Title));
		}

		[Test]
		public void BuildSnapshotFormatter_IncludesHeaderTopWeaponsAndSynergy()
		{
			CardData card1 = CardData.CreateRuntime(101, "강타1", "설명", null, new List<EffectInfo>(), 5, CardRarity.Common, SurvivalUIKind.Damage);
			CardData card2 = CardData.CreateRuntime(102, "강타2", "설명", null, new List<EffectInfo>(), 5, CardRarity.Common, SurvivalUIKind.Damage);
			createdCards.Add(card1);
			createdCards.Add(card2);

			DungeonRecord record = new()
			{
				PlayTime = new TimeSpan(0, 8, 30),
				Level = 18,
				KillCount = 420,
				BossKillCount = 1,
				Nyang = 350,
				IsCleared = true,
				TotalDamage = 120000,
				MaxSingleHit = 4500,
				EquipmentDamages = new[]
				{
					new EquipmentDamageSummary(10, 80000, 100, 20, 4500, 0.666f, 156.8f),
					new EquipmentDamageSummary(20, 40000, 90, 10, 2100, 0.333f, 78.4f),
				},
			};

			string text = BuildSnapshotFormatter.Format(
				"숲 던전",
				"욘",
				record,
				new List<CardData> { card1, card2 },
				id => id == 10 ? "마법 지팡이" : "별빛 검");

			StringAssert.Contains("[숲 던전] 욘 / 클리어 (08:30)", text);
			StringAssert.Contains("마법 지팡이", text);
			StringAssert.Contains("시너지: 공격력 +10%", text);
		}

		[Test]
		public void RunLoadoutPresetBook_RoundTripsAndIgnoresMalformedLines()
		{
			RunLoadoutPresetBook book = new();
			Assert.IsTrue(book.SaveSlot(0, new LoadoutPresetSlot("화력 세팅", 2, 3, new[] { 10, 20, 30 }, new[] { 1, 4 })));
			Assert.IsTrue(book.SaveSlot(2, new LoadoutPresetSlot("스피드런", 3, 0, new[] { 11 }, Array.Empty<int>())));
			Assert.IsFalse(book.SaveSlot(3, new LoadoutPresetSlot("범위 초과", 0, 0, null, null)));

			string serialized = book.SerializeToText() + "invalid_line\n99|bad|0|0||\n";
			RunLoadoutPresetBook restored = RunLoadoutPresetBook.DeserializeFromText(serialized);

			Assert.IsTrue(restored.TryLoadSlot(0, out LoadoutPresetSlot slot0));
			Assert.AreEqual("화력 세팅", slot0.Name);
			Assert.AreEqual(2, slot0.DollId);
			Assert.AreEqual(3, slot0.ThreatLevel);
			CollectionAssert.AreEqual(new[] { 10, 20, 30 }, slot0.EquipmentIds);
			CollectionAssert.AreEqual(new[] { 1, 4 }, slot0.ConstraintIds);

			Assert.IsFalse(restored.TryLoadSlot(1, out LoadoutPresetSlot _));
			Assert.IsTrue(restored.TryLoadSlot(2, out LoadoutPresetSlot slot2));
			Assert.AreEqual("스피드런", slot2.Name);
		}

		[Test]
		public void DollTraitPassiveRules_ReturnsDistinctAndFallbackSpecs()
		{
			DollTraitPassiveSpec doll0 = DollTraitPassiveRules.ResolveForDollId(0);
			DollTraitPassiveSpec doll1 = DollTraitPassiveRules.ResolveForDollId(1);
			DollTraitPassiveSpec fallback = DollTraitPassiveRules.ResolveForDollId(999);

			Assert.AreNotEqual(doll0.Name, doll1.Name);
			Assert.Greater(doll0.CriticalChance, 0);
			Assert.Greater(doll1.AttackSpeedBonus, 0);
			Assert.Greater(fallback.DamageBonus, 0);
		}
	}
}
