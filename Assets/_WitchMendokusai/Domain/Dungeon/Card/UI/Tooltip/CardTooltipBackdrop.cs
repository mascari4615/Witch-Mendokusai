using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 카드 바탕과 가는 테두리. USS 에 그라데이션이 없어 직접 칠함
	public class CardTooltipBackdrop : VisualElement
	{
		private static readonly CustomStyleProperty<Color> GlowColor = new("--wm-cardtip-glow");
		private static readonly CustomStyleProperty<Color> TopColor = new("--wm-cardtip-base");
		private static readonly CustomStyleProperty<Color> BottomColor = new("--wm-cardtip-floor");
		private static readonly CustomStyleProperty<Color> FrameColor = new("--wm-cardtip-frame");
		private static readonly CustomStyleProperty<float> FrameWidth = new("--wm-cardtip-frame-width");

		// 빛 번짐의 가운데 높이와 반지름 (카드 크기에 대한 비율)
		private static readonly Vector2 GLOW_CENTER = new(0.5f, 0.26f);
		private static readonly Vector2 GLOW_RADIUS = new(0.62f, 0.5f);
		// 빛 번짐이 각지지 않을 만큼의 칸 수
		private const int COLUMNS = 12;
		private const int ROWS = 18;

		private Color glow;
		private Color top;
		private Color bottom;
		private Color frame;
		private float frameWidth;

		public CardTooltipBackdrop()
		{
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				evt.customStyle.TryGetValue(GlowColor, out glow);
				evt.customStyle.TryGetValue(TopColor, out top);
				evt.customStyle.TryGetValue(BottomColor, out bottom);
				evt.customStyle.TryGetValue(FrameColor, out frame);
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
			Outline(context.painter2D, rect);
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

		private void Outline(Painter2D painter, Rect rect)
		{
			float inset = frameWidth * 0.5f;
			painter.lineWidth = frameWidth;
			painter.strokeColor = frame;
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
