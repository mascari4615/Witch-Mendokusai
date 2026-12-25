using UnityEngine;

namespace WitchMendokusai
{
	// 바닥 표시 하나를 감싸는 투영 상자의 높이. 값은 재질 (WM/GroundBlob) 이 정본
	public readonly struct GroundBlobBox
	{
		private static readonly int FADE_HEIGHT_ID = Shader.PropertyToID("_FadeHeight");
		private static readonly int CONTACT_HEIGHT_ID = Shader.PropertyToID("_ContactHeight");
		private static readonly int SLOPE_ID = Shader.PropertyToID("_Slope");
		private static readonly int SLOPE_MAX_ID = Shader.PropertyToID("_SlopeMax");
		private static readonly int TOP_SOFTNESS_ID = Shader.PropertyToID("_TopSoftness");
		// GroundProjection.hlsl 이 상자 위아래 6분의 1 씩을 흐림. 쓰는 높이는 가운데 3분의 2
		private const float USABLE_SHARE = 2f / 3f;

		private readonly float up;
		private readonly float down;
		private readonly float slope;
		private readonly float slopeMax;

		public GroundBlobBox(Material material)
		{
			float contact = material.GetFloat(CONTACT_HEIGHT_ID);
			up = contact + material.GetFloat(TOP_SOFTNESS_ID);
			down = contact + material.GetFloat(FADE_HEIGHT_ID);
			slope = material.GetFloat(SLOPE_ID);
			slopeMax = material.GetFloat(SLOPE_MAX_ID);
		}

		// 상자의 세로 길이와, 발 높이에서 상자 중심까지 내려가는 거리 (m)
		public (float Height, float Drop) Fit(float radius)
		{
			float reach = Mathf.Min(radius * slope, slopeMax);
			return ((up + down + reach * 2f) / USABLE_SHARE, (down - up) * 0.5f);
		}
	}
}
