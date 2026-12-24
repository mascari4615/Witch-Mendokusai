using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	/// <summary>창밖과 바깥에 떠다니는 것. 눈, 나비, 우주 쓰레기, 먼지</summary>
	public sealed class NoWorkWeather : IDisposable
	{
		private const int CAPACITY = 220;
		private const int WINDOW_COUNT = 40;
		private const int SNOW_COUNT = 160;
		private const int DUST_COUNT = 70;
		private const int BUTTERFLY_COUNT = 18;
		private const int JUNK_COUNT = 24;
		private const float PIXEL = 0.04f;
		private const float FEVER_RUSH = 3f;
		private const float FEVER_FLOW = 160f;

		private static readonly Bounds WINDOW = Between(new Vector3(-1.2f, 1.8f, 4.08f), new Vector3(4.5f, 4.3f, 4.08f));
		private static readonly Bounds[] SNOW_ZONES =
		{
			Between(new Vector3(-18f, -3.5f, -9f), new Vector3(-6f, 9f, 7f)),
			Between(new Vector3(-8f, -3.5f, 5f), new Vector3(10f, 9f, 17f)),
		};
		private static readonly Bounds[] DUST_ZONES =
		{
			Between(new Vector3(-10f, -1.4f, -8f), new Vector3(-6f, 1.6f, 0f)),
			Between(new Vector3(5f, -1.4f, 5f), new Vector3(10f, 1.6f, 9f)),
		};

		private static readonly Color32[] SNOW_COLORS = { new(255, 255, 255, 255), new(207, 224, 238, 255), new(159, 184, 208, 255) };
		private static readonly Color32[] DUST_COLORS = { new(185, 184, 194, 255), new(139, 138, 149, 255) };
		private static readonly Color32[] WING_COLORS = { new(255, 224, 138, 255), new(143, 216, 255, 255), new(255, 179, 200, 255), new(255, 255, 255, 255), new(255, 157, 92, 255) };
		private static readonly Color32[] JUNK_COLORS = { new(141, 153, 166, 255), new(255, 197, 138, 255), new(159, 192, 255, 255) };
		private static readonly Color32 FEVER_COLOR = new(255, 224, 138, 255);

		/// <summary>집마다 창밖 조각의 색과 흐름 (원본 그림 한 칸 단위, 아래가 양수)</summary>
		private static readonly (Color32 Color, Vector2 Flow)[] WINDOW_LOOKS =
		{
			(new(255, 255, 255, 255), new(0f, 28f)),
			(new(255, 217, 200, 255), new(-16f, 5f)),
			(new(255, 255, 255, 255), new(22f, -3f)),
			(new(255, 179, 200, 255), new(14f, 9f)),
			(new(255, 255, 255, 255), new(-5f, 0f)),
			(new(255, 224, 138, 255), new(-3f, 0f)),
		};

		private enum Motion
		{
			Fall = 0,
			Flutter = 1,
			Drift = 2,
		}

		private struct Mote
		{
			public Motion Motion;
			public Bounds Zone;
			public Vector3 Position;
			public Vector3 Velocity;
			public float Size;
			public float Phase;
			public Color32 Color;
		}

		private readonly NoWorkSpecks specks;
		private readonly List<Mote> outside = new();
		private readonly Mote[] window = new Mote[WINDOW_COUNT];
		private int house;
		private float clock;

		public NoWorkWeather(Transform room, Material material, float pitch)
		{
			specks = new NoWorkSpecks(room, CAPACITY, material, pitch);
			for (int i = 0; i < WINDOW_COUNT; i++)
				window[i] = new Mote { Zone = WINDOW, Position = Inside(WINDOW), Size = PIXEL * (Random.value < 0.25f ? 2f : 1f), Phase = Random.Range(0.15f, 0.55f) };
		}

		public void ShowHouse(int index)
		{
			house = index;
			outside.Clear();
			switch (index)
			{
				case 0:
					Fill(SNOW_COUNT, SNOW_ZONES, SNOW_COLORS, i => new Vector3(0f, -1f - (i % 5 * 0.25f), 0f), 0.072f);
					break;
				case 3:
					FillButterflies();
					break;
				case 4:
					FillJunk();
					break;
				case 5:
					Fill(DUST_COUNT, DUST_ZONES, DUST_COLORS, _ => new Vector3(0f, 0.18f, 0f), 0.072f);
					break;
			}
		}

		public void Tick(float seconds, bool isFever)
		{
			float passed = seconds * (isFever ? FEVER_RUSH : 1f);
			clock += passed;
			specks.Begin();
			TickWindow(seconds, isFever);
			for (int i = 0; i < outside.Count; i++)
				outside[i] = TickOutside(outside[i], passed);
			specks.End();
		}

		public void Dispose() => specks.Dispose();

		private void TickWindow(float seconds, bool isFever)
		{
			(Color32 color, Vector2 flow) = WINDOW_LOOKS[house];
			if (isFever)
			{
				color = FEVER_COLOR;
				flow.y = -FEVER_FLOW;
			}
			for (int i = 0; i < window.Length; i++)
			{
				Mote mote = window[i];
				float sway = Mathf.Sin(clock + (mote.Position.y * 2.5f)) * 3f;
				mote.Position += new Vector3((flow.x * mote.Phase) + sway, -flow.y * mote.Phase, 0f) * (PIXEL * seconds);
				mote.Position = Wrap(mote.Position, mote.Zone);
				window[i] = mote;
				specks.Add(mote.Position, mote.Size, mote.Size, color);
			}
		}

		private Mote TickOutside(Mote mote, float passed)
		{
			switch (mote.Motion)
			{
				case Motion.Flutter:
				{
					float angle = (clock * mote.Velocity.x) + (mote.Phase * 2f);
					Vector3 position = mote.Position + new Vector3(Mathf.Sin(angle) * 1.3f, Mathf.Sin(angle * 2.3f) * 0.28f, -Mathf.Cos(angle * 0.8f) * 1.3f);
					float wing = 0.1f + (Mathf.Abs(Mathf.Sin((clock * 7f) + mote.Phase)) * mote.Size);
					specks.Add(position, wing, mote.Size, mote.Color);
					break;
				}
				case Motion.Drift:
				{
					Vector3 sway = new(Mathf.Sin((clock * 0.2f) + mote.Phase) * 0.7f, Mathf.Sin((clock * 0.33f) + mote.Phase) * 0.5f, Mathf.Cos((clock * 0.21f) + mote.Phase) * 0.5f);
					float turn = 0.4f + (Mathf.Abs(Mathf.Sin((clock * 0.6f) + mote.Phase)) * 0.6f);
					specks.Add(mote.Position + sway, mote.Size, mote.Size * turn, mote.Color);
					break;
				}
				default:
					mote.Position += (mote.Velocity + new Vector3(Mathf.Sin(clock + mote.Phase) * 0.35f, 0f, 0f)) * passed;
					mote.Position = Wrap(mote.Position, mote.Zone);
					specks.Add(mote.Position, mote.Size, mote.Size, mote.Color);
					break;
			}
			return mote;
		}

		private void Fill(int count, Bounds[] zones, Color32[] colors, Func<int, Vector3> velocityOf, float size)
		{
			for (int i = 0; i < count; i++)
			{
				Bounds zone = zones[i % zones.Length];
				outside.Add(new Mote { Zone = zone, Position = Inside(zone), Velocity = velocityOf(i), Size = size, Phase = i, Color = NoWorkRig.Pick(colors) });
			}
		}

		private void FillButterflies()
		{
			for (int i = 0; i < BUTTERFLY_COUNT; i++)
			{
				Vector3 home = (i % 3) switch
				{
					0 => new Vector3(Random.Range(-9.8f, -7.8f), Random.Range(0.4f, 2f), Random.Range(-6f, -2f)),
					1 => new Vector3(Random.Range(5f, 9f), Random.Range(0.2f, 1.7f), Random.Range(5.5f, 8.5f)),
					_ => new Vector3(Random.Range(-3f, 6f), -0.9f, Random.Range(-8.4f, -6f)),
				};
				outside.Add(new Mote { Motion = Motion.Flutter, Position = home, Velocity = new Vector3(0.5f + (i % 4 * 0.12f), 0f, 0f), Size = 0.32f, Phase = i, Color = NoWorkRig.Pick(WING_COLORS) });
			}
		}

		private void FillJunk()
		{
			for (int i = 0; i < JUNK_COUNT; i++)
			{
				Vector3 position = i % 2 == 0
					? FromScreen(Random.Range(-11.3f, -6.8f), Random.Range(-5f, 4f), Random.Range(-18f, -6f))
					: FromScreen(Random.Range(6.6f, 10.6f), Random.Range(-5f, 2f), Random.Range(-17f, -7f));
				outside.Add(new Mote { Motion = Motion.Drift, Position = position, Size = Random.Range(0.09f, 0.29f), Phase = Random.Range(0f, 6f), Color = NoWorkRig.Pick(JUNK_COLORS) });
			}
		}

		/// <summary>원본의 화면 자리 (가로, 세로, 깊이) 를 방 좌표로</summary>
		private static Vector3 FromScreen(float across, float height, float depth)
		{
			float slant = Mathf.Sqrt(2f) * across;
			return new Vector3((depth + slant) / 2f, ((height + (0.338f * depth)) / 0.878f) + 1.7f, (slant - depth) / 2f);
		}

		private static Bounds Between(Vector3 low, Vector3 high) => new((low + high) / 2f, high - low);

		private static Vector3 Inside(Bounds zone) =>
			new(Random.Range(zone.min.x, zone.max.x), Random.Range(zone.min.y, zone.max.y), Random.Range(zone.min.z, zone.max.z));

		private static Vector3 Wrap(Vector3 position, Bounds zone) =>
			new(zone.min.x + Mathf.Repeat(position.x - zone.min.x, zone.size.x), zone.min.y + Mathf.Repeat(position.y - zone.min.y, zone.size.y), position.z);
	}
}
