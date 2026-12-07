using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 눈물 시간 흐름 (TearTimeline) 의 순서와 경계. 경로는 링 굽기와 비슷한 길이 (7.4) 와 경사 (위는 가파르고 턱에서 0 으로)
	public class TearTimelineTests
	{
		private const float PATH_LENGTH = 7.4f;
		private static readonly TearTimelineSettings SETTINGS = new();

		private static float[] Slope() => Enumerable.Range(0, 64).Select(i => 0.95f - 0.75f * i / 63f).ToArray();

		private static TearTimeline Create() => new(PATH_LENGTH, Slope(), SETTINGS);

		private static TearFrame At(TearTimeline timeline, float seconds)
		{
			TearFrame frame = new();
			timeline.Evaluate(seconds, frame);
			return frame;
		}

		[Test]
		public void The_drop_reaches_the_end_of_the_path_within_the_simulation_limit()
		{
			TearTimeline timeline = Create();
			Assert.That(timeline.RollSeconds, Is.GreaterThan(0.3f).And.LessThan(9f));
			Assert.That(timeline.Period, Is.EqualTo(SETTINGS.WellSeconds + timeline.RollSeconds + SETTINGS.HangSeconds + SETTINGS.RestSeconds).Within(1e-4f));
		}

		[Test]
		public void Welling_starts_with_no_drop_and_ends_with_a_full_drop_and_pool()
		{
			TearTimeline timeline = Create();
			TearFrame start = At(timeline, 0f);
			Assert.That(start.BeadRadius, Is.EqualTo(0f));
			Assert.That(start.PoolFill, Is.EqualTo(0.6f).Within(1e-4f));
			TearFrame full = At(timeline, SETTINGS.WellSeconds - 0.01f);
			Assert.That(full.BeadRadius, Is.EqualTo(timeline.BaseRadius).Within(1e-3f));
			Assert.That(full.PoolFill, Is.EqualTo(1f).Within(1e-3f));
			Assert.That(start.Wet.All(wet => wet == 0f), Is.True, "울기 시작에는 자국이 없음");
		}

		[Test]
		public void The_drop_only_moves_down_the_path_while_rolling()
		{
			TearTimeline timeline = Create();
			float previous = -1f;
			for (float seconds = SETTINGS.WellSeconds; seconds < SETTINGS.WellSeconds + timeline.RollSeconds; seconds += 0.05f)
			{
				TearFrame frame = At(timeline, seconds);
				Assert.That(frame.BeadPosition, Is.GreaterThanOrEqualTo(previous), seconds.ToString());
				Assert.That(frame.BeadPosition, Is.LessThanOrEqualTo(timeline.EndPosition + 0.05f), "끝에서 한 걸음 (1/240 초) 이상 넘지 않음");
				Assert.That(frame.BeadRadius, Is.GreaterThan(0f));
				previous = frame.BeadPosition;
			}
			Assert.That(previous, Is.GreaterThan(PATH_LENGTH * 0.8f), "흘러내림 끝에는 턱 가까이");
		}

		[Test]
		public void The_trail_is_wet_behind_the_drop_and_dry_ahead_of_it()
		{
			TearTimeline timeline = Create();
			TearFrame frame = At(timeline, SETTINGS.WellSeconds + timeline.RollSeconds * 0.5f);
			int head = (int)(frame.BeadPosition / PATH_LENGTH * (TearFrame.WET_SAMPLES - 1));
			Assert.That(frame.Wet[0], Is.GreaterThan(0f), "지나온 곳은 젖음");
			Assert.That(frame.Wet[head - 2], Is.GreaterThan(frame.Wet[0]), "방금 지나간 곳이 더 젖음");
			Assert.That(frame.Wet[TearFrame.WET_SAMPLES - 1], Is.EqualTo(0f), "아직 안 간 곳은 마름");
		}

		[Test]
		public void The_drop_lets_go_at_the_end_of_hanging_and_the_trail_dries_by_the_end_of_the_loop()
		{
			TearTimeline timeline = Create();
			TearFrame hanging = At(timeline, SETTINGS.WellSeconds + timeline.RollSeconds + SETTINGS.HangSeconds * 0.5f);
			Assert.That(hanging.BeadRadius, Is.GreaterThan(0f));
			TearFrame resting = At(timeline, timeline.Period - 0.5f * SETTINGS.RestSeconds);
			Assert.That(resting.BeadRadius, Is.EqualTo(0f), "쉬는 동안 방울 없음");
			TearFrame last = At(timeline, timeline.Period - 1e-3f);
			Assert.That(last.Wet.Max(), Is.LessThan(0.01f), "한 바퀴 끝에는 자국이 사라져 다음 바퀴와 이음새가 없음");
		}

		[Test]
		public void Time_wraps_around_the_loop_and_the_result_is_the_same_every_time()
		{
			TearTimeline timeline = Create();
			TearFrame first = At(timeline, 3.3f);
			TearFrame wrapped = At(timeline, 3.3f + timeline.Period * 2f);
			TearFrame again = At(Create(), 3.3f);
			Assert.That(wrapped.BeadPosition, Is.EqualTo(first.BeadPosition).Within(0.05f), "감긴 시각의 부동소수 오차는 시뮬레이션 한 걸음 안");
			Assert.That(again.BeadPosition, Is.EqualTo(first.BeadPosition));
			Assert.That(again.Wet, Is.EqualTo(first.Wet));
		}

		[Test]
		public void More_tears_make_a_bigger_drop_and_pool()
		{
			TearTimeline normal = Create();
			TearTimeline more = new(PATH_LENGTH, Slope(), new TearTimelineSettings(2.4f, 0.9f, 1.4f, 2.4f, 1.5f, 1f, 9f, 2.1f));
			Assert.That(more.BaseRadius, Is.GreaterThan(normal.BaseRadius));
			Assert.That(At(more, 1f).PoolHeight, Is.GreaterThan(At(normal, 1f).PoolHeight));
		}
	}
}
