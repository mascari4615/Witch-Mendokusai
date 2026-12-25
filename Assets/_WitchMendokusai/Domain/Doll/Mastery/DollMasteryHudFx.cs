using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 숙련 막대 HUD 에서 잠깐 살다 사라지는 것 (나는 조각, 파편, 고리, 빛). 그리기만 맡고 언제 무엇을 낼지는 DollMasteryHud
	// 모든 모양은 태어난 뒤 지난 시간 하나로 정해짐. 자리는 이 요소 기준
	public sealed class DollMasteryHudFx : VisualElement
	{
		public const string USS_CLASS = "wm-mastery__fx";

		private const int TRAIL_STEPS = 12;
		private const int DISC_CORNERS = 28;
		private const float FULL_TURN = Mathf.PI * 2f;

		private readonly List<Effect> effects = new();
		private float now;

		private delegate void DrawAction(MeshGenerationContext context, float age, float ratio);

		private readonly struct Effect
		{
			public readonly float Start;
			public readonly float Life;
			public readonly DrawAction Draw;

			public Effect(float start, float life, DrawAction draw)
			{
				Start = start;
				Life = life;
				Draw = draw;
			}
		}

		public int Count => effects.Count;

		public DollMasteryHudFx()
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_CLASS);
			generateVisualContent += Draw;
		}

		public void ClearEffects()
		{
			effects.Clear();
			MarkDirtyRepaint();
		}

		// 남은 것이 있을 때만 다시 그림. 마지막 것이 사라진 순간에도 한 번
		public void Advance(float time)
		{
			if (effects.Count == 0)
				return;
			now = time;
			effects.RemoveAll(effect => time >= effect.Start + effect.Life);
			MarkDirtyRepaint();
		}

		// from 에서 control 쪽으로 휘어 to 에 꽂히는 조각. color 는 꼬리, endColor 를 주면 가는 동안 흰색을 거쳐 바뀜
		public void AddShard(float start, float seconds, Vector2 from, Vector2 control, Vector2 to, float size, Color color, Color endColor)
		{
			effects.Add(new Effect(start, seconds, (context, age, ratio) =>
			{
				float head = Mathf.Lerp(ratio, ratio * ratio, 0.75f);
				Color tail = color == endColor ? color
					: head < 0.6f ? Color.Lerp(color, Color.white, head / 0.6f) : Color.Lerp(Color.white, endColor, (head - 0.6f) / 0.4f);
				Painter2D painter = context.painter2D;
				painter.lineCap = LineCap.Round;
				for (int i = TRAIL_STEPS - 1; i >= 0; i--)
				{
					float remain = 1f - (float)i / TRAIL_STEPS;
					painter.strokeColor = Fade(Color.Lerp(tail, Color.white, remain * remain * 0.6f), remain);
					painter.lineWidth = size * 1.2f * remain;
					painter.BeginPath();
					painter.MoveTo(Curve(from, control, to, Mathf.Max(0f, head - i * 0.026f)));
					painter.LineTo(Curve(from, control, to, Mathf.Max(0f, head - (i + 1) * 0.026f)));
					painter.Stroke();
				}
				Vector2 position = Curve(from, control, to, head);
				Vector2 direction = Curve(from, control, to, head + 0.02f) - position;
				DrawDisc(context, position, size * 3.6f, Fade(tail, 0.7f));
				DrawDiamond(painter, position, size, Mathf.Atan2(direction.y, direction.x) + Mathf.PI / 2f, Color.white);
			}));
		}

		// 사방으로 튀었다 떨어지는 작은 마름모. seed 가 같으면 같은 모양
		public void AddSparks(float start, float seconds, Vector2 origin, int count, float distance, Color color, Color hotColor, int seed)
		{
			effects.Add(new Effect(start, seconds, (context, age, ratio) =>
			{
				System.Random random = new(seed);
				for (int i = 0; i < count; i++)
				{
					float angle = (float)random.NextDouble() * FULL_TURN;
					float reach = distance * (0.45f + 0.55f * (float)random.NextDouble());
					float progress = ratio / (0.6f + 0.4f * (float)random.NextDouble());
					float size = 1.2f + 1.8f * (float)random.NextDouble();
					if (progress >= 1f)
						continue;
					Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (reach * EaseOut(progress));
					offset.y += distance * 0.6f * progress * progress;
					Color shown = Color.Lerp(hotColor, color, progress * 2f);
					DrawDiamond(context.painter2D, origin + offset, size * (1f - progress * 0.7f), angle + progress * 2f, Fade(shown, 1f - progress * progress));
				}
			}));
		}

		public void AddRing(float start, float seconds, Vector2 center, float fromRadius, float toRadius, Color color)
		{
			effects.Add(new Effect(start, seconds, (context, age, ratio) =>
			{
				Painter2D painter = context.painter2D;
				painter.strokeColor = Fade(color, 1f - ratio);
				painter.lineWidth = Mathf.Lerp(5f, 0.8f, ratio);
				painter.BeginPath();
				painter.Arc(center, Mathf.Lerp(fromRadius, toRadius, EaseOut(ratio)), 0f, 360f);
				painter.Stroke();
			}));
		}

		// 번진 둥근 빛
		public void AddGlow(float start, float seconds, Vector2 center, float radius, Color color)
			=> effects.Add(new Effect(start, seconds, (context, age, ratio) => DrawDisc(context, center, radius, Fade(color, (1f - ratio) * (1f - ratio)))));

		// 칸 위로 솟는 빛. 위로 갈수록 투명
		public void AddColumn(float start, float seconds, Rect cell, float height, Color color)
		{
			effects.Add(new Effect(start, seconds, (context, age, ratio) =>
			{
				Color bottom = Fade(color, (1f - ratio) * (1f - ratio));
				float top = cell.yMin - height * EaseOut(Mathf.Clamp01(ratio * 3f));
				DrawGradient(context, new Rect(cell.xMin, top, cell.width, cell.center.y - top), Fade(color, 0f), Fade(color, 0f), bottom, bottom);
			}));
		}

		// 가운데에서 양옆으로 뻗는 얇은 빛
		public void AddBeam(float start, float seconds, Vector2 center, float halfWidth, float height, Color color)
		{
			effects.Add(new Effect(start, seconds, (context, age, ratio) =>
			{
				Color middle = Fade(color, (1f - ratio) * (1f - ratio));
				Color end = Fade(color, 0f);
				float width = halfWidth * Mathf.Lerp(0.3f, 1f, EaseOut(ratio));
				float thickness = Mathf.Lerp(height, 1f, EaseOut(ratio));
				float top = center.y - thickness / 2f;
				DrawGradient(context, new Rect(center.x - width, top, width, thickness), end, middle, middle, end);
				DrawGradient(context, new Rect(center.x, top, width, thickness), middle, end, end, middle);
			}));
		}

		private void Draw(MeshGenerationContext context)
		{
			foreach (Effect effect in effects)
			{
				float age = now - effect.Start;
				if (age >= 0f && age < effect.Life)
					effect.Draw(context, age, age / effect.Life);
			}
		}

		private static float EaseOut(float ratio) => 1f - Mathf.Pow(1f - Mathf.Clamp01(ratio), 3f);

		private static Color Fade(Color color, float alpha)
		{
			color.a *= Mathf.Clamp01(alpha);
			return color;
		}

		private static Vector2 Curve(Vector2 from, Vector2 control, Vector2 to, float ratio)
			=> Vector2.LerpUnclamped(Vector2.LerpUnclamped(from, control, ratio), Vector2.LerpUnclamped(control, to, ratio), ratio);

		private static void DrawDiamond(Painter2D painter, Vector2 center, float size, float radians, Color color)
		{
			Vector2 along = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)) * (size * 1.7f);
			Vector2 across = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * size;
			painter.fillColor = color;
			painter.BeginPath();
			painter.MoveTo(center - along);
			painter.LineTo(center + across);
			painter.LineTo(center + along);
			painter.LineTo(center - across);
			painter.ClosePath();
			painter.Fill();
		}

		// 가운데가 진하고 가장자리가 투명한 원. 중간 고리 하나로 빛이 부드럽게 줄어듦
		private static void DrawDisc(MeshGenerationContext context, Vector2 center, float radius, Color color)
		{
			MeshWriteData mesh = context.Allocate(1 + DISC_CORNERS * 2, DISC_CORNERS * 9);
			SetVertex(mesh, center, color);
			for (int ring = 1; ring <= 2; ring++)
			{
				for (int i = 0; i < DISC_CORNERS; i++)
				{
					float angle = FULL_TURN * i / DISC_CORNERS;
					Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * (ring == 1 ? 0.35f : 1f));
					SetVertex(mesh, center + offset, Fade(color, ring == 1 ? 0.45f : 0f));
				}
			}
			for (int i = 0; i < DISC_CORNERS; i++)
			{
				int inner = 1 + i;
				int innerNext = 1 + (i + 1) % DISC_CORNERS;
				SetTriangle(mesh, 0, inner, innerNext);
				SetTriangle(mesh, inner, inner + DISC_CORNERS, innerNext + DISC_CORNERS);
				SetTriangle(mesh, inner, innerNext + DISC_CORNERS, innerNext);
			}
		}

		private static void DrawGradient(MeshGenerationContext context, Rect rect, Color topLeft, Color topRight, Color bottomRight, Color bottomLeft)
		{
			MeshWriteData mesh = context.Allocate(4, 6);
			SetVertex(mesh, new Vector2(rect.xMin, rect.yMin), topLeft);
			SetVertex(mesh, new Vector2(rect.xMax, rect.yMin), topRight);
			SetVertex(mesh, new Vector2(rect.xMax, rect.yMax), bottomRight);
			SetVertex(mesh, new Vector2(rect.xMin, rect.yMax), bottomLeft);
			SetTriangle(mesh, 0, 1, 2);
			SetTriangle(mesh, 0, 2, 3);
		}

		private static void SetVertex(MeshWriteData mesh, Vector2 position, Color color)
			=> mesh.SetNextVertex(new Vertex { position = new Vector3(position.x, position.y, Vertex.nearZ), tint = color });

		private static void SetTriangle(MeshWriteData mesh, int first, int second, int third)
		{
			mesh.SetNextIndex((ushort)first);
			mesh.SetNextIndex((ushort)second);
			mesh.SetNextIndex((ushort)third);
		}
	}
}
