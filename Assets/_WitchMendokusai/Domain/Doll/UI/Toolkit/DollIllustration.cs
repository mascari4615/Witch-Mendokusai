using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 왼쪽과 아래 가장자리가 흐려지는 큰 그림. UI Toolkit 에 그라데이션 가림이 없어 꼭짓점 투명도로.
	/// 흐려지는 자리는 USS (--wm-fade-left, --wm-fade-bottom-start, --wm-fade-bottom-end), 그림 크기에 대한 비율
	/// </summary>
	public sealed class DollIllustration : VisualElement
	{
		private static readonly CustomStyleProperty<float> FADE_LEFT = new("--wm-fade-left");
		private static readonly CustomStyleProperty<float> FADE_BOTTOM_START = new("--wm-fade-bottom-start");
		private static readonly CustomStyleProperty<float> FADE_BOTTOM_END = new("--wm-fade-bottom-end");
		private const int INDICES_PER_QUAD = 6;

		private Sprite sprite;
		// 가로, 세로 자리와 그 자리의 불투명도
		private readonly Vector2[] columns = { new(0f, 0f), new(0f, 1f), new(1f, 1f) };
		private readonly Vector2[] rows = { new(0f, 1f), new(1f, 1f), new(1f, 0f) };

		public Sprite Sprite
		{
			set
			{
				sprite = value;
				MarkDirtyRepaint();
			}
		}

		public DollIllustration()
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList("wm-menu-doll__illustration");
			RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
			generateVisualContent += Draw;
		}

		private void OnStyleResolved(CustomStyleResolvedEvent evt)
		{
			if (evt.customStyle.TryGetValue(FADE_LEFT, out float left))
				columns[1].x = left;
			if (evt.customStyle.TryGetValue(FADE_BOTTOM_START, out float bottomStart))
				rows[1].x = bottomStart;
			if (evt.customStyle.TryGetValue(FADE_BOTTOM_END, out float bottomEnd))
				rows[2].x = bottomEnd;
			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect area = contentRect;
			if (sprite == null || area.width <= 0f || area.height <= 0f)
				return;

			Texture2D texture = sprite.texture;
			Rect source = sprite.textureRect;
			int quadCount = (columns.Length - 1) * (rows.Length - 1);
			MeshWriteData mesh = context.Allocate(columns.Length * rows.Length, quadCount * INDICES_PER_QUAD, texture);
			foreach (Vector2 row in rows)
			{
				foreach (Vector2 column in columns)
				{
					mesh.SetNextVertex(new Vertex
					{
						position = new Vector3(area.x + area.width * column.x, area.y + area.height * row.x, Vertex.nearZ),
						tint = new Color(1f, 1f, 1f, column.y * row.y),
						// 텍스처 좌표는 아래에서 위, 화면 좌표는 위에서 아래
						uv = new Vector2((source.x + source.width * column.x) / texture.width, (source.y + source.height * (1f - row.x)) / texture.height),
					});
				}
			}
			for (int row = 0; row < rows.Length - 1; row++)
			{
				for (int column = 0; column < columns.Length - 1; column++)
				{
					int corner = row * columns.Length + column;
					int below = corner + columns.Length;
					mesh.SetNextIndex((ushort)corner);
					mesh.SetNextIndex((ushort)(corner + 1));
					mesh.SetNextIndex((ushort)(below + 1));
					mesh.SetNextIndex((ushort)corner);
					mesh.SetNextIndex((ushort)(below + 1));
					mesh.SetNextIndex((ushort)below);
				}
			}
		}
	}
}
