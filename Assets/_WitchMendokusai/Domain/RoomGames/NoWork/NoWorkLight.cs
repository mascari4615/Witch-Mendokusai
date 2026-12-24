using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>방의 밝기. 빛이 모형에 구워져 있어 스탠드, 커튼, 폭주는 통째로 곱하는 색으로 흉내. 스스로 빛나는 마디는 제외</summary>
	public sealed class NoWorkLight
	{
		private const float FEVER_MIX = 0.3f;
		private const float FEVER_STEP = 0.06f;
		private const float SMALLEST_CHANGE = 0.004f;
		private const float CURTAIN_SHADE = 0.12f;

		private static readonly string[] GLOWING = { "view", "gpuled", "screen", "shade", "fan", "fire", "star", "sign", "led", "siren", "light", "out" };

		private readonly List<Renderer> renderers = new();
		private Color applied = Color.white;
		private float wait;

		public void Add(Transform root)
		{
			foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
			{
				if (IsGlowing(renderer.transform.parent.name))
					continue;
				renderers.Add(renderer);
				RoomModel.Tint(renderer, applied);
			}
		}

		/// <summary>lamp 와 curtain 은 켜지고 걷힌 정도 (0~1). dark 는 스탠드를 껐을 때 남는 밝기</summary>
		public void Tick(float seconds, float clock, float lamp, float curtain, float dark, bool isFever, bool isSuperFever)
		{
			wait -= seconds;
			float brightness = Mathf.Lerp(dark, 1f, lamp) * (1f - ((1f - curtain) * CURTAIN_SHADE));
			Color color = Color.white;
			if (isFever)
				color = Color.Lerp(color, Color.HSVToRGB(Mathf.Repeat(clock * (isSuperFever ? 0.8f : 0.45f), 1f), 0.6f, 1f), FEVER_MIX);
			color = new Color(color.r * brightness, color.g * brightness, color.b * brightness);
			float change = Mathf.Max(Mathf.Abs(color.r - applied.r), Mathf.Abs(color.g - applied.g), Mathf.Abs(color.b - applied.b));
			if (change < SMALLEST_CHANGE || wait > 0f)
				return;
			wait = isFever ? FEVER_STEP : 0f;
			applied = color;
			// 버린 집과 물건의 것은 여기서 빠짐
			renderers.RemoveAll(renderer => renderer == null);
			foreach (Renderer renderer in renderers)
				RoomModel.Tint(renderer, applied);
		}

		private static bool IsGlowing(string node)
		{
			foreach (string prefix in GLOWING)
			{
				if (node.StartsWith(prefix, System.StringComparison.Ordinal))
					return true;
			}
			return false;
		}
	}
}
