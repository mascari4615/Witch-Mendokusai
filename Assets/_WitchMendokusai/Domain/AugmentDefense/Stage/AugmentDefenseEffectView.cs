using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>순간 연출. 규칙이 남긴 목록 (<see cref="AugmentDefenseBattle.Effects"/>) 을 남은 시간만큼 펼쳐 그림</summary>
	public sealed class AugmentDefenseEffectView
	{
		private const int SIDES = 36;

		private readonly AugmentDefenseSettings settings;
		private readonly AugmentDefenseMeshLayer air;
		private AugmentDefenseRun run;
		private Vector3 view;

		public AugmentDefenseEffectView(Transform root, AugmentDefenseSettings settings)
		{
			this.settings = settings;
			// 인물 그림 (정렬 0) 위에 얹힘
			air = new AugmentDefenseMeshLayer(root, "AirEffects", settings.Overlay, 1);
		}

		public AugmentDefenseMeshPen Pen => air.Pen;

		public void Dispose() => air.Dispose();

		public void Apply() => air.Apply();

		public void Draw(AugmentDefenseRun current, AugmentDefenseMeshPen floor, Vector3 viewDirection)
		{
			run = current;
			view = viewDirection;
			foreach (AugmentDefenseEffect effect in run.Battle.Effects)
			{
				float age = 1f - Mathf.Clamp01((float)(effect.TimeLeft / effect.Life));
				Color color = effect.Family == null ? Color.white : settings.Family(effect.Family.Value);
				Draw(effect, age, color, floor);
			}
		}

		private void Draw(AugmentDefenseEffect effect, float age, Color color, AugmentDefenseMeshPen floor)
		{
			float fade = 1f - age;
			float radius = (float)effect.Radius / settings.UnitsPerMeter;
			Vector3 from = settings.ToStage(run.Field, effect.From, settings.FloorLevels.z + 0.02f);
			Vector3 to = settings.ToStage(run.Field, effect.To, settings.FloorLevels.z + 0.02f);
			switch (effect.Kind)
			{
				case AugmentDefenseEffectKind.Bolt:
					Bolt(Hand(from), Body(to), fade, color);
					break;
				case AugmentDefenseEffectKind.Lightning:
					Lightning(effect.SourceUnitId != 0 ? Hand(from) : Body(from), Body(to), fade, color, effect.TargetEnemyId);
					break;
				case AugmentDefenseEffectKind.Ring:
				case AugmentDefenseEffectKind.Halo:
					Ring(floor, from, radius, age, color);
					break;
				case AugmentDefenseEffectKind.Pop:
					Pop(Body(from), age, color);
					break;
				case AugmentDefenseEffectKind.Ground:
					Ground(floor, from, radius, fade, color);
					break;
				case AugmentDefenseEffectKind.Mark:
					Mark(from, age, color);
					break;
				case AugmentDefenseEffectKind.Moon:
					Ring(floor, from, radius, age, color);
					Moon(from, radius, age, color);
					break;
				case AugmentDefenseEffectKind.Fan:
					Sweep(floor, from, to, radius, age, color);
					break;
				case AugmentDefenseEffectKind.Stitch:
					Stitch(Body(Follow(effect.SourceEnemyId, from)), Body(Follow(effect.TargetEnemyId, to)), fade, color);
					break;
				case AugmentDefenseEffectKind.Leak:
					Ring(floor, from, settings.GateRadius * 2f, age, settings.GateCore);
					Pop(Body(from), age, settings.GateCore);
					break;
			}
		}

		private Vector3 Hand(Vector3 ground) => ground + (Vector3.up * settings.UnitHeight * 0.62f);

		private static Vector3 Body(Vector3 ground) => ground + (Vector3.up * 0.42f);

		// 실은 움직이는 적을 따라감. 적이 먼저 사라졌으면 마지막 자리
		private Vector3 Follow(int enemyId, Vector3 fallback)
		{
			foreach (AugmentDefenseEnemy enemy in run.Battle.Enemies)
			{
				if (enemy.Id == enemyId)
					return settings.ToStage(run.Field, enemy.Position, fallback.y);
			}
			return fallback;
		}

		private void Bolt(Vector3 from, Vector3 to, float fade, Color color)
		{
			Color tail = Alpha(color, 0f);
			air.Pen.Ribbon(from, to, 0.04f, 0.24f * fade, tail, Alpha(color, 0.55f * fade), view);
			air.Pen.Ribbon(from, to, 0.01f, 0.09f * fade, tail, Alpha(Bright(color), fade), view);
			Star(to, 0.34f * fade, Alpha(Bright(color), fade));
		}

		private void Lightning(Vector3 from, Vector3 to, float fade, Color color, int seed)
		{
			const int SEGMENTS = 6;
			Vector3 side = Vector3.Cross(to - from, view).normalized;
			Vector3 previous = from;
			for (int i = 1; i <= SEGMENTS; i++)
			{
				float ratio = i / (float)SEGMENTS;
				// 같은 번개는 사라질 때까지 같은 모양
				float jag = i == SEGMENTS ? 0f : (Noise(seed + (i * 7)) - 0.5f) * 0.5f;
				Vector3 next = Vector3.Lerp(from, to, ratio) + (side * jag);
				air.Pen.Ribbon(previous, next, 0.2f * fade, 0.2f * fade, Alpha(color, 0.45f * fade), Alpha(color, 0.45f * fade), view);
				air.Pen.Ribbon(previous, next, 0.07f * fade, 0.07f * fade, Alpha(Bright(color), fade), Alpha(Bright(color), fade), view);
				previous = next;
			}
			Star(to, 0.3f * fade, Alpha(Bright(color), fade));
		}

		private static void Ring(AugmentDefenseMeshPen floor, Vector3 center, float radius, float age, Color color)
		{
			float fade = 1f - age;
			float reach = radius * Mathf.Lerp(0.35f, 1f, 1f - (fade * fade));
			float band = radius * 0.22f * fade;
			floor.Disk(center, reach, SIDES, Alpha(color, 0.06f * fade), Alpha(color, 0.3f * fade));
			floor.Ring(center, Mathf.Max(0f, reach - band), reach, SIDES, Alpha(color, 0f), Alpha(Bright(color), 0.9f * fade));
		}

		private void Pop(Vector3 center, float age, Color color)
		{
			const int SPARKS = 8;
			float fade = 1f - age;
			Quaternion facing = Quaternion.LookRotation(view);
			for (int i = 0; i < SPARKS; i++)
			{
				float angle = Mathf.PI * 2f * (i + (Noise(i) * 0.6f)) / SPARKS;
				Vector3 outward = facing * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
				float near = Mathf.Lerp(0.08f, 0.5f, age);
				air.Pen.Ribbon(center + (outward * near), center + (outward * (near + (0.28f * fade))), 0.09f * fade, 0f, Alpha(Bright(color), fade), Alpha(color, 0f), view);
			}
			Star(center, 0.5f * fade * fade, Alpha(Color.white, 0.8f * fade));
		}

		// 장판. 남는 동안 테두리가 숨쉬고 사라질 때만 옅어짐
		private static void Ground(AugmentDefenseMeshPen floor, Vector3 center, float radius, float left, Color color)
		{
			float fade = Mathf.Clamp01(left * 5f);
			float breath = 0.75f + (Mathf.Sin(Time.time * 6f) * 0.15f);
			floor.Disk(center, radius, SIDES, Alpha(color, 0.12f * fade), Alpha(color, 0.34f * fade));
			floor.Ring(center, radius * 0.94f, radius, SIDES, Alpha(color, 0.1f), Alpha(Bright(color), breath * fade));
		}

		private void Mark(Vector3 ground, float age, Color color)
		{
			float fade = 1f - age;
			Vector3 center = ground + (Vector3.up * (1f + (age * 0.2f)));
			Star(center, 0.42f * fade, Alpha(Bright(color), fade));
		}

		private void Moon(Vector3 ground, float radius, float age, Color color)
		{
			const int SEGMENTS = 18;
			float fade = 1f - age;
			Quaternion facing = Quaternion.LookRotation(view);
			Vector3 center = ground + (Vector3.up * (1.2f + (age * 0.3f)));
			float size = radius * 0.34f;
			for (int i = 0; i < SEGMENTS; i++)
			{
				Vector3 Point(int index, float inset)
				{
					float angle = Mathf.Lerp(0.6f, (Mathf.PI * 2f) - 0.6f, index / (float)SEGMENTS);
					float thickness = Mathf.Sin(Mathf.PI * index / SEGMENTS) * inset;
					return center + (facing * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (size * (1f - thickness)));
				}
				air.Pen.Quad(Point(i, 0f), Point(i + 1, 0f), Point(i + 1, 0.42f), Point(i, 0.42f), Alpha(Bright(color), fade), Alpha(color, 0.7f * fade));
			}
		}

		private static void Sweep(AugmentDefenseMeshPen floor, Vector3 from, Vector3 to, float radius, float age, Color color)
		{
			const float HALF_ANGLE = 0.72f;
			const int SEGMENTS = 18;
			float fade = 1f - age;
			Vector3 aim = to - from;
			float center = Mathf.Atan2(aim.z, aim.x);
			float reach = radius * Mathf.Lerp(0.5f, 1f, 1f - (fade * fade));
			floor.Arc(from, 0f, reach, center - HALF_ANGLE, HALF_ANGLE * 2f, SEGMENTS, Alpha(color, 0.05f * fade), Alpha(color, 0.5f * fade));
			floor.Arc(from, reach * 0.88f, reach, center - HALF_ANGLE, HALF_ANGLE * 2f, SEGMENTS, Alpha(color, 0f), Alpha(Bright(color), fade));
		}

		private void Stitch(Vector3 from, Vector3 to, float left, Color color)
		{
			const int DASHES = 9;
			float fade = Mathf.Clamp01(left * 5f);
			for (int i = 0; i < DASHES; i++)
			{
				Vector3 start = Vector3.Lerp(from, to, i / (float)DASHES);
				Vector3 end = Vector3.Lerp(from, to, (i + 0.6f) / DASHES);
				air.Pen.Ribbon(start, end, 0.05f, 0.05f, Alpha(Bright(color), fade), Alpha(Bright(color), fade), view);
			}
			Star(from, 0.22f, Alpha(color, fade));
			Star(to, 0.22f, Alpha(color, fade));
		}

		// 네 갈래로 빛나는 점
		private void Star(Vector3 center, float size, Color color)
		{
			Quaternion facing = Quaternion.LookRotation(view);
			Vector3 up = facing * Vector3.up * size;
			Vector3 right = facing * Vector3.right * size;
			const float WAIST = 0.16f;
			air.Pen.Quad(center - (right * WAIST), center + up, center + (right * WAIST), center - up, color);
			air.Pen.Quad(center - (up * WAIST), center + right, center + (up * WAIST), center - right, color);
		}

		private static float Noise(int seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.547f, 1f);

		private static Color Bright(Color color) => Color.Lerp(color, Color.white, 0.6f);

		private static Color Alpha(Color color, float alpha)
		{
			color.a = alpha;
			return color;
		}
	}
}
