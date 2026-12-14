using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 모서리를 깎은 카드 바탕과 금속 테두리. USS 에 그라데이션과 깎인 모서리가 없어 직접 칠함
	public class CardTooltipBackdrop : VisualElement
	{
		private static readonly CustomStyleProperty<Color> TopColor = new("--wm-cardtip-glow");
		private static readonly CustomStyleProperty<Color> MiddleColor = new("--wm-cardtip-base");
		private static readonly CustomStyleProperty<Color> BottomColor = new("--wm-cardtip-floor");
		private static readonly CustomStyleProperty<Color> FrameColor = new("--wm-cardtip-frame");
		private static readonly CustomStyleProperty<Color> FrameShadeColor = new("--wm-cardtip-frame-shade");
		private static readonly CustomStyleProperty<float> CornerLength = new("--wm-cardtip-corner");

		// 테두리 선의 굵기와 안쪽 여백 (논리 픽셀)
		private const float SHADE_WIDTH = 7f;
		private const float EDGE_WIDTH = 2f;
		private const float INNER_INSET = 9f;

		private Color top;
		private Color middle;
		private Color bottom;
		private Color frame;
		private Color frameShade;
		private float corner;

		public CardTooltipBackdrop()
		{
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				evt.customStyle.TryGetValue(TopColor, out top);
				evt.customStyle.TryGetValue(MiddleColor, out middle);
				evt.customStyle.TryGetValue(BottomColor, out bottom);
				evt.customStyle.TryGetValue(FrameColor, out frame);
				evt.customStyle.TryGetValue(FrameShadeColor, out frameShade);
				evt.customStyle.TryGetValue(CornerLength, out corner);
				MarkDirtyRepaint();
			});
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect rect = contentRect;
			if (rect.width <= 0f || rect.height <= 0f)
				return;

			Fill(context, rect);
			Outline(context.painter2D, rect, SHADE_WIDTH * 0.5f, SHADE_WIDTH, frameShade);
			Outline(context.painter2D, rect, EDGE_WIDTH * 0.5f, EDGE_WIDTH, frame);
			Outline(context.painter2D, rect, INNER_INSET, EDGE_WIDTH * 0.5f, frame);
		}

		// 가로 띠 네 개로 쌓아 위아래 모서리를 깎고 세 색을 잇기
		private void Fill(MeshGenerationContext context, Rect rect)
		{
			float[] heights = { rect.yMin, rect.yMin + corner, rect.center.y, rect.yMax - corner, rect.yMax };
			float[] insets = { corner, 0f, 0f, 0f, corner };
			MeshWriteData mesh = context.Allocate(heights.Length * 2, (heights.Length - 1) * 6);
			for (int i = 0; i < heights.Length; i++)
			{
				float ratio = (heights[i] - rect.yMin) / rect.height;
				Color color = ratio < 0.5f ? Color.Lerp(top, middle, ratio * 2f) : Color.Lerp(middle, bottom, ratio * 2f - 1f);
				Point(mesh, rect.xMin + insets[i], heights[i], color);
				Point(mesh, rect.xMax - insets[i], heights[i], color);
			}
			for (int i = 0; i < heights.Length - 1; i++)
			{
				ushort first = (ushort)(i * 2);
				foreach (int offset in new[] { 0, 1, 2, 2, 1, 3 })
					mesh.SetNextIndex((ushort)(first + offset));
			}
		}

		private void Outline(Painter2D painter, Rect rect, float inset, float width, Color color)
		{
			float left = rect.xMin + inset;
			float right = rect.xMax - inset;
			float upper = rect.yMin + inset;
			float lower = rect.yMax - inset;
			float cut = Mathf.Max(0f, corner - inset * 0.5f);

			painter.lineWidth = width;
			painter.strokeColor = color;
			painter.BeginPath();
			painter.MoveTo(new Vector2(left + cut, upper));
			painter.LineTo(new Vector2(right - cut, upper));
			painter.LineTo(new Vector2(right, upper + cut));
			painter.LineTo(new Vector2(right, lower - cut));
			painter.LineTo(new Vector2(right - cut, lower));
			painter.LineTo(new Vector2(left + cut, lower));
			painter.LineTo(new Vector2(left, lower - cut));
			painter.LineTo(new Vector2(left, upper + cut));
			painter.ClosePath();
			painter.Stroke();
		}

		private static void Point(MeshWriteData mesh, float x, float y, Color color)
			=> mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = color });
	}
}
