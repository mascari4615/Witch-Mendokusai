using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 장비 그림의 금속 액자. 빛 받는 위 왼쪽에서 어두운 아래 오른쪽으로 깎인 면을 정점 색으로 칠함
	public class CardTooltipFrame : VisualElement
	{
		private static readonly CustomStyleProperty<Color> LightColor = new("--wm-frame-light");
		private static readonly CustomStyleProperty<Color> MiddleColor = new("--wm-frame-mid");
		private static readonly CustomStyleProperty<Color> DarkColor = new("--wm-frame-dark");
		private static readonly CustomStyleProperty<Color> WellColor = new("--wm-frame-well");

		// 액자 변 길이에 대한 비율
		private const float RIM = 0.075f;
		private const float GROOVE = 0.025f;

		private Color light;
		private Color middle;
		private Color dark;
		private Color well;

		public CardTooltipFrame()
		{
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				evt.customStyle.TryGetValue(LightColor, out light);
				evt.customStyle.TryGetValue(MiddleColor, out middle);
				evt.customStyle.TryGetValue(DarkColor, out dark);
				evt.customStyle.TryGetValue(WellColor, out well);
				MarkDirtyRepaint();
			});
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect rect = contentRect;
			if (rect.width <= 0f || rect.height <= 0f)
				return;

			float rim = rect.width * RIM;
			float groove = rect.width * GROOVE;
			Rect bevel = Shrink(rect, rim * 0.5f);
			Rect inner = Shrink(rect, rim);
			Rect face = Shrink(inner, groove);

			// 바깥 면: 위 왼쪽이 밝음. 안쪽 면: 반대로 밝아 볼록하게 보임
			Ring(context, rect, bevel, light, middle, dark, middle);
			Ring(context, bevel, inner, dark, middle, light, middle);
			Ring(context, inner, face, Color.black, Color.black, Color.black, Color.black);
			Quad(context, face, Color.Lerp(well, Color.black, 0.2f), Color.Lerp(well, Color.black, 0.55f),
				Color.Lerp(well, Color.black, 0.85f), Color.Lerp(well, Color.black, 0.55f));
		}

		private static Rect Shrink(Rect rect, float amount)
			=> new(rect.x + amount, rect.y + amount, rect.width - amount * 2f, rect.height - amount * 2f);

		// 색 순서는 위 왼쪽, 위 오른쪽, 아래 오른쪽, 아래 왼쪽
		private static void Ring(MeshGenerationContext context, Rect outer, Rect inner, Color topLeft, Color topRight, Color bottomRight, Color bottomLeft)
		{
			MeshWriteData mesh = context.Allocate(8, 24);
			Corners(mesh, outer, topLeft, topRight, bottomRight, bottomLeft);
			Corners(mesh, inner, topLeft, topRight, bottomRight, bottomLeft);
			for (ushort i = 0; i < 4; i++)
			{
				ushort next = (ushort)((i + 1) % 4);
				Triangle(mesh, i, next, (ushort)(i + 4));
				Triangle(mesh, next, (ushort)(next + 4), (ushort)(i + 4));
			}
		}

		private static void Quad(MeshGenerationContext context, Rect rect, Color topLeft, Color topRight, Color bottomRight, Color bottomLeft)
		{
			MeshWriteData mesh = context.Allocate(4, 6);
			Corners(mesh, rect, topLeft, topRight, bottomRight, bottomLeft);
			Triangle(mesh, 0, 1, 2);
			Triangle(mesh, 0, 2, 3);
		}

		private static void Corners(MeshWriteData mesh, Rect rect, Color topLeft, Color topRight, Color bottomRight, Color bottomLeft)
		{
			Point(mesh, rect.xMin, rect.yMin, topLeft);
			Point(mesh, rect.xMax, rect.yMin, topRight);
			Point(mesh, rect.xMax, rect.yMax, bottomRight);
			Point(mesh, rect.xMin, rect.yMax, bottomLeft);
		}

		private static void Point(MeshWriteData mesh, float x, float y, Color color)
			=> mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = color });

		private static void Triangle(MeshWriteData mesh, ushort first, ushort second, ushort third)
		{
			mesh.SetNextIndex(first);
			mesh.SetNextIndex(second);
			mesh.SetNextIndex(third);
		}
	}
}
