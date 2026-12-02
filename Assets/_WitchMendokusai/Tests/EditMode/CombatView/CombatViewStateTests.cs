using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 전투 중 판정: 전투 행동 (공격, 스킬, 피격, 처치) 뒤 유지 시간만으로 켜고 끔. 몬스터 거리는 보지 않음
	public class CombatViewStateTests
	{
		private const float HOLD = 3f;
		private const float NEVER = float.PositiveInfinity;

		[Test]
		public void No_action_stays_out()
			=> Assert.IsFalse(CombatViewState.Evaluate(NEVER, HOLD));

		[Test]
		public void Recent_action_is_in()
			=> Assert.IsTrue(CombatViewState.Evaluate(1f, HOLD));

		[Test]
		public void Action_exactly_at_hold_time_still_counts()
			=> Assert.IsTrue(CombatViewState.Evaluate(HOLD, HOLD));

		[Test]
		public void Action_after_hold_time_is_out()
			=> Assert.IsFalse(CombatViewState.Evaluate(3.1f, HOLD));

		[Test]
		public void Tick_without_any_action_never_turns_on()
		{
			CombatViewState state = new(new CombatViewRules(HOLD));
			state.Tick(0f, true);
			state.Tick(100f, true);
			Assert.IsFalse(state.IsActive);
		}

		[Test]
		public void Action_turns_on_at_once_and_off_after_hold_time_firing_changed_each_time()
		{
			CombatViewState state = new(new CombatViewRules(HOLD));
			int changedCount = 0;
			bool lastValue = false;
			state.Changed += value =>
			{
				changedCount++;
				lastValue = value;
			};

			state.NotifyAction(0.1f);
			state.Tick(0.1f, true);
			Assert.IsTrue(state.IsActive);
			Assert.AreEqual(1, changedCount);

			state.Tick(3.0f, true);
			Assert.IsTrue(state.IsActive);
			Assert.AreEqual(1, changedCount, "켜진 채로는 이벤트가 다시 나지 않음");

			state.Tick(3.2f, true);
			Assert.IsFalse(state.IsActive);
			Assert.AreEqual(2, changedCount);
			Assert.IsFalse(lastValue);
		}

		[Test]
		public void Repeated_actions_keep_it_on()
		{
			CombatViewState state = new(new CombatViewRules(HOLD));
			for (float time = 0f; time < 20f; time += 1f)
			{
				state.NotifyAction(time);
				state.Tick(time, true);
				Assert.IsTrue(state.IsActive, "행동이 hold 시간보다 촘촘하면 계속 켜짐 time=" + time);
			}
		}

		[Test]
		public void Not_allowed_turns_off_and_forgets_the_action()
		{
			CombatViewState state = new(new CombatViewRules(HOLD));
			state.NotifyAction(0f);
			state.Tick(0.1f, true);
			Assert.IsTrue(state.IsActive);

			state.Tick(0.2f, false);
			Assert.IsFalse(state.IsActive);

			state.Tick(0.3f, true);
			Assert.IsFalse(state.IsActive, "허용이 돌아와도 지난 행동으로 다시 켜지지 않음");
		}
	}
}
