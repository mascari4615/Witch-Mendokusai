using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 플레이어 3D 몸 색 합성의 순수 계산. 렌더러 없이 값만 다뤄 시험할 수 있게 PlayerBodyColors 에서 뗌
	/// 층 순서: 재질 색 x 인형 색 x 옷 색, 상태이상 물들임, (테두리 속성이 없는 재질만) 테두리 색 섞기, 피격 번쩍임 곱
	/// </summary>
	public static class PlayerBodyColorMath
	{
		public const string BASE_COLOR_NAME = "_BaseColor";
		public const string COLOR_NAME = "_Color";

		/// <summary> 재질이 가진 색 속성 이름. 기본색 우선, 둘 다 없으면 null (색을 못 입히는 재질) </summary>
		public static string ColorProperty(bool hasBaseColor, bool hasColor) => hasBaseColor ? BASE_COLOR_NAME : hasColor ? COLOR_NAME : null;

		/// <summary>
		/// 속성 블록에 쓸 몸 색.
		/// statusTint 의 알파는 섞는 세기 (2D 몸 그림의 _StatusTint 와 같은 뜻), rim 의 알파는 테두리 세기.
		/// hasOutline 이 거짓이면 테두리를 그릴 수 없어 rimFallbackBlend 만큼 몸 색을 테두리 색 쪽으로 섞음
		/// </summary>
		public static Color Compose(Color rest, Color form, Color outfit, Color statusTint, Color rim, bool hasOutline, float rimFallbackBlend, Color flashColor, float flashWeight)
		{
			Color color = rest * form * outfit;
			if (statusTint.a > 0f)
				color = MixRgb(color, statusTint, statusTint.a);
			if (hasOutline == false && rim.a > 0f)
				color = MixRgb(color, rim, rim.a * rimFallbackBlend);
			if (flashWeight > 0f)
			{
				Color multiplier = Color.Lerp(Color.white, flashColor, flashWeight);
				color.r *= multiplier.r;
				color.g *= multiplier.g;
				color.b *= multiplier.b;
			}
			return color;
		}

		/// <summary> 테두리 두께. 상태이상 테두리가 있으면 재질 값과 설정 값 중 두꺼운 쪽 </summary>
		public static float OutlineWidth(float restWidth, Color rim, float rimWidth) => rim.a > 0f ? Mathf.Max(restWidth, rimWidth) : restWidth;

		/// <summary> 테두리 색. 테두리 면은 (몸 색 x 이 색) 으로 칠해져서 밝기 배율로 몸 색보다 도드라지게 함 </summary>
		public static Color OutlineTint(Color restTint, Color rim, float rimBrightness)
		{
			if (rim.a <= 0f)
				return restTint;
			return new Color(rim.r * rimBrightness, rim.g * rimBrightness, rim.b * rimBrightness, restTint.a);
		}

		private static Color MixRgb(Color color, Color target, float amount)
		{
			amount = Mathf.Clamp01(amount);
			return new Color(
				Mathf.Lerp(color.r, target.r, amount),
				Mathf.Lerp(color.g, target.g, amount),
				Mathf.Lerp(color.b, target.b, amount),
				color.a);
		}
	}
}
