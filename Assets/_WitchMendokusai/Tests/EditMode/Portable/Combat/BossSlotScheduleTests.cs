using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public sealed class BossSlotScheduleTests
	{
		private const float LEAD = 5f;

		private static BossSlotSchedule Schedule(params float[] seconds) => new BossSlotSchedule(seconds);

		[Test]
		public void NothingHappensBeforeTheLeadWindow()
		{
			BossSlotSchedule schedule = Schedule(120f);

			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextAnnounce(100f, LEAD));
			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextSpawn(100f));
		}

		[Test]
		public void AnnouncesOnceInsideTheLeadWindow()
		{
			BossSlotSchedule schedule = Schedule(120f);

			Assert.AreEqual(0, schedule.NextAnnounce(115f, LEAD));
			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextAnnounce(116f, LEAD));
		}

		[Test]
		public void SpawnsOnceAtTheSlotTime()
		{
			BossSlotSchedule schedule = Schedule(120f);

			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextSpawn(119.9f));
			Assert.AreEqual(0, schedule.NextSpawn(120f));
			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextSpawn(121f));
		}

		[Test]
		public void SlotAtTheStartOfTheRunSpawnsWithoutAnAnnouncement()
		{
			BossSlotSchedule schedule = Schedule(0f);

			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextAnnounce(0f, LEAD));
			Assert.AreEqual(0, schedule.NextSpawn(0f));
		}

		[Test]
		public void SlotsFireInTimeOrderOneAtATime()
		{
			BossSlotSchedule schedule = Schedule(60f, 120f);

			Assert.AreEqual(0, schedule.NextSpawn(125f));
			Assert.AreEqual(1, schedule.NextSpawn(125f));
			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextSpawn(125f));
		}

		[Test]
		public void MissedSlotStillSpawnsWithoutAnAnnouncementAfterItsTime()
		{
			BossSlotSchedule schedule = Schedule(120f);

			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextAnnounce(130f, LEAD));
			Assert.AreEqual(0, schedule.NextSpawn(130f));
		}

		[Test]
		public void EmptyScheduleDoesNothing()
		{
			BossSlotSchedule schedule = Schedule();

			Assert.AreEqual(0, schedule.Count);
			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextAnnounce(10f, LEAD));
			Assert.AreEqual(BossSlotSchedule.NONE, schedule.NextSpawn(10f));
		}

		[Test]
		public void NegativeSlotTimeFailsFast()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => Schedule(-1f));
		}

		[Test]
		public void SecondsOfReturnsTheSlotTime()
		{
			Assert.AreEqual(240f, Schedule(120f, 240f).SecondsOf(1), 0.0001f);
		}
	}
}
