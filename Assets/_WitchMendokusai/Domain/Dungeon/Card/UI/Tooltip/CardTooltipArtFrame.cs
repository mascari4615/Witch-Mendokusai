using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 장비 그림을 담는 금속 액자. 진화 카드는 뒤에 빛살
	public class CardTooltipArtFrame : VisualElement
	{
		private static readonly CustomStyleProperty<Color> MetalLight = new("--wm-cardtip-metal");
		private static readonly CustomStyleProperty<Color> MetalDark = new("--wm-cardtip-metal-dark");
		private static readonly CustomStyleProperty<Color> CoreColor = new("--wm-cardtip-core");
		private static readonly CustomStyleProperty<Color> CoreEdge = new("--wm-cardtip-core-edge");
		private static readonly CustomStyleProperty<Color> RayColor = new("--wm-cardtip-rays");
		private static readonly CustomStyleProperty<float> FrameSize = new("--wm-cardtip-art-size");

		private static readonly Color SHADE = new(0.01f, 0.01f, 0.02f);
		private static readonly Color FLOOR = new(0.012f, 0.023f, 0.043f);
		private const float BEVEL = 5f;
		private const int RAY_COUNT = 22;
		private const float RAY_DEGREES = 3.5f;
		private const int CORE_CELLS = 8;

		private Color light;
		private Color dark;
		private Color core;
		private Color coreEdge;
		private Color rays;
		private float size;

		public CardTooltipArtFrame()
		{
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				rays = Color.clear;
				evt.customStyle.TryGetValue(MetalLight, out light);
				evt.customStyle.TryGetValue(MetalDark, out dark);
				evt.customStyle.TryGetValue(CoreColor, out core);
				evt.customStyle.TryGetValue(CoreEdge, out coreEdge);
				evt.customStyle.TryGetValue(RayColor, out rays);
				evt.customStyle.TryGetValue(FrameSize, out size);
				MarkDirtyRepaint();
			});
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect rect = contentRect;
			if (rect.width <= 0f || rect.height <= 0f || size <= 0f)
				return;

			Vector2 center = rect.center;
			if (rays.a > 0f)
				DrawRays(context, rect);

			Rect frame = new(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
			Metal(context, frame);
			Rect well = new(frame.x + BEVEL, frame.y + BEVEL, frame.width - BEVEL * 2f, frame.height - BEVEL * 2f);
			Well(context, well);

			Painter2D painter = context.painter2D;
			Square(painter, frame, 2f, SHADE);
			Square(painter, well, 2f, SHADE);
		}

		// 빛살은 칸 양옆까지. 위아래로 넘치는 것은 칸 가장자리에서 자름
		private void DrawRays(MeshGenerationContext context, Rect rect)
		{
			MeshWriteData mesh = context.Allocate(RAY_COUNT * 3, RAY_COUNT * 3);
			Vector2 center = rect.center;
			float radius = rect.width * 0.55f;
			for (int i = 0; i < RAY_COUNT; i++)
			{
				float angle = 360f * i / RAY_COUNT;
				Vertex(mesh, center, rays);
				Tip(mesh, rect, Direction(angle - RAY_DEGREES), radius);
				Tip(mesh, rect, Direction(angle + RAY_DEGREES), radius);
				for (int j = 0; j < 3; j++)
					mesh.SetNextIndex((ushort)(i * 3 + j));
			}
		}

		private void Tip(MeshWriteData mesh, Rect rect, Vector2 direction, float radius)
		{
			float length = Mathf.Min(radius,
				rect.width * 0.5f / Mathf.Max(Mathf.Abs(direction.x), Mathf.Epsilon),
				rect.height * 0.5f / Mathf.Max(Mathf.Abs(direction.y), Mathf.Epsilon));
			Color color = rays;
			color.a *= 1f - length / radius * 0.95f;
			Vertex(mesh, rect.center + direction * length, color);
		}

		// 왼쪽 위 흰 빛에서 오른쪽 아래로 흐르는 금속 면. 모서리 넷의 색을 섞음
		private void Metal(MeshGenerationContext context, Rect rect)
		{
			MeshWriteData mesh = context.Allocate(4, 6);
			Vertex(mesh, new Vector2(rect.xMin, rect.yMin), Color.white);
			Vertex(mesh, new Vector2(rect.xMax, rect.yMin), light);
			Vertex(mesh, new Vector2(rect.xMax, rect.yMax), light * 0.75f + SHADE);
			Vertex(mesh, new Vector2(rect.xMin, rect.yMax), dark);
			foreach (ushort index in new ushort[] { 0, 1, 2, 0, 2, 3 })
				mesh.SetNextIndex(index);
		}

		private void Well(MeshGenerationContext context, Rect rect)
		{
			MeshWriteData mesh = context.Allocate((CORE_CELLS + 1) * (CORE_CELLS + 1), CORE_CELLS * CORE_CELLS * 6);
			for (int i = 0; i <= CORE_CELLS; i++)
			{
				for (int j = 0; j <= CORE_CELLS; j++)
				{
					Vector2 ratio = new((float)j / CORE_CELLS, (float)i / CORE_CELLS);
					float distance = Mathf.Clamp01((ratio - new Vector2(0.5f, 0.42f)).magnitude * 1.6f);
					Color color = distance < 0.5f ? Color.Lerp(core, coreEdge, distance * 2f) : Color.Lerp(coreEdge, FLOOR, distance * 2f - 1f);
					Vertex(mesh, new Vector2(rect.xMin + ratio.x * rect.width, rect.yMin + ratio.y * rect.height), color);
				}
			}
			for (int i = 0; i < CORE_CELLS; i++)
			{
				for (int j = 0; j < CORE_CELLS; j++)
				{
					int first = i * (CORE_CELLS + 1) + j;
					int below = first + CORE_CELLS + 1;
					foreach (int index in new[] { first, first + 1, below, below, first + 1, below + 1 })
						mesh.SetNextIndex((ushort)index);
				}
			}
		}

		private static void Square(Painter2D painter, Rect rect, float width, Color color)
		{
			painter.lineWidth = width;
			painter.strokeColor = color;
			painter.BeginPath();
			painter.MoveTo(new Vector2(rect.xMin, rect.yMin));
			painter.LineTo(new Vector2(rect.xMax, rect.yMin));
			painter.LineTo(new Vector2(rect.xMax, rect.yMax));
			painter.LineTo(new Vector2(rect.xMin, rect.yMax));
			painter.ClosePath();
			painter.Stroke();
		}

		private static Vector2 Direction(float degrees)
			=> new(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

		private static void Vertex(MeshWriteData mesh, Vector2 point, Color color)
			=> mesh.SetNextVertex(new Vertex { position = new Vector3(point.x, point.y, UnityEngine.UIElements.Vertex.nearZ), tint = color });
	}
}
