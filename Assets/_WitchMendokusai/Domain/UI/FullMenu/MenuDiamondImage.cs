using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 그림을 마름모로 잘라 그리는 요소. UI Toolkit 은 마름모 자르기가 없어 꼭짓점 넷짜리 메시로
	/// 그림은 가운데를 정사각형으로 잘라 씀 (긴 쪽이 잘림)
	/// </summary>
	public sealed class MenuDiamondImage : VisualElement
	{
		private static readonly Vector2[] CORNERS = { new(0.5f, 0f), new(1f, 0.5f), new(0.5f, 1f), new(0f, 0.5f) };
		private static readonly ushort[] TRIANGLES = { 0, 1, 2, 0, 2, 3 };

		private Sprite sprite;

		public Sprite Sprite
		{
			set
			{
				sprite = value;
				MarkDirtyRepaint();
			}
		}

		public MenuDiamondImage()
		{
			pickingMode = PickingMode.Ignore;
			generateVisualContent += Draw;
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect area = contentRect;
			if (sprite == null || area.width <= 0f || area.height <= 0f)
				return;

			Texture2D texture = sprite.texture;
			Rect source = sprite.textureRect;
			float side = Mathf.Min(source.width, source.height);
			Rect crop = new(source.center.x - side * 0.5f, source.center.y - side * 0.5f, side, side);

			MeshWriteData mesh = context.Allocate(CORNERS.Length, TRIANGLES.Length, texture);
			foreach (Vector2 corner in CORNERS)
			{
				// 텍스처 좌표는 아래에서 위, 화면 좌표는 위에서 아래
				Vector2 uv = new((crop.x + crop.width * corner.x) / texture.width, (crop.y + crop.height * (1f - corner.y)) / texture.height);
				mesh.SetNextVertex(new Vertex
				{
					position = new Vector3(area.x + area.width * corner.x, area.y + area.height * corner.y, Vertex.nearZ),
					tint = Color.white,
					uv = uv,
				});
			}
			mesh.SetAllIndices(TRIANGLES);
		}
	}
}
