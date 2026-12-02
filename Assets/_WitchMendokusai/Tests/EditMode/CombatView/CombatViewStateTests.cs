using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 전투 중 판정: 순수 판정 표 (진입, 이탈, 히스테리시스, 피격 유지) 와 Tick 의 간격과 이벤트
	public class CombatViewStateTests
	{
		private const float ENGAGE = 12f;
		private const float EXIT = 16f;
		private const float HOLD = 3f;
		private const float NO_MONSTER = float.PositiveInfinity;
		private const float NEVER_HIT = float.PositiveInfinity;

		private readonly List<GameObject> spawned = new();

		[TearDown]
		public void TearDown()
		{
			foreach (GameObject monster in spawned)
				Object.DestroyImmediate(monster);
			spawned.Clear();
		}

		private static float Sqr(float distance) => distance * distance;

		private static bool Evaluate(bool wasActive, float monsterDistance, float secondsSinceHit)
			=> CombatViewState.Evaluate(wasActive, monsterDistance == NO_MONSTER ? NO_MONSTER : Sqr(monsterDistance), secondsSinceHit, ENGAGE, EXIT, HOLD);

		[Test]
		public void Idle_with_no_monster_and_no_hit_stays_out()
			=> Assert.IsFalse(Evaluate(false, NO_MONSTER, NEVER_HIT));

		[Test]
		public void Monster_inside_engage_radius_enters()
			=> Assert.IsTrue(Evaluate(false, 11.9f, NEVER_HIT));

		[Test]
		public void Monster_on_engage_radius_enters()
			=> Assert.IsTrue(Evaluate(false, ENGAGE, NEVER_HIT));

		[Test]
		public void Monster_between_engage_and_exit_does_not_enter()
			=> Assert.IsFalse(Evaluate(false, 14f, NEVER_HIT));

		[Test]
		public void Monster_between_engage_and_exit_keeps_active()
			=> Assert.IsTrue(Evaluate(true, 14f, NEVER_HIT));

		[Test]
		public void Monster_on_exit_radius_keeps_active()
			=> Assert.IsTrue(Evaluate(true, EXIT, NEVER_HIT));

		[Test]
		public void Monster_outside_exit_radius_leaves()
			=> Assert.IsFalse(Evaluate(true, 16.1f, NEVER_HIT));

		[Test]
		public void Recent_hit_enters_without_monster()
			=> Assert.IsTrue(Evaluate(false, NO_MONSTER, 1f));

		[Test]
		public void Hit_exactly_at_hold_time_still_counts()
			=> Assert.IsTrue(Evaluate(false, NO_MONSTER, HOLD));

		[Test]
		public void Hit_after_hold_time_does_not_enter()
			=> Assert.IsFalse(Evaluate(false, NO_MONSTER, 3.1f));

		[Test]
		public void Active_with_no_monster_leaves_only_after_hold_time()
		{
			Assert.IsTrue(Evaluate(true, NO_MONSTER, 2.9f));
			Assert.IsFalse(Evaluate(true, NO_MONSTER, 3.1f));
		}

		[Test]
		public void Hit_keeps_active_even_when_monster_is_far()
			=> Assert.IsTrue(Evaluate(true, 40f, 1f));

		[Test]
		public void Effective_exit_radius_is_never_below_engage_radius()
			=> Assert.AreEqual(12f, new CombatViewRules(12f, 5f, 3f, 0.1f).EffectiveExitRadius);

		[Test]
		public void Nearest_distance_without_monsters_is_infinite()
			=> Assert.IsTrue(float.IsPositiveInfinity(CombatViewState.NearestSqrDistance(Vector3.zero, new List<GameObject>())));

		[Test]
		public void Nearest_distance_picks_the_closest_monster()
		{
			List<GameObject> monsters = new() { Spawn(new Vector3(9f, 0f, 0f)), Spawn(new Vector3(0f, 0f, 4f)), Spawn(new Vector3(20f, 0f, 0f)) };
			Assert.AreEqual(16f, CombatViewState.NearestSqrDistance(Vector3.zero, monsters), 0.001f);
		}

		[Test]
		public void Tick_enters_when_monster_comes_near_and_fires_changed_once()
		{
			CombatViewState state = new(new CombatViewRules(ENGAGE, EXIT, HOLD, 0.1f));
			List<GameObject> monsters = new() { Spawn(new Vector3(30f, 0f, 0f)) };
			int changedCount = 0;
			bool lastValue = false;
			state.Changed += value =>
			{
				changedCount++;
				lastValue = value;
			};

			state.Tick(0f, true, Vector3.zero, monsters);
			Assert.IsFalse(state.IsActive);

			monsters[0].transform.position = new Vector3(5f, 0f, 0f);
			state.Tick(0.2f, true, Vector3.zero, monsters);
			state.Tick(0.4f, true, Vector3.zero, monsters);

			Assert.IsTrue(state.IsActive);
			Assert.AreEqual(1, changedCount);
			Assert.IsTrue(lastValue);
		}

		[Test]
		public void Tick_skips_measuring_inside_the_poll_interval()
		{
			CombatViewState state = new(new CombatViewRules(ENGAGE, EXIT, HOLD, 0.5f));
			List<GameObject> monsters = new() { Spawn(new Vector3(30f, 0f, 0f)) };
			state.Tick(0f, true, Vector3.zero, monsters);

			monsters[0].transform.position = new Vector3(5f, 0f, 0f);
			state.Tick(0.2f, true, Vector3.zero, monsters);
			Assert.IsFalse(state.IsActive, "간격 안에서는 다시 재지 않음");

			state.Tick(0.6f, true, Vector3.zero, monsters);
			Assert.IsTrue(state.IsActive);
		}

		[Test]
		public void Tick_keeps_active_between_engage_and_exit_radius()
		{
			CombatViewState state = new(new CombatViewRules(ENGAGE, EXIT, HOLD, 0.1f));
			List<GameObject> monsters = new() { Spawn(new Vector3(5f, 0f, 0f)) };
			state.Tick(0f, true, Vector3.zero, monsters);
			Assert.IsTrue(state.IsActive);

			monsters[0].transform.position = new Vector3(14f, 0f, 0f);
			state.Tick(1f, true, Vector3.zero, monsters);
			Assert.IsTrue(state.IsActive);

			monsters[0].transform.position = new Vector3(17f, 0f, 0f);
			state.Tick(2f, true, Vector3.zero, monsters);
			Assert.IsFalse(state.IsActive);
		}

		[Test]
		public void Hit_enters_at_once_and_leaves_after_hold_time()
		{
			CombatViewState state = new(new CombatViewRules(ENGAGE, EXIT, HOLD, 0.5f));
			List<GameObject> monsters = new();
			state.Tick(0f, true, Vector3.zero, monsters);

			state.NotifyHit(0.1f);
			state.Tick(0.1f, true, Vector3.zero, monsters);
			Assert.IsTrue(state.IsActive, "피격은 간격을 기다리지 않고 바로 판정");

			state.Tick(3.0f, true, Vector3.zero, monsters);
			Assert.IsTrue(state.IsActive);

			state.Tick(3.7f, true, Vector3.zero, monsters);
			Assert.IsFalse(state.IsActive);
		}

		[Test]
		public void Not_allowed_turns_off_and_forgets_the_hit()
		{
			CombatViewState state = new(new CombatViewRules(ENGAGE, EXIT, HOLD, 0.1f));
			List<GameObject> monsters = new();
			state.NotifyHit(0f);
			state.Tick(0.1f, true, Vector3.zero, monsters);
			Assert.IsTrue(state.IsActive);

			state.Tick(0.2f, false, Vector3.zero, monsters);
			Assert.IsFalse(state.IsActive);

			state.Tick(0.3f, true, Vector3.zero, monsters);
			Assert.IsFalse(state.IsActive, "허용이 돌아와도 지난 피격으로 다시 켜지지 않음");
		}

		private GameObject Spawn(Vector3 position)
		{
			GameObject monster = new("CombatViewTestMonster");
			monster.transform.position = position;
			spawned.Add(monster);
			return monster;
		}
	}
}
