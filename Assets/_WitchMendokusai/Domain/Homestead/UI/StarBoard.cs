using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 별 잇기 판. 누르는 자리는 보이지 않는 동그라미, 별과 선은 그림 (안내 선은 흐리게, 그은 선은 밝게)
	// 별 자리는 0~1 판 좌표 (왼쪽 아래 0) 라 위아래를 뒤집어 놓음. 색은 USS 사용자 속성
	public sealed class StarBoard : VisualElement
	{
		private const string BLOCK = "wm-hs-star";

		private static readonly CustomStyleProperty<Color> GUIDE_LINE = new("--wm-hs-star-guide");
		private static readonly CustomStyleProperty<Color> DRAWN_LINE = new("--wm-hs-star-line");
		private static readonly CustomStyleProperty<float> GUIDE_WIDTH = new("--wm-hs-star-guide-width");
		private static readonly CustomStyleProperty<float> DRAWN_WIDTH = new("--wm-hs-star-line-width");
		private static readonly CustomStyleProperty<Color> STAR_LIGHT = new("--wm-hs-star-light");
		private static readonly CustomStyleProperty<Color> STAR_PICKED = new("--wm-hs-star-picked");
		private static readonly CustomStyleProperty<float> STAR_SIZE = new("--wm-hs-star-size");
		// 네 갈래 별의 안쪽 꼭짓점 거리 (바깥 대비)
		private const float STAR_WAIST = 0.2f;
		private const int GLOW_STEPS = 4;
		private const float GLOW_ALPHA = 0.07f;

		private readonly List<VisualElement> starViews = new();
		private StarLink link;
		private Color guideColor = new(1f, 1f, 1f, 0.15f);
		private Color drawnColor = Color.white;
		private float guideWidth = 2f;
		private float drawnWidth = 4f;
		private Color lightColor = Color.white;
		private Color pickedColor = Color.yellow;
		private float starSize = 24f;

		public event Action<int> Pressed = delegate { };

		public IReadOnlyList<VisualElement> Stars => starViews;

		public StarBoard()
		{
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(BLOCK + "__board");
			generateVisualContent += DrawLines;
			RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
		}

		public void Show(StarLink shown)
		{
			link = shown;
			foreach (VisualElement view in starViews)
				view.RemoveFromHierarchy();
			starViews.Clear();
			for (int i = 0; i < link.Constellation.Stars.Count; i++)
			{
				float[] star = link.Constellation.Stars[i];
				int index = i;
				VisualElement view = new() { pickingMode = PickingMode.Position, focusable = true };
				view.AddToClassList(BLOCK + "__dot");
				view.AddToClassList(WMWindow.NAV_CLASS);
				view.style.left = Length.Percent(star[0] * 100f);
				view.style.top = Length.Percent((1f - star[1]) * 100f);
				view.RegisterCallback<PointerDownEvent>(evt =>
				{
					Pressed(index);
					evt.StopPropagation();
				});
				view.RegisterCallback<NavigationSubmitEvent>(evt =>
				{
					Pressed(index);
					evt.StopPropagation();
				});
				Add(view);
				starViews.Add(view);
			}
			Refresh();
		}

		/// <summary>오늘 이을 별이 없으면 빈 하늘</summary>
		public void ShowEmpty()
		{
			link = null;
			foreach (VisualElement view in starViews)
				view.RemoveFromHierarchy();
			starViews.Clear();
			RemoveFromClassList(BLOCK + "__board--done");
			MarkDirtyRepaint();
		}

		public void Refresh()
		{
			if (link == null)
				return;
			EnableInClassList(BLOCK + "__board--done", link.IsDone);
			MarkDirtyRepaint();
		}

		private void OnStyle(CustomStyleResolvedEvent evt)
		{
			ICustomStyle custom = evt.customStyle;
			if (custom.TryGetValue(GUIDE_LINE, out Color guide))
				guideColor = guide;
			if (custom.TryGetValue(DRAWN_LINE, out Color drawn))
				drawnColor = drawn;
			if (custom.TryGetValue(GUIDE_WIDTH, out float guideSize))
				guideWidth = guideSize;
			if (custom.TryGetValue(DRAWN_WIDTH, out float drawnSize))
				drawnWidth = drawnSize;
			if (custom.TryGetValue(STAR_LIGHT, out Color light))
				lightColor = light;
			if (custom.TryGetValue(STAR_PICKED, out Color picked))
				pickedColor = picked;
			if (custom.TryGetValue(STAR_SIZE, out float size))
				starSize = size;
			MarkDirtyRepaint();
		}

		private Vector2 PointOf(int star)
		{
			float[] position = link.Constellation.Stars[star];
			Rect rect = contentRect;
			return new Vector2(rect.xMin + position[0] * rect.width, rect.yMin + (1f - position[1]) * rect.height);
		}

		private void DrawLines(MeshGenerationContext context)
		{
			if (link == null)
				return;
			Painter2D painter = context.painter2D;
			painter.lineCap = LineCap.Round;
			for (int i = 0; i < link.Constellation.Lines.Count; i++)
			{
				int[] line = link.Constellation.Lines[i];
				bool drawn = link.IsDrawn(i);
				painter.strokeColor = drawn ? drawnColor : guideColor;
				painter.lineWidth = drawn ? drawnWidth : guideWidth;
				painter.BeginPath();
				painter.MoveTo(PointOf(line[0]));
				painter.LineTo(PointOf(line[1]));
				painter.Stroke();
			}
			for (int i = 0; i < link.Constellation.Stars.Count; i++)
				DrawStar(painter, PointOf(i), i == link.Selected);
		}

		// 번진 빛 위에 네 갈래 별. 고른 별은 크고 금색
		private void DrawStar(Painter2D painter, Vector2 center, bool isPicked)
		{
			Color color = isPicked ? pickedColor : lightColor;
			float size = isPicked ? starSize * 1.4f : starSize;
			painter.fillColor = new Color(color.r, color.g, color.b, GLOW_ALPHA);
			for (int i = 1; i <= GLOW_STEPS; i++)
			{
				painter.BeginPath();
				painter.Arc(center, size * 1.1f * i / GLOW_STEPS, 0f, 360f);
				painter.Fill();
			}

			painter.fillColor = color;
			painter.BeginPath();
			for (int i = 0; i < 8; i++)
			{
				float angle = i * Mathf.PI / 4f;
				float reach = i % 2 == 0 ? size : size * STAR_WAIST;
				Vector2 point = center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * reach;
				if (i == 0)
					painter.MoveTo(point);
				else
					painter.LineTo(point);
			}
			painter.ClosePath();
			painter.Fill();
		}
	}
}
