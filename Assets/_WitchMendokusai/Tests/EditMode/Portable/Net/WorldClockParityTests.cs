using NUnit.Framework;

namespace WitchMendokusai.Tests.EditMode.Net
{
	/// <summary>
	/// 세계 달력의 기본 시작 시각이 설정 기본값과 같은지.
	/// 게임 정본 WorldClockSO.asset 과 서버 상수를 비교하던 시험은 2026-12-01 서버 삭제와 함께 삭제
	/// </summary>
	public sealed class WorldClockParityTests
	{
		[Test]
		public void 기본_달력은_설정_기본값과_같은_시작_시각()
		{
			WorldCalendar calendar = WorldCalendar.CreateDefault();

			Assert.That(calendar.Hour, Is.EqualTo(WorldCalendar.DEFAULT_START_HOUR));
			Assert.That(calendar.Minute, Is.EqualTo(0));
			Assert.That(calendar.HoursPerDay, Is.EqualTo(WorldCalendar.DEFAULT_HOURS_PER_DAY));
			Assert.That(new WorldSim().Calendar.Hour, Is.EqualTo(WorldCalendar.DEFAULT_START_HOUR));
		}
	}
}
