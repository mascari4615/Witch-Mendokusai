using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public class CardTooltipModelTest
	{
		private readonly List<Object> created = new();

		[TearDown]
		public void TearDown()
		{
			foreach (Object item in created)
				Object.DestroyImmediate(item);
			created.Clear();
		}

		private EffectInfo Stat(UnitStatType type, int value)
		{
			UnitStatData data = ScriptableObject.CreateInstance<UnitStatData>();
			data.Type = type;
			created.Add(data);
			return new EffectInfo { Type = EffectType.UnitStat, Data = data, ArithmeticOperator = ArithmeticOperator.Add, Value = value };
		}

		private CardData Card(string description, params EffectInfo[] effects)
		{
			CardData card = CardData.CreateRuntime(1, "시험 카드", description, null, new List<EffectInfo>(effects), 3, CardRarity.Rare, SurvivalUIKind.Count);
			created.Add(card);
			return card;
		}

		[Test]
		public void Stat_effects_become_lines_without_repeating_the_description()
		{
			CardData card = Card("개수 +{0}, 피해 +{1}%", Stat(UnitStatType.SWORD_COUNT, 1), Stat(UnitStatType.SWORD_DAMAGE_BONUS, 20));

			CardTooltipModel model = CardTooltipModel.From(card, null, null);

			Assert.AreEqual(2, model.Stats.Count);
			Assert.AreEqual("+1", model.Stats[0].Value);
			Assert.AreEqual("검 수", model.Stats[0].Label);
			Assert.AreEqual("+20%", model.Stats[1].Value);
			Assert.AreEqual(CardStatIcon.Damage, model.Stats[1].Icon);
			Assert.IsNull(model.Special);
		}

		[Test]
		public void Mechanic_line_stays_while_summary_and_unlock_lines_are_dropped()
		{
			CardData card = Card("검 수 +{0}\n4번째 공격마다 전방위 베기\n검 수 강화 3회 후 등장. 한 판에 1회.", Stat(UnitStatType.SWORD_COUNT, 2));

			CardTooltipModel model = CardTooltipModel.From(card, null, null);

			Assert.AreEqual("4번째 공격마다 전방위 베기", model.Special);
		}

		[Test]
		public void Card_without_stat_effects_shows_its_description()
		{
			CardData card = Card("특별한 힘");

			CardTooltipModel model = CardTooltipModel.From(card, null, null);

			Assert.AreEqual(0, model.Stats.Count);
			Assert.AreEqual("특별한 힘", model.Special);
		}

		[Test]
		public void Zero_change_shows_the_description_instead_of_a_stat_line()
		{
			CardData card = Card("무기가 바뀜", Stat(UnitStatType.DAMAGE_BONUS, 0));

			CardTooltipModel model = CardTooltipModel.From(card, null, null);

			Assert.AreEqual(0, model.Stats.Count);
			Assert.AreEqual("무기가 바뀜", model.Special);
		}

		[Test]
		public void Stack_counts_owned_copies_and_stops_at_max()
		{
			CardData card = Card("x", Stat(UnitStatType.DAMAGE_BONUS, 5));

			CardTooltipModel first = CardTooltipModel.From(card, new List<CardData>(), null);
			CardTooltipModel full = CardTooltipModel.From(card, new List<CardData> { card, card, card }, null);

			Assert.AreEqual(0, first.Stack);
			Assert.AreEqual(1, first.NextStack);
			Assert.AreEqual(3, full.NextStack);
		}
	}
}
