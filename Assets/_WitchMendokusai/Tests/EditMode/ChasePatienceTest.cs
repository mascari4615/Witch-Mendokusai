using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public sealed class ChasePatienceTest
	{
		private static readonly float PATIENCE = 1.5f;
		private static readonly float WAIT = 1f;

		[Test]
		public void CompletePathFollowsAndClearsTimer()
		{
			ChasePatience chase = new();
			Assert.That(chase.Update(0f, ChasePathQuality.Lost, false, PATIENCE, WAIT), Is.EqualTo(ChaseMode.Approach));
			Assert.That(chase.Update(1f, ChasePathQuality.Complete, true, PATIENCE, WAIT), Is.EqualTo(ChaseMode.FollowPath));
			// 타이머가 비워져 다시 처음부터 다가감
			Assert.That(chase.Update(10f, ChasePathQuality.Lost, false, PATIENCE, WAIT), Is.EqualTo(ChaseMode.Approach));
		}

		[Test]
		public void NoPathApproachesInsteadOfStopping()
		{
			ChasePatience chase = new();
			for (float time = 0f; time < PATIENCE; time += 0.3f)
				Assert.That(chase.Update(time, ChasePathQuality.Lost, false, PATIENCE, WAIT), Is.EqualTo(ChaseMode.Approach));
		}

		[Test]
		public void PartialPathWithCornersLeftKeepsFollowingEvenPastPatience()
		{
			ChasePatience chase = new();
			chase.Update(0f, ChasePathQuality.Partial, true, PATIENCE, WAIT);
			Assert.That(chase.Update(PATIENCE + WAIT + 1f, ChasePathQuality.Partial, true, PATIENCE, WAIT), Is.EqualTo(ChaseMode.FollowPath));
		}

		[Test]
		public void PartialPathExhaustedApproachesThenWaitsThenRetries()
		{
			ChasePatience chase = new();
			Assert.That(chase.Update(0f, ChasePathQuality.Partial, false, PATIENCE, WAIT), Is.EqualTo(ChaseMode.Approach));
			Assert.That(chase.Update(PATIENCE - 0.1f, ChasePathQuality.Partial, false, PATIENCE, WAIT), Is.EqualTo(ChaseMode.Approach));
			Assert.That(chase.Update(PATIENCE + 0.1f, ChasePathQuality.Partial, false, PATIENCE, WAIT), Is.EqualTo(ChaseMode.Wait));
			Assert.That(chase.Update(PATIENCE + WAIT + 0.1f, ChasePathQuality.Partial, false, PATIENCE, WAIT), Is.EqualTo(ChaseMode.Approach));
			// 재시도 뒤 다시 인내심 시간만큼 다가감
			Assert.That(chase.Update(PATIENCE + WAIT + 0.5f, ChasePathQuality.Partial, false, PATIENCE, WAIT), Is.EqualTo(ChaseMode.Approach));
		}
	}
}
