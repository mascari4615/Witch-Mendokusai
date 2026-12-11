using UnityEngine;

namespace WitchMendokusai
{
	public enum RumblePreset
	{
		Crit = 0,
		JustDash = 1,
		Fever = 2,
		Execute = 3,
		BossPhase = 4,
		BossKill = 5,
	}

	public readonly struct RumbleSpec
	{
		public readonly float LowFrequency;
		public readonly float HighFrequency;
		public readonly float DurationSeconds;

		public RumbleSpec(float lowFrequency, float highFrequency, float durationSeconds)
		{
			LowFrequency = lowFrequency;
			HighFrequency = highFrequency;
			DurationSeconds = durationSeconds;
		}
	}

	public interface IRumbleSink
	{
		void PlayRumble(RumbleSpec spec);
		void StopRumble();
	}

	// 전투 순간별 게임패드 진동 세분화 프로파일과 등록형 출력 브리지
	public static class GamepadRumbleProfile
	{
		private static IRumbleSink activeSink;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		public static void Reset() => activeSink = null;

		public static void RegisterSink(IRumbleSink sink) => activeSink = sink;

		public static RumbleSpec SpecFor(RumblePreset preset)
		{
			return preset switch
			{
				RumblePreset.Crit => new RumbleSpec(0.18f, 0.32f, 0.06f),
				RumblePreset.JustDash => new RumbleSpec(0.35f, 0.65f, 0.14f),
				RumblePreset.Fever => new RumbleSpec(0.55f, 0.75f, 0.28f),
				RumblePreset.Execute => new RumbleSpec(0.60f, 0.85f, 0.18f),
				RumblePreset.BossPhase => new RumbleSpec(0.75f, 0.50f, 0.35f),
				RumblePreset.BossKill => new RumbleSpec(0.95f, 0.80f, 0.45f),
				_ => new RumbleSpec(0.15f, 0.15f, 0.05f),
			};
		}

		public static void Play(RumblePreset preset)
		{
			if (activeSink != null)
				activeSink.PlayRumble(SpecFor(preset));
		}

		public static void Stop()
		{
			if (activeSink != null)
				activeSink.StopRumble();
		}
	}
}
