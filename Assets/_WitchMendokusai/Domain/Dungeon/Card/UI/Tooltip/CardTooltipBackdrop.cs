using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 카드 바탕과 겹테두리. USS 에 그라데이션과 겹선이 없어 직접 칠함
	public class CardTooltipBackdrop : VisualElement
	{
		private static readonly CustomStyleProperty<Color> GlowColor = new("--wm-cardtip-glow");
		private static readonly CustomStyleProperty<Color> TopColor = new("--wm-cardtip-base");
		private static readonly CustomStyleProperty<Color> BottomColor = new("--wm-cardtip-floor");
		private static readonly CustomStyleProperty<Color> FrameColor = new("--wm-cardtip-frame");
		private static readonly CustomStyleProperty<Color> InnerColor = new("--wm-cardtip-inner");
		private static readonly CustomStyleProperty<Color> HaloColor = new("--wm-cardtip-halo");
		private static readonly CustomStyleProperty<float> FrameWidth = new("--wm-cardtip-frame-width");

		// 빛 번짐의 가운데와 반지름 (카드 크기에 대한 비율)
		private static readonly Vector2 GLOW_CENTER = new(0.5f, 0f);
		private static readonly Vector2 GLOW_RADIUS = new(0.86f, 0.4f);
		private const int COLUMNS = 12;
		private const int ROWS = 18;
		// 바깥 검은 선, 안쪽 선의 자리 (논리 픽셀)
		private const float OUTLINE_WIDTH = 1.5f;
		private const float INNER_INSET = 6f;
		// 고른 카드 둘레의 번짐: 겹 수, 한 겹 폭, 가장 안쪽 진하기, 모서리 호를 나누는 수
		private const int HALO_STEPS = 12;
		private const float HALO_STEP = 2.5f;
		private const float HALO_ALPHA = 0.55f;
		private const int HALO_CORNER = 6;

		private Color glow;
		private Color top;
		private Color bottom;
		private Color frame;
		private Color inner;
		private Color halo;
		private float frameWidth;

		public CardTooltipBackdrop()
		{
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				// 조건이 풀린 값이 남지 않게 먼저 비움
				halo = Color.clear;
				evt.customStyle.TryGetValue(GlowColor, out glow);
				evt.customStyle.TryGetValue(TopColor, out top);
				evt.customStyle.TryGetValue(BottomColor, out bottom);
				evt.customStyle.TryGetValue(FrameColor, out frame);
				evt.customStyle.TryGetValue(InnerColor, out inner);
				evt.customStyle.TryGetValue(HaloColor, out halo);
				evt.customStyle.TryGetValue(FrameWidth, out frameWidth);
				MarkDirtyRepaint();
			});
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect rect = contentRect;
			if (rect.width <= 0f || rect.height <= 0f)
				return;

			Fill(context, rect);
			Painter2D painter = context.painter2D;
			if (halo.a > 0f)
				Halo(context, rect);
			Outline(painter, rect, -OUTLINE_WIDTH * 0.5f, OUTLINE_WIDTH, new Color(0.01f, 0.01f, 0.02f));
			Outline(painter, rect, frameWidth * 0.5f, frameWidth, frame);
			Outline(painter, rect, INNER_INSET, 1f, inner);
		}

		private void Fill(MeshGenerationContext context, Rect rect)
		{
			MeshWriteData mesh = context.Allocate((COLUMNS + 1) * (ROWS + 1), COLUMNS * ROWS * 6);
			for (int i = 0; i <= ROWS; i++)
			{
				for (int j = 0; j <= COLUMNS; j++)
				{
					Vector2 ratio = new((float)j / COLUMNS, (float)i / ROWS);
					Vector2 offset = (ratio - GLOW_CENTER) / GLOW_RADIUS;
					Color color = Color.Lerp(glow, Color.Lerp(top, bottom, ratio.y), Mathf.Clamp01(offset.magnitude));
					Vector3 position = new(rect.xMin + ratio.x * rect.width, rect.yMin + ratio.y * rect.height, Vertex.nearZ);
					mesh.SetNextVertex(new Vertex { position = position, tint = color });
				}
			}
			for (int i = 0; i < ROWS; i++)
			{
				for (int j = 0; j < COLUMNS; j++)
				{
					int first = i * (COLUMNS + 1) + j;
					int below = first + COLUMNS + 1;
					foreach (int index in new[] { first, first + 1, below, below, first + 1, below + 1 })
						mesh.SetNextIndex((ushort)index);
				}
			}
		}

		// 선을 겹쳐 긋는 대신 둥근 고리를 한 장의 면으로. 겹치는 자리가 없어 모서리에 이음새가 없음
		private void Halo(MeshGenerationContext context, Rect rect)
		{
			int around = 4 * (HALO_CORNER + 1);
			MeshWriteData mesh = context.Allocate((HALO_STEPS + 1) * around, HALO_STEPS * around * 6);
			Vector2[] corners = { new(rect.xMax, rect.yMin), new(rect.xMax, rect.yMax), new(rect.xMin, rect.yMax), new(rect.xMin, rect.yMin) };
			for (int ring = 0; ring <= HALO_STEPS; ring++)
			{
				float remain = 1f - (float)ring / HALO_STEPS;
				Color color = halo;
				color.a *= remain * remain * HALO_ALPHA;
				for (int i = 0; i < 4; i++)
				{
					for (int j = 0; j <= HALO_CORNER; j++)
					{
						float angle = (-90f + 90f * i + 90f * j / HALO_CORNER) * Mathf.Deg2Rad;
						Vector2 point = corners[i] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * HALO_STEP);
						mesh.SetNextVertex(new Vertex { position = new Vector3(point.x, point.y, Vertex.nearZ), tint = color });
					}
				}
			}
			for (int ring = 0; ring < HALO_STEPS; ring++)
			{
				for (int i = 0; i < around; i++)
				{
					int first = ring * around + i;
					int next = ring * around + (i + 1) % around;
					foreach (int index in new[] { first, first + around, next, next, first + around, next + around })
						mesh.SetNextIndex((ushort)index);
				}
			}
		}

		// inset 이 음수면 칸 바깥
		private static void Outline(Painter2D painter, Rect rect, float inset, float width, Color color)
		{
			painter.lineWidth = width;
			painter.strokeColor = color;
			painter.BeginPath();
			painter.MoveTo(new Vector2(rect.xMin + inset, rect.yMin + inset));
			painter.LineTo(new Vector2(rect.xMax - inset, rect.yMin + inset));
			painter.LineTo(new Vector2(rect.xMax - inset, rect.yMax - inset));
			painter.LineTo(new Vector2(rect.xMin + inset, rect.yMax - inset));
			painter.ClosePath();
			painter.Stroke();
		}
	}
}
