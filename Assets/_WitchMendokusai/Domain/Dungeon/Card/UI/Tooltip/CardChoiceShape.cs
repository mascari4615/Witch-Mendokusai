using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 비스듬한 바탕 판. 버튼은 육각, 진화 꼬리표는 오른쪽이 비스듬한 사다리꼴
	public class CardChoiceShape : VisualElement
	{
		private static readonly CustomStyleProperty<Color> TopColor = new("--wm-shape-top");
		private static readonly CustomStyleProperty<Color> BottomColor = new("--wm-shape-bottom");
		private static readonly CustomStyleProperty<Color> EdgeColor = new("--wm-shape-edge");
		private static readonly CustomStyleProperty<float> Slant = new("--wm-shape-slant");

		private readonly bool pointedLeft;
		private Color top;
		private Color bottom;
		private Color edge;
		private float slant;

		public CardChoiceShape(bool pointedLeft)
		{
			this.pointedLeft = pointedLeft;
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				edge = Color.clear;
				evt.customStyle.TryGetValue(TopColor, out top);
				evt.customStyle.TryGetValue(BottomColor, out bottom);
				evt.customStyle.TryGetValue(EdgeColor, out edge);
				evt.customStyle.TryGetValue(Slant, out slant);
				MarkDirtyRepaint();
			});
		}

		private void Draw(MeshGenerationContext context)
		{
			// contentRect 는 padding 을 뺀 칸이라 글자 둘레 여백까지 칠하려면 전체 크기
			Rect rect = new(Vector2.zero, layout.size);
			if (rect.width <= 0f || rect.height <= 0f)
				return;

			// 왼쪽 위부터 시계 방향. 왼쪽이 뾰족하지 않으면 왼 변은 곧음
			Vector2[] points = pointedLeft
				? new[] { new Vector2(rect.xMin + slant, rect.yMin), new Vector2(rect.xMax - slant, rect.yMin), new Vector2(rect.xMax, rect.center.y),
					new Vector2(rect.xMax - slant, rect.yMax), new Vector2(rect.xMin + slant, rect.yMax), new Vector2(rect.xMin, rect.center.y) }
				: new[] { new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin), new Vector2(rect.xMax - slant, rect.yMax),
					new Vector2(rect.xMin, rect.yMax) };

			MeshWriteData mesh = context.Allocate(points.Length, (points.Length - 2) * 3);
			foreach (Vector2 point in points)
			{
				Color color = Color.Lerp(top, bottom, (point.y - rect.yMin) / rect.height);
				mesh.SetNextVertex(new Vertex { position = new Vector3(point.x, point.y, Vertex.nearZ), tint = color });
			}
			for (int i = 1; i < points.Length - 1; i++)
			{
				mesh.SetNextIndex(0);
				mesh.SetNextIndex((ushort)i);
				mesh.SetNextIndex((ushort)(i + 1));
			}

			if (edge.a <= 0f)
				return;
			Painter2D painter = context.painter2D;
			painter.lineWidth = 1.5f;
			painter.strokeColor = edge;
			painter.BeginPath();
			painter.MoveTo(points[0]);
			for (int i = 1; i < points.Length; i++)
				painter.LineTo(points[i]);
			painter.ClosePath();
			painter.Stroke();
		}
	}
}
