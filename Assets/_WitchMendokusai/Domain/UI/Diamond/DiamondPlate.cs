using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// WM 의 대표 모양인 마름모 판. 칸의 비율이 모양을 정함: 정사각은 마름모, 옆으로 길면 양 끝이 뾰족한 띠, 위로 길면 육각
	// 빗변은 늘 45도. 겉에서부터 어두운 윤곽, 빛을 받은 쪽이 밝은 테, 가운데를 꼭지로 깎은 면 (마름모는 네 면, 띠는 위아래 두 면). 값은 전부 USS (--wm-diamond-*)
	public class DiamondPlate : VisualElement
	{
		private const float TIP_INSET = 1.41421356f;
		private static readonly Vector2 LIGHT = new(-0.5f, -0.8660254f);

		private static readonly CustomStyleProperty<Color> FillProperty = new("--wm-diamond-fill");
		private static readonly CustomStyleProperty<Color> FillShadeProperty = new("--wm-diamond-fill-shade");
		private static readonly CustomStyleProperty<Color> RimProperty = new("--wm-diamond-rim");
		private static readonly CustomStyleProperty<Color> RimShadeProperty = new("--wm-diamond-rim-shade");
		private static readonly CustomStyleProperty<Color> OutlineProperty = new("--wm-diamond-outline");
		private static readonly CustomStyleProperty<Color> TickProperty = new("--wm-diamond-tick");
		private static readonly CustomStyleProperty<Color> CutLineProperty = new("--wm-diamond-cut-line");
		private static readonly CustomStyleProperty<float> RimWidthProperty = new("--wm-diamond-rim-width");
		private static readonly CustomStyleProperty<float> OutlineWidthProperty = new("--wm-diamond-outline-width");
		private static readonly CustomStyleProperty<float> LineWidthProperty = new("--wm-diamond-line-width");
		private static readonly CustomStyleProperty<float> TickRatioProperty = new("--wm-diamond-tick-ratio");

		// 왼쪽이 다른 판 밑으로 들어가는 띠
		private readonly bool isLeftFlat;
		// 부모 모양을 자기 높이만큼만 칠함. 위에서 덮이는 대기 표시
		private readonly bool isCover;

		private Color fill;
		private Color fillShade;
		private Color rim;
		private Color rimShade;
		private Color outline;
		private Color tick;
		private Color cutLine;
		private float rimWidth;
		private float outlineWidth;
		private float lineWidth;
		private float tickRatio;

		public DiamondPlate(bool isLeftFlat = false, bool isCover = false)
		{
			this.isLeftFlat = isLeftFlat;
			this.isCover = isCover;
			pickingMode = PickingMode.Ignore;
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
		}

		// 안 적힌 값은 투명과 0. 판마다 필요한 겹만 적음
		private void OnCustomStyleResolved(CustomStyleResolvedEvent styleEvent)
		{
			ICustomStyle custom = styleEvent.customStyle;
			fill = custom.TryGetValue(FillProperty, out Color color) ? color : Color.clear;
			fillShade = custom.TryGetValue(FillShadeProperty, out color) ? color : fill;
			rim = custom.TryGetValue(RimProperty, out color) ? color : Color.clear;
			rimShade = custom.TryGetValue(RimShadeProperty, out color) ? color : rim;
			outline = custom.TryGetValue(OutlineProperty, out color) ? color : Color.clear;
			tick = custom.TryGetValue(TickProperty, out color) ? color : Color.clear;
			cutLine = custom.TryGetValue(CutLineProperty, out color) ? color : Color.clear;
			rimWidth = custom.TryGetValue(RimWidthProperty, out float number) ? number : 0f;
			outlineWidth = custom.TryGetValue(OutlineWidthProperty, out number) ? number : 0f;
			lineWidth = custom.TryGetValue(LineWidthProperty, out number) ? number : 0f;
			tickRatio = custom.TryGetValue(TickRatioProperty, out number) ? number : 0f;
			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			Vector2 size = isCover && parent != null ? parent.layout.size : layout.size;
			if (size.x <= 0f || size.y <= 0f || layout.height <= 0f)
				return;

			Painter2D painter = context.painter2D;
			if (isCover)
			{
				List<Vector2> covered = ClipBelow(Points(size, 0f, isLeftFlat), layout.height);
				FillPolygon(painter, covered, fill);
				DrawCutLine(painter, covered, size.y);
				return;
			}

			List<Vector2> outer = Points(size, outlineWidth, isLeftFlat);
			List<Vector2> inner = Points(size, outlineWidth + rimWidth, isLeftFlat);
			// 속이 빈 테도 있어서 윤곽은 채우지 않고 두 모양 사이만
			DrawBand(painter, Points(size, 0f, isLeftFlat), outer, outline, outline);
			if (Mathf.Abs(size.x - size.y) < 0.5f)
			{
				DrawFacets(painter, inner, size * 0.5f);
			}
			else
			{
				FillPolygon(painter, inner, fillShade);
				// 같은 색을 겹쳐 칠하면 반투명 판의 윗부분만 진해짐
				if (fill != fillShade)
					FillPolygon(painter, ClipBelow(inner, size.y * 0.5f), fill);
			}
			DrawTick(painter, size);
			DrawBand(painter, outer, inner, rim, rimShade);
		}

		// 가운데에서 변마다 한 면. 밝기는 테와 같은 빛
		private void DrawFacets(Painter2D painter, List<Vector2> points, Vector2 center)
		{
			// 면 사이로 뒤가 비치지 않게 먼저 한 번 채움
			FillPolygon(painter, points, fillShade);
			for (int i = 0; i < points.Count; i++)
			{
				Vector2 next = points[(i + 1) % points.Count];
				Vector2 along = next - points[i];
				if (along.sqrMagnitude < 0.01f)
					continue;
				FillPolygon(painter, new List<Vector2> { points[i], next, center }, Shade(along, fill, fillShade));
			}
		}

		private static Color Shade(Vector2 along, Color light, Color shade)
		{
			Vector2 normal = new Vector2(along.y, -along.x).normalized;
			return Color.Lerp(shade, light, Vector2.Dot(normal, LIGHT) * 0.5f + 0.5f);
		}

		// 겉 모양과 속 모양 사이를 변마다 칠함. 왼쪽 위에서 빛을 받아 변의 방향이 밝기를 정함
		private static void DrawBand(Painter2D painter, List<Vector2> outer, List<Vector2> inner, Color light, Color shade)
		{
			if (light.a <= 0f)
				return;
			for (int i = 0; i < outer.Count; i++)
			{
				int next = (i + 1) % outer.Count;
				Vector2 along = outer[next] - outer[i];
				if (along.sqrMagnitude < 0.01f)
					continue;
				FillPolygon(painter, new List<Vector2> { outer[i], outer[next], inner[next], inner[i] }, Shade(along, light, shade));
			}
		}

		// 띠의 한 지점을 알리는 꺾인 눈금. 채움이 그 비율일 때의 끝과 겹침
		private void DrawTick(Painter2D painter, Vector2 size)
		{
			if (tick.a <= 0f || tickRatio <= 0f)
				return;
			float half = size.y * 0.5f;
			float tip = size.x * tickRatio;
			painter.strokeColor = tick;
			painter.lineWidth = lineWidth;
			painter.BeginPath();
			painter.MoveTo(new Vector2(tip - half, 0f));
			painter.LineTo(new Vector2(tip, half));
			painter.LineTo(new Vector2(tip - half, size.y));
			painter.Stroke();
		}

		private void DrawCutLine(Painter2D painter, List<Vector2> covered, float fullHeight)
		{
			if (cutLine.a <= 0f || layout.height >= fullHeight)
				return;
			float left = float.PositiveInfinity;
			float right = float.NegativeInfinity;
			foreach (Vector2 point in covered)
			{
				if (point.y < layout.height - 0.01f)
					continue;
				left = Mathf.Min(left, point.x);
				right = Mathf.Max(right, point.x);
			}
			if (right <= left)
				return;
			painter.strokeColor = cutLine;
			painter.lineWidth = lineWidth;
			painter.BeginPath();
			painter.MoveTo(new Vector2(left, layout.height));
			painter.LineTo(new Vector2(right, layout.height));
			painter.Stroke();
		}

		// 시계 방향 꼭지들. inset 은 변에서 수직으로 들어간 거리. 45도 변이 만나는 꼭지는 그 1.414 배
		public static List<Vector2> Points(Vector2 size, float inset, bool isLeftFlat)
		{
			bool isSquare = Mathf.Abs(size.x - size.y) < 0.5f;
			bool isTall = isSquare == false && size.y > size.x;
			float tipInset = inset * TIP_INSET;
			float left = isTall || isLeftFlat ? inset : tipInset;
			float right = Mathf.Max(left, size.x - (isTall ? inset : tipInset));
			float top = isTall || isSquare ? tipInset : inset;
			float bottom = Mathf.Max(top, size.y - top);
			float middleX = (left + right) * 0.5f;
			float middleY = (top + bottom) * 0.5f;

			if (isTall)
			{
				float half = (right - left) * 0.5f;
				return new List<Vector2> { new(middleX, top), new(right, top + half), new(right, bottom - half),
					new(middleX, bottom), new(left, bottom - half), new(left, top + half) };
			}

			float depth = Mathf.Min((bottom - top) * 0.5f, isLeftFlat ? right - left : (right - left) * 0.5f);
			return isLeftFlat
				? new List<Vector2> { new(left, top), new(right - depth, top), new(right, middleY), new(right - depth, bottom), new(left, bottom) }
				: new List<Vector2> { new(left + depth, top), new(right - depth, top), new(right, middleY),
					new(right - depth, bottom), new(left + depth, bottom), new(left, middleY) };
		}

		// 볼록한 모양에서 y 가 height 이하인 쪽만
		public static List<Vector2> ClipBelow(List<Vector2> points, float height)
		{
			List<Vector2> result = new();
			for (int i = 0; i < points.Count; i++)
			{
				Vector2 current = points[i];
				Vector2 next = points[(i + 1) % points.Count];
				if (current.y <= height)
					result.Add(current);
				if ((current.y < height && next.y > height) || (current.y > height && next.y < height))
					result.Add(Vector2.Lerp(current, next, (height - current.y) / (next.y - current.y)));
			}
			return result;
		}

		private static void FillPolygon(Painter2D painter, List<Vector2> points, Color color)
		{
			if (color.a <= 0f || points.Count < 3)
				return;
			painter.fillColor = color;
			painter.BeginPath();
			painter.MoveTo(points[0]);
			for (int i = 1; i < points.Count; i++)
				painter.LineTo(points[i]);
			painter.ClosePath();
			painter.Fill();
		}
	}
}
