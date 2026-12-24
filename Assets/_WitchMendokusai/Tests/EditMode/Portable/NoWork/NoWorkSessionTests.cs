using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>규칙의 약속과 저장, 화면 글</summary>
	public class NoWorkSessionTests
	{
		private const int SEED = 4615;
		private const double RICH = 1e6;

		private static NoWorkSession Create(Action<NoWorkState> prepare = null)
		{
			NoWorkContent content = NoWorkContentFile.Load();
			NoWorkState state = NoWorkState.CreateNew(content);
			prepare?.Invoke(state);
			return new NoWorkSession(content, state, new NoWorkRandom(SEED));
		}

		private static void Run(NoWorkSession session, double seconds)
		{
			for (double left = seconds; left > 0; left -= session.Content.Rules.MaxStep)
				session.Advance(session.Content.Rules.MaxStep);
		}

		private static void RunUntilReady(NoWorkSession session)
		{
			for (int i = 0; i < 1000 && (session.State.Jobs.Count == 0 || session.State.Jobs[0].Phase != NoWorkJobPhase.Ready); i++)
				session.Advance(session.Content.Rules.MaxStep);
			Assert.That(session.State.Jobs[0].Phase, Is.EqualTo(NoWorkJobPhase.Ready));
		}

		[Test]
		public void Content_has_every_kind_and_every_text()
		{
			NoWorkContent content = NoWorkContentFile.Load();
			Assert.That(content.Upgrades.Select(upgrade => upgrade.Kind), Is.EqualTo(Enum.GetValues(typeof(NoWorkUpgradeKind))));
			Assert.That(content.Perks.Select(perk => perk.Kind), Is.EqualTo(Enum.GetValues(typeof(NoWorkPerkKind))));
			Assert.That(content.Houses.Count, Is.EqualTo(6));
			foreach (object group in new object[] { content.Texts, content.Lines, content.Format })
			{
				foreach (System.Reflection.PropertyInfo property in group.GetType().GetProperties().Where(property => property.PropertyType == typeof(string)))
					Assert.That((string)property.GetValue(group), Is.Not.Empty, property.Name);
			}
		}

		[Test]
		public void Content_file_has_no_unknown_key()
		{
			JsonSerializerSettings strict = new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error };
			Assert.DoesNotThrow(() => JsonConvert.DeserializeObject<NoWorkContent>(NoWorkContentFile.Text, strict));
		}

		[Test]
		public void Buying_needs_the_price_and_one_day_left()
		{
			NoWorkSession session = Create();
			double cost = session.Shop.Cost(NoWorkUpgradeKind.Cat);
			session.State.Days = cost + 0.5;
			Assert.That(session.TryBuy(NoWorkUpgradeKind.Cat), Is.False);
			Assert.That(session.State.Days, Is.EqualTo(cost + 0.5));

			session.State.Days = cost + 1;
			Assert.That(session.TryBuy(NoWorkUpgradeKind.Cat), Is.True);
			Assert.That(session.State.Days, Is.EqualTo(1));
			Assert.That(session.State.LevelOf(NoWorkUpgradeKind.Cat), Is.EqualTo(1));
		}

		[Test]
		public void Locked_upgrade_opens_in_its_house()
		{
			NoWorkSession session = Create(state => state.Days = RICH);
			Assert.That(session.TryBuy(NoWorkUpgradeKind.RobotCleaner), Is.False);
			Assert.That(session.Captions.ShopName(NoWorkUpgradeKind.RobotCleaner), Is.EqualTo("?"));
			Assert.That(session.Captions.ShopEffect(NoWorkUpgradeKind.RobotCleaner), Is.EqualTo("고층 오피스텔에서 열림"));

			session.State.House = 1;
			Assert.That(session.TryBuy(NoWorkUpgradeKind.RobotCleaner), Is.True);
		}

		[Test]
		public void Sold_out_upgrade_stays_on_the_shelf_at_the_bottom()
		{
			NoWorkSession session = Create(state => state.Days = RICH);
			Assert.That(session.TryBuy(NoWorkUpgradeKind.Cat), Is.True);
			Assert.That(session.TryBuy(NoWorkUpgradeKind.Cat), Is.False);
			List<NoWorkUpgradeKind> shelf = session.Shop.Shelf();
			Assert.That(shelf.Last(), Is.EqualTo(NoWorkUpgradeKind.Cat));
			Assert.That(shelf.Count(session.Shop.IsLocked), Is.EqualTo(1));
			Assert.That(session.Captions.ShopPrice(NoWorkUpgradeKind.Cat), Is.EqualTo("다 샀다"));
		}

		[Test]
		public void Fever_starts_at_the_goal_and_cools_when_hands_rest()
		{
			NoWorkSession session = Create();
			List<NoWorkNoticeKind> notices = new List<NoWorkNoticeKind>();
			session.Noticed += notice => notices.Add(notice.Kind);
			for (int i = 0; i < session.Formulas.FeverTaps - 1; i++)
				session.Tap();
			Assert.That(session.Formulas.IsFever, Is.False);
			session.Tap();
			Assert.That(session.Formulas.IsFever, Is.True);
			Assert.That(notices.Count(kind => kind == NoWorkNoticeKind.FeverStarted), Is.EqualTo(1));

			Run(session, session.Formulas.FeverSeconds + 1);
			Assert.That(session.Formulas.IsFever, Is.False);
			Assert.That(session.State.Combo, Is.Zero);
		}

		[Test]
		public void Super_fever_opens_in_the_fourth_house()
		{
			foreach (int house in new[] { 2, 3 })
			{
				NoWorkSession session = Create(state =>
				{
					state.House = house;
					state.FeverLeft = 8;
				});
				for (int i = 0; i < session.Content.Rules.Fever.SuperTaps; i++)
					session.Tap();
				Assert.That(session.Formulas.IsSuperFever, Is.EqualTo(house == 3));
			}
		}

		[Test]
		public void Polished_game_waits_before_it_sells_itself()
		{
			NoWorkSession session = Create();
			RunUntilReady(session);
			for (int i = 0; i < session.Content.Rules.Release.PolishGoal + 5; i++)
				session.Tap();
			Assert.That(session.State.Jobs[0].Phase, Is.EqualTo(NoWorkJobPhase.Ready));
			Assert.That(session.State.Jobs[0].Polish, Is.EqualTo(session.Content.Rules.Release.PolishGoal));

			Run(session, session.Content.Rules.Release.PolishMinimumSeconds);
			session.Tap();
			Assert.That(session.State.Jobs[0].Phase, Is.EqualTo(NoWorkJobPhase.Sold));
		}

		[Test]
		public void Only_a_ready_game_can_be_sold_or_retried()
		{
			NoWorkSession session = Create();
			Assert.That(session.Release(0), Is.False);
			session.Advance(session.Content.Rules.MaxStep);
			Assert.That(session.Polish(0), Is.False);
			Assert.That(session.Answer(0, "왜요"), Is.True);
			RunUntilReady(session);
			Assert.That(session.Answer(0, "왜요"), Is.False);
			Assert.That(session.Polish(0), Is.True);
			Assert.That(session.Release(0), Is.False);
		}

		[Test]
		public void Lose_chance_stays_between_its_limits()
		{
			NoWorkSession session = Create(state => state.Perks[NoWorkPerkKind.SavingHabit] = 9);
			Assert.That(session.Formulas.LoseChance(new NoWorkJob()), Is.EqualTo(session.Content.Rules.Retry.LoseMinimum));
			Assert.That(session.Formulas.LoseChance(new NoWorkJob { Retries = 99 }), Is.EqualTo(session.Content.Rules.Retry.LoseMaximum));
		}

		[Test]
		public void Everything_stops_while_a_perk_is_chosen()
		{
			NoWorkSession session = Create();
			Assert.That(session.TryStartMove(), Is.False);
			session.State.Days = session.Formulas.Need;
			Assert.That(session.TryStartMove(), Is.True);
			Assert.That(session.State.Offers.Distinct().Count(), Is.EqualTo(session.Content.Rules.House.OfferCount));

			string before = JsonConvert.SerializeObject(session.State);
			session.Advance(0.5);
			Assert.That(session.Tap(), Is.False);
			Assert.That(session.TryBuy(NoWorkUpgradeKind.Keyboard), Is.False);
			Assert.That(session.StopAlarm(), Is.False);
			Assert.That(JsonConvert.SerializeObject(session.State), Is.EqualTo(before));
		}

		[Test]
		public void Moving_keeps_the_perk_the_cat_and_the_fish_only()
		{
			NoWorkSession session = Create(state =>
			{
				state.Days = RICH;
				state.Upgrades[NoWorkUpgradeKind.Cat] = 1;
				state.Upgrades[NoWorkUpgradeKind.FishTank] = 1;
				state.Upgrades[NoWorkUpgradeKind.Keyboard] = 3;
			});
			session.TryStartMove();
			NoWorkPerkKind notOffered = session.Content.Perks.Select(perk => perk.Kind).First(kind => session.State.Offers.Contains(kind) == false);
			Assert.That(session.ChoosePerk(notOffered), Is.False);
			NoWorkPerkKind chosen = session.State.Offers[0];
			Assert.That(session.ChoosePerk(chosen), Is.True);

			Assert.That(session.State.House, Is.EqualTo(1));
			Assert.That(session.State.Days, Is.EqualTo(300));
			Assert.That(session.State.LevelOf(chosen), Is.EqualTo(1));
			Assert.That(session.State.Upgrades.Keys, Is.EquivalentTo(new[] { NoWorkUpgradeKind.Cat, NoWorkUpgradeKind.FishTank }));
			Assert.That(session.IsPlaying, Is.True);
		}

		[Test]
		public void Perk_at_its_limit_is_not_offered()
		{
			NoWorkSession session = Create(state => state.House = 5);
			foreach (NoWorkPerkDefinition perk in session.Content.Perks.Skip(2))
				session.State.Perks[perk.Kind] = perk.Limit;
			session.State.Days = session.Formulas.Need;
			session.TryStartMove();
			Assert.That(session.State.Offers, Is.EquivalentTo(session.Content.Perks.Take(2).Select(perk => perk.Kind)));
		}

		[Test]
		public void Running_out_of_days_rings_the_alarm()
		{
			NoWorkSession session = Create(state => state.Days = 0.01);
			Run(session, 1);
			Assert.That(session.State.Phase, Is.EqualTo(NoWorkPhase.Alarm));
			Assert.That(session.State.Days, Is.EqualTo(session.Content.Rules.WageDays));
			Assert.That(session.State.WorkDays, Is.EqualTo(1));
			Assert.That(session.Tap(), Is.False);
			Assert.That(session.StopAlarm(), Is.True);
			Assert.That(session.Tap(), Is.True);
		}

		[Test]
		public void Roulette_pot_comes_by_itself_and_cannot_be_taken_while_spinning()
		{
			NoWorkSession session = Create(state => state.Roulette = new NoWorkRoulette { Pot = 1000 });
			Assert.That(session.Spin(), Is.True);
			Assert.That(session.TakePot(), Is.False);

			NoWorkSession idle = Create(state => state.Roulette = new NoWorkRoulette { Pot = 1000 });
			Run(idle, idle.Content.Rules.Roulette.TakeByItselfSeconds + 1);
			Assert.That(idle.State.Roulette, Is.Null);
			Assert.That(idle.State.Days, Is.GreaterThan(1000));
		}

		[Test]
		public void Long_frame_equals_many_short_ones_and_has_a_cap()
		{
			NoWorkSession shortFrames = Create();
			NoWorkSession longFrame = Create();
			for (int i = 0; i < 4; i++)
				shortFrames.Advance(0.05);
			longFrame.Advance(0.2);
			Assert.That(longFrame.State.Time, Is.EqualTo(shortFrames.State.Time).Within(1e-9));

			longFrame.Advance(3600);
			Assert.That(longFrame.State.Time, Is.EqualTo(0.2 + longFrame.Content.Rules.LongestAdvance).Within(0.051));
		}

		[Test]
		public void Saved_game_goes_on_exactly_as_the_unsaved_one()
		{
			NoWorkContent content = NoWorkContentFile.Load();
			NoWorkRandom random = new NoWorkRandom(SEED);
			NoWorkSession original = new NoWorkSession(content, NoWorkState.CreateNew(content), random);
			for (int i = 0; i < 40; i++)
				Play(original);

			NoWorkState loaded = JsonConvert.DeserializeObject<NoWorkState>(JsonConvert.SerializeObject(original.State));
			NoWorkSession restored = new NoWorkSession(content, loaded, new NoWorkRandom(random.State));
			for (int i = 0; i < 40; i++)
			{
				Play(original);
				Play(restored);
			}
			Assert.That(original.State.Upgrades, Is.Not.Empty);
			Assert.That(JsonConvert.SerializeObject(restored.State), Is.EqualTo(JsonConvert.SerializeObject(original.State)));
		}

		[Test]
		public void Offered_perks_survive_a_save()
		{
			NoWorkSession session = Create(state => state.Days = RICH);
			session.TryStartMove();
			NoWorkState loaded = JsonConvert.DeserializeObject<NoWorkState>(JsonConvert.SerializeObject(session.State));
			Assert.That(loaded.Phase, Is.EqualTo(NoWorkPhase.ChoosingPerk));
			Assert.That(loaded.Offers, Is.EqualTo(session.State.Offers));
		}

		[TestCase(-3, "0일")]
		[TestCase(364.9, "364일")]
		[TestCase(365, "1년")]
		[TestCase(400, "1년 35일")]
		[TestCase(36500, "100년")]
		[TestCase(36535, "100년")]
		[TestCase(3650000, "1만 년")]
		[TestCase(9125000, "2.5만 년")]
		[TestCase(3.65e10, "1억 년")]
		public void Days_read_like_the_original(double days, string expected) =>
			Assert.That(Create().Format.Days(days), Is.EqualTo(expected));

		[TestCase(2, "2시간")]
		[TestCase(3.24, "3.2시간")]
		[TestCase(12.6, "13시간")]
		[TestCase(48, "2일")]
		public void Hours_read_like_the_original(double hours, string expected) =>
			Assert.That(Create().Format.Hours(hours), Is.EqualTo(expected));

		[Test]
		public void Move_texts_follow_the_house()
		{
			NoWorkSession session = Create();
			Assert.That(session.Captions.MoveTitle, Is.EqualTo("사직서 냈다"));
			Assert.That(session.Captions.MoveBody, Is.EqualTo("이제 진짜 퇴사다. 고층 오피스텔로 이사 간다. 구름이 발밑에 있다. 새로 열림: 로봇청소기. 짐은 두고 가고 고양이는 데려간다. 능력 하나를 골라."));

			session.State.House = 1;
			Assert.That(session.Captions.MoveTitle, Is.EqualTo("바닷가 집으로 이사"));

			session.State.House = 5;
			Assert.That(session.Captions.MoveTitle, Is.EqualTo("다음 생이 시작됐다"));
			Assert.That(session.Captions.MoveBody, Is.EqualTo("다시 원룸이다. 그런데 능력은 그대로다. 짐은 두고 가고 고양이는 데려간다. 능력 하나를 골라."));

			session.State.House = 6;
			Assert.That(session.Captions.Home, Is.EqualTo("2번째 생 원룸. 출근 안 해도 되는 날"));
			Assert.That(session.Captions.Goal, Does.Not.Contain("열리는 것"));
		}

		private static void Play(NoWorkSession session)
		{
			Run(session, 0.5);
			for (int i = 0; i < 4; i++)
				session.Tap();
			session.OpenParcel();
			session.Spin();
			session.Polish(0);
			session.TryBuy(NoWorkUpgradeKind.Keyboard);
			session.TryBuy(NoWorkUpgradeKind.Cat);
		}
	}
}
