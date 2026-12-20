using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace WitchMendokusai
{
	// 마름모 둘레를 따라 차는 게이지. 아래 꼭지에서 시작해 시계 방향. 색과 굵기, 움직이는 시간은 USS (--wm-diamond-gauge-*)
	public class DiamondGauge : VisualElement
	{
		private const float TIP_INSET = 1.41421356f;

		private static readonly CustomStyleProperty<Color> TrackProperty = new("--wm-diamond-gauge-track");
		private static readonly CustomStyleProperty<Color> FillProperty = new("--wm-diamond-gauge-fill");
		private static readonly CustomStyleProperty<float> WidthProperty = new("--wm-diamond-gauge-width");
		private static readonly CustomStyleProperty<int> MillisecondsProperty = new("--wm-diamond-gauge-milliseconds");

		private Color track;
		private Color fill;
		private float lineWidth;
		private int milliseconds;
		private float shownRatio;
		private ValueAnimation<float> animation;

		public float Ratio { get; private set; }

		public DiamondGauge()
		{
			pickingMode = PickingMode.Ignore;
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(styleEvent =>
			{
				track = styleEvent.customStyle.TryGetValue(TrackProperty, out Color color) ? color : Color.clear;
				fill = styleEvent.customStyle.TryGetValue(FillProperty, out color) ? color : Color.clear;
				lineWidth = styleEvent.customStyle.TryGetValue(WidthProperty, out float width) ? width : 0f;
				milliseconds = styleEvent.customStyle.TryGetValue(MillisecondsProperty, out int time) ? time : 0;
				MarkDirtyRepaint();
			});
		}

		// isInstant 는 레벨이 올라 처음으로 돌아갈 때처럼 거꾸로 흐르면 안 되는 경우
		public void SetRatio(float ratio, bool isInstant)
		{
			if (Mathf.Approximately(ratio, Ratio) && isInstant == false)
				return;
			Ratio = ratio;
			if (animation != null && animation.isRunning)
				animation.Stop();
			animation = null;
			if (isInstant || panel == null || milliseconds <= 0)
			{
				Apply(ratio);
				return;
			}
			// KeepAlive 가 없으면 끝난 뒤 재사용되어 위의 Stop 이 남의 움직임을 멈춤
			animation = experimental.animation.Start(shownRatio, ratio, milliseconds, (_, value) => Apply(value)).KeepAlive();
		}

		private void Apply(float ratio)
		{
			shownRatio = ratio;
			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			if (lineWidth <= 0f || layout.width <= 0f)
				return;
			float inset = lineWidth * 0.5f * TIP_INSET;
			Vector2 center = layout.size * 0.5f;
			Vector2[] corners = { new(center.x, layout.height - inset), new(inset, center.y), new(center.x, inset), new(layout.width - inset, center.y) };

			Painter2D painter = context.painter2D;
			painter.lineWidth = lineWidth;
			painter.lineJoin = LineJoin.Miter;
			painter.lineCap = LineCap.Butt;
			painter.strokeColor = track;
			painter.BeginPath();
			painter.MoveTo(corners[0]);
			for (int i = 1; i < corners.Length; i++)
				painter.LineTo(corners[i]);
			painter.ClosePath();
			painter.Stroke();

			if (shownRatio <= 0f)
				return;
			painter.strokeColor = fill;
			painter.BeginPath();
			painter.MoveTo(corners[0]);
			float sides = Mathf.Clamp01(shownRatio) * corners.Length;
			for (int i = 0; i < corners.Length && sides > i; i++)
				painter.LineTo(Vector2.Lerp(corners[i], corners[(i + 1) % corners.Length], Mathf.Min(1f, sides - i)));
			painter.Stroke();
		}
	}
}
