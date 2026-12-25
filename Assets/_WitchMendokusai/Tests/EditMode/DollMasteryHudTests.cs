using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai.Tests
{
	// 숙련 막대 HUD 의 칸 수와 상태 (참, 확정)
	public class DollMasteryHudTests
	{
		private const int CELL_COUNT = 6;
		// 나는 조각이 꽂히고 터지는 움직임까지 끝나는 시간
		private const float SETTLE_SECONDS = 2f;

		private DollMasteryData data;
		private DollMastery mastery;
		private DollMasteryHud hud;
		private int version;
		private float now;

		[SetUp]
		public void SetUp()
		{
			data = ScriptableObject.CreateInstance<DollMasteryData>();
			data.Tracks.Add(new DollMasteryTrackData { Threshold = CELL_COUNT, HudColor = Color.yellow });
			data.Tracks.Add(new DollMasteryTrackData { Threshold = CELL_COUNT, HudColor = Color.blue });
			mastery = new DollMastery(data.Thresholds());
			hud = new DollMasteryHud();
			version = 0;
			now = 0f;
			Refresh();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(data);

		[Test]
		public void Each_track_has_one_cell_per_shard_and_second_track_is_mirrored()
		{
			Assert.AreEqual(CELL_COUNT, Side(0).Query(null, DollMasteryHud.USS_CELL).ToList().Count);
			Assert.AreEqual(CELL_COUNT, Side(1).Query(null, DollMasteryHud.USS_CELL).ToList().Count);
			Assert.IsFalse(Side(0).ClassListContains(DollMasteryHud.USS_SIDE_MIRRORED));
			Assert.IsTrue(Side(1).ClassListContains(DollMasteryHud.USS_SIDE_MIRRORED));
		}

		[Test]
		public void Shards_fill_only_their_own_track_when_the_flying_shard_lands()
		{
			mastery.AddShard(0, 1);
			Refresh();
			mastery.AddShard(0, 1);
			mastery.AddShard(1, 1);
			Refresh();
			Assert.AreEqual(2, FilledCount(0));
			Assert.AreEqual(1, FilledCount(1));
			mastery.AddShard(0, 1);
			RefreshWithoutWaiting();
			Assert.AreEqual(2, FilledCount(0));
			hud.Advance(now + data.HudMotion.FlightSeconds);
			Assert.AreEqual(3, FilledCount(0));
		}

		[Test]
		public void Only_the_last_empty_cell_is_marked_next()
		{
			mastery.AddShard(0, CELL_COUNT - 2);
			Refresh();
			Assert.AreEqual(0, NextCount(0));
			mastery.AddShard(0, 1);
			Refresh();
			Assert.AreEqual(1, NextCount(0));
			mastery.AddShard(0, 1);
			Refresh();
			Assert.AreEqual(0, NextCount(0));
		}

		[Test]
		public void Settled_cells_return_to_their_resting_shape()
		{
			mastery.AddShard(0, CELL_COUNT);
			mastery.AddShard(1, 4);
			Refresh();
			mastery.Confirm(0);
			Refresh();
			hud.Advance(now + 6f);
			foreach (VisualElement fill in hud.Query(null, DollMasteryHud.USS_FILL).ToList())
				if (fill.parent.ClassListContains(DollMasteryHud.USS_CELL_FILLED))
					Assert.AreEqual(1f, fill.style.scale.value.value.y, 0.001f);
			foreach (DollMasteryHudFx fx in hud.Query<DollMasteryHudFx>().ToList())
				Assert.AreEqual(0, fx.Count);
		}

		[Test]
		public void Full_track_is_ready_and_confirming_dims_the_other()
		{
			mastery.AddShard(0, CELL_COUNT);
			mastery.AddShard(1, CELL_COUNT);
			Refresh();
			Assert.IsTrue(Side(0).ClassListContains(DollMasteryHud.USS_SIDE_READY));
			Assert.IsTrue(Side(1).ClassListContains(DollMasteryHud.USS_SIDE_READY));
			mastery.Confirm(0);
			Refresh();
			Assert.IsTrue(Side(0).ClassListContains(DollMasteryHud.USS_SIDE_READY));
			Assert.IsFalse(Side(1).ClassListContains(DollMasteryHud.USS_SIDE_READY));
			Assert.IsTrue(Side(1).ClassListContains(DollMasteryHud.USS_SIDE_DIM));
		}

		[Test]
		public void New_run_starts_empty()
		{
			mastery.AddShard(0, CELL_COUNT);
			Refresh();
			hud.ResetShown();
			mastery = new DollMastery(data.Thresholds());
			Refresh();
			Assert.AreEqual(0, FilledCount(0));
			Assert.IsFalse(Side(0).ClassListContains(DollMasteryHud.USS_SIDE_READY));
		}

		private void Refresh()
		{
			RefreshWithoutWaiting();
			now += SETTLE_SECONDS;
			hud.Advance(now);
		}

		private void RefreshWithoutWaiting() => hud.Refresh(data, mastery, ++version, Vector2.zero, now);

		private int NextCount(int track) => Side(track).Query(null, DollMasteryHud.USS_CELL_NEXT).ToList().Count;

		private VisualElement Side(int track) => hud.Query(null, DollMasteryHud.USS_SIDE).AtIndex(track);

		private int FilledCount(int track) => Side(track).Query(null, DollMasteryHud.USS_CELL_FILLED).ToList().Count;
	}
}
