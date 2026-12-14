using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// USS 에 그라데이션이 없어 정점 색으로 칠하는 카드 바탕. 색은 USS 사용자 속성
	public class CardTooltipBackdrop : VisualElement
	{
		private static readonly CustomStyleProperty<Color> TopColor = new("--wm-cardtip-glow");
		private static readonly CustomStyleProperty<Color> MiddleColor = new("--wm-cardtip-base");
		private static readonly CustomStyleProperty<Color> BottomColor = new("--wm-cardtip-floor");

		private Color top;
		private Color middle;
		private Color bottom;

		public CardTooltipBackdrop()
		{
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				evt.customStyle.TryGetValue(TopColor, out top);
				evt.customStyle.TryGetValue(MiddleColor, out middle);
				evt.customStyle.TryGetValue(BottomColor, out bottom);
				MarkDirtyRepaint();
			});
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect rect = contentRect;
			if (rect.width <= 0f || rect.height <= 0f)
				return;

			MeshWriteData mesh = context.Allocate(6, 12);
			float half = rect.y + rect.height * 0.5f;
			Vertex(mesh, rect.xMin, rect.yMin, top);
			Vertex(mesh, rect.xMax, rect.yMin, top);
			Vertex(mesh, rect.xMin, half, middle);
			Vertex(mesh, rect.xMax, half, middle);
			Vertex(mesh, rect.xMin, rect.yMax, bottom);
			Vertex(mesh, rect.xMax, rect.yMax, bottom);
			foreach (ushort index in new ushort[] { 0, 1, 2, 2, 1, 3, 2, 3, 4, 4, 3, 5 })
				mesh.SetNextIndex(index);
		}

		private static void Vertex(MeshWriteData mesh, float x, float y, Color color)
			=> mesh.SetNextVertex(new UnityEngine.UIElements.Vertex { position = new Vector3(x, y, UnityEngine.UIElements.Vertex.nearZ), tint = color });
	}
}
