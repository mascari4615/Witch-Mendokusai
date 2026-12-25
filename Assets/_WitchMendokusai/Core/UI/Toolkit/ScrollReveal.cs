using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 칸이 다 보이는 데까지만 스크롤. ScrollView.ScrollTo 는 부모의 배율 (화면에 맞춰 줄인 무대) 을 빼먹어 칸이 덜 들어옴
	/// </summary>
	public static class ScrollReveal
	{
		public static void Reveal(this ScrollView scroll, VisualElement target)
		{
			Rect view = scroll.contentViewport.contentRect;
			Rect bound = scroll.contentViewport.WorldToLocal(target.worldBound);
			// 아직 자리가 안 잡힌 칸
			if (float.IsNaN(view.width) || float.IsNaN(bound.width) || float.IsNaN(bound.x))
				return;

			Vector2 offset = scroll.scrollOffset;
			if (scroll.mode != ScrollViewMode.Vertical)
				offset.x += Overflow(bound.xMin, bound.xMax, view.width);
			if (scroll.mode != ScrollViewMode.Horizontal)
				offset.y += Overflow(bound.yMin, bound.yMax, view.height);
			scroll.scrollOffset = offset;
		}

		private static float Overflow(float start, float end, float length)
		{
			if (start < 0f)
				return start;
			// 보이는 폭보다 큰 칸은 앞쪽을 맞춤
			return end > length ? Mathf.Min(end - length, start) : 0f;
		}
	}
}
