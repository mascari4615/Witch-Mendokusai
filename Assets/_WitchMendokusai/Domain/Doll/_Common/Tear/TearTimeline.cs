using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary> 한 시각의 눈물 상태. 셰이더 값으로 그대로 씀. 길이는 굽기 단위 (경로 좌표 s, d 와 같은 단위) </summary>
	public sealed class TearFrame
	{
		public const int WET_SAMPLES = 64;

		/// <summary> 고임 차오름 (0.6 쯤이 평소, 1 이 가득) </summary>
		public float PoolFill { get; internal set; }
		/// <summary> 고임 반 길이 (눈 단위) </summary>
		public float PoolHalfLength { get; internal set; }
		/// <summary> 고임 높이 (눈 단위) </summary>
		public float PoolHeight { get; internal set; }
		/// <summary> 방울 중심의 경로 위치 s </summary>
		public float BeadPosition { get; internal set; }
		/// <summary> 방울 반지름. 0 이면 방울 없음 </summary>
		public float BeadRadius { get; internal set; }
		/// <summary> 방울 꼬리 길이 (위쪽, s 가 작은 쪽으로) </summary>
		public float BeadTail { get; internal set; }
		/// <summary> 꼬리 끝 반지름 / 방울 반지름 </summary>
		public float BeadNeck { get; internal set; }
		/// <summary> 방울 속도 (경로 단위/초) </summary>
		public float BeadSpeed { get; internal set; }
		/// <summary> 한 바퀴 길이 (초) </summary>
		public float Period { get; internal set; }
		/// <summary> 경로를 고르게 나눈 WET_SAMPLES 곳의 젖음 (0 마름, 1 방금 지나감) </summary>
		public float[] Wet { get; } = new float[WET_SAMPLES];
	}

	/// <summary>
	/// 눈물의 움직임: 시각 -> 고임, 방울, 젖은 자국. 엔진과 그리기를 모르는 순수 계산이라 EditMode 시험으로 확인
	/// - 방울의 흘러내림은 만들 때 한 번 시뮬레이션: 경로의 경사 (굽기에서 잰 접선 방향 중력) 로 가속, 속도 비례 끌림, 경로 위 정해진 자리의 핀이
	///   느린 방울을 잠깐 붙잡음 (멈칫멈칫 흐름). 핀 자리는 해시라 매번 같음
	/// - 한 바퀴: 맺힘 -> 흘러내림 -> 턱에 매달림, 떨어짐 -> 쉼. 시각은 한 바퀴로 감김
	/// - 수식과 상수는 승인된 미리보기 (facearch tools/tear_page.html 의 simulate, state) 를 그대로 옮김
	/// </summary>
	public sealed class TearTimeline
	{
		private const float STEP_SECONDS = 1f / 240f;
		private const float MAX_ROLL_SECONDS = 9f;
		private const float RADIUS_PER_AMOUNT = 0.68f;
		private const float POOL_HALF_LENGTH_PER_AMOUNT = 0.17f;
		private const float WET_FADE_SECONDS = 1f;

		private readonly struct Pin
		{
			public readonly float Position;
			public readonly float MinSpeed;
			public readonly float HoldSeconds;

			public Pin(float position, float minSpeed, float holdSeconds)
			{
				Position = position;
				MinSpeed = minSpeed;
				HoldSeconds = holdSeconds;
			}
		}

		private readonly struct Sample
		{
			public readonly float Time;
			public readonly float Position;
			public readonly float Speed;
			public readonly float Swell;

			public Sample(float time, float position, float speed, float swell)
			{
				Time = time;
				Position = position;
				Speed = speed;
				Swell = swell;
			}
		}

		private readonly TearTimelineSettings settings;
		private readonly float[] gravity;
		private readonly List<Sample> samples = new();

		/// <summary> 경로 길이 (굽기 단위) </summary>
		public float PathLength { get; }
		/// <summary> 방울이 경로 끝까지 흘러내리는 시간 (초) </summary>
		public float RollSeconds { get; private set; }
		/// <summary> 방울이 멈추는 경로 끝 위치 </summary>
		public float EndPosition { get; private set; }
		/// <summary> 방울 기준 반지름 </summary>
		public float BaseRadius => RADIUS_PER_AMOUNT * settings.Amount;
		/// <summary> 한 바퀴 길이 (초) </summary>
		public float Period => settings.WellSeconds + RollSeconds + settings.HangSeconds + settings.RestSeconds;

		public TearTimeline(float pathLength, IReadOnlyList<float> gravitySamples, TearTimelineSettings settings)
		{
			if (pathLength <= 0f)
				throw new ArgumentOutOfRangeException(nameof(pathLength), "경로 길이는 0 보다 커야 함");
			if (gravitySamples == null || gravitySamples.Count < 2)
				throw new ArgumentException("경사 표본이 둘 이상 있어야 함", nameof(gravitySamples));
			this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
			PathLength = pathLength;
			gravity = new float[gravitySamples.Count];
			for (int i = 0; i < gravity.Length; i++)
				gravity[i] = gravitySamples[i];
			Simulate();
		}

		private static float Hash(int seed)
		{
			double value = Math.Sin(seed * 127.1 + 311.7) * 43758.5453;
			return (float)(value - Math.Floor(value));
		}

		private static float Smooth(float from, float to, float value)
		{
			float ratio = Math.Clamp((value - from) / (to - from), 0f, 1f);
			return ratio * ratio * (3f - 2f * ratio);
		}

		private float GravityAt(float position)
		{
			float index = Math.Clamp(position / PathLength, 0f, 1f) * (gravity.Length - 1);
			int low = (int)Math.Floor(index);
			int high = Math.Min(low + 1, gravity.Length - 1);
			return gravity[low] + (gravity[high] - gravity[low]) * (index - low);
		}

		private void Simulate()
		{
			float radius = BaseRadius;
			List<Pin> pins = new();
			float pinPosition = 0.7f;
			for (int pinIndex = 0; pinPosition < PathLength; pinIndex++)
			{
				pins.Add(new Pin(pinPosition, 0.9f + 2.2f * Hash(pinIndex), 0.10f + 0.28f * Hash(pinIndex + 50)));
				pinPosition += 0.6f + 0.9f * Hash(pinIndex + 100);
			}

			float position = radius * 0.75f + 0.55f * radius;
			float speed = 0f;
			float time = 0f;
			float stuck = 0f;
			float swell = 0f;
			int nextPin = 0;
			EndPosition = PathLength - 0.55f * radius;
			samples.Clear();
			while (position < EndPosition && time < MAX_ROLL_SECONDS)
			{
				if (stuck > 0f)
				{
					stuck -= STEP_SECONDS;
					swell = Math.Min(swell + STEP_SECONDS * 0.5f, 0.15f);
					speed = 0f;
				}
				else
				{
					speed += (settings.Acceleration * GravityAt(position) * (1f + swell) - settings.Drag * speed) * STEP_SECONDS;
					position += speed * STEP_SECONDS;
					swell = Math.Max(swell - STEP_SECONDS * 0.6f, 0f);
					while (nextPin < pins.Count && position >= pins[nextPin].Position)
					{
						if (speed < pins[nextPin].MinSpeed)
							stuck = pins[nextPin].HoldSeconds;
						nextPin++;
					}
				}
				samples.Add(new Sample(time, position, speed, swell));
				time += STEP_SECONDS;
			}
			if (samples.Count == 0)
				samples.Add(new Sample(0f, position, 0f, 0f));
			RollSeconds = time;
		}

		private Sample SampleAt(float rollTime)
		{
			int index = Math.Clamp((int)Math.Floor(rollTime / STEP_SECONDS), 0, samples.Count - 1);
			return samples[index];
		}

		/// <summary> 방울이 경로 위치 position 을 처음 지난 흘러내림 시각. 끝까지 못 가는 곳이면 null </summary>
		private float? PassTime(float position)
		{
			if (position <= samples[0].Position)
				return 0f;
			if (samples[samples.Count - 1].Position >= position)
			{
				int low = 0;
				int high = samples.Count - 1;
				while (high - low > 1)
				{
					int middle = (low + high) >> 1;
					if (samples[middle].Position >= position)
						high = middle;
					else
						low = middle;
				}
				return samples[high].Time;
			}
			if (position <= EndPosition + 0.3f)
				return RollSeconds;
			return null;
		}

		/// <summary> 시각 seconds (울기 시작부터, 한 바퀴로 감김) 의 상태를 frame 에 씀 </summary>
		public void Evaluate(float seconds, TearFrame frame)
		{
			float radius0 = BaseRadius;
			float period = Period;
			float time = ((seconds % period) + period) % period;
			float well = settings.WellSeconds;
			float hang = settings.HangSeconds;
			float fill;
			float position = 0f;
			float radius = 0f;
			float tail = 0.01f;
			float neck = 0.3f;
			float speed = 0f;

			if (time < well)
			{
				float welling = Math.Min(time / well, 1f);
				fill = 0.6f + 0.4f * Smooth(0f, 0.85f, welling);
				radius = radius0 * Smooth(0.15f, 0.7f, welling);
				float sag = Smooth(0.55f, 1f, welling);
				position = radius * 0.75f + 0.55f * radius0 * sag * sag;
				tail = position + 0.08f * radius0;
				neck = 0.6f - 0.2f * Smooth(0.6f, 1f, welling);
			}
			else if (time < well + RollSeconds)
			{
				float rollTime = time - well;
				Sample sample = SampleAt(rollTime);
				position = sample.Position;
				speed = sample.Speed;
				radius = radius0 * (1f - 0.15f * position / PathLength) * (1f + sample.Swell);
				tail = radius * (0.9f + 0.7f * Math.Min(speed / 3f, 1f));
				neck = 0.45f;
				fill = 0.88f - 0.28f * (float)Math.Exp(-rollTime * 2.5f);
			}
			else if (time < well + RollSeconds + hang)
			{
				float hanging = (time - well - RollSeconds) / hang;
				radius = radius0 * 0.85f * (1f + 0.15f * Smooth(0f, 0.7f, hanging));
				position = EndPosition + 0.2f * radius * hanging * hanging;
				tail = radius * (1f + 0.9f * Smooth(0.2f, 0.8f, hanging));
				neck = 0.28f - 0.15f * Smooth(0.5f, 0.8f, hanging);
				float letGo = Smooth(0.72f, 1f, hanging);
				position += letGo * 1.4f * radius;
				radius *= 1f - letGo;
				fill = 0.88f - 0.28f * (float)Math.Exp(-(RollSeconds + hanging * hang) * 2.5f);
			}
			else
			{
				fill = 0.88f - 0.28f * Smooth(0f, settings.RestSeconds, time - well - RollSeconds - hang);
			}

			for (int i = 0; i < TearFrame.WET_SAMPLES; i++)
			{
				float samplePosition = i / (float)(TearFrame.WET_SAMPLES - 1) * PathLength;
				float? passTime = PassTime(samplePosition);
				float wet = 0f;
				if (passTime.HasValue && time >= well + passTime.Value)
					wet = (float)Math.Exp(-(time - well - passTime.Value) / settings.DrySeconds) * (1f - Smooth(period - WET_FADE_SECONDS, period, time));
				frame.Wet[i] = wet;
			}

			frame.PoolFill = fill;
			frame.PoolHalfLength = POOL_HALF_LENGTH_PER_AMOUNT * settings.Amount;
			frame.PoolHeight = (0.05f + 0.07f * fill) * settings.Amount * settings.PoolHeight;
			frame.BeadPosition = position;
			frame.BeadRadius = radius;
			frame.BeadTail = tail;
			frame.BeadNeck = neck;
			frame.BeadSpeed = speed;
			frame.Period = period;
		}
	}
}
