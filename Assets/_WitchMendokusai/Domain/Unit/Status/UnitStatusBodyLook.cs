using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 걸린 상태이상에서 몸에 입힐 물들임과 테두리 색을 정하는 규칙. 2D 몸 그림과 3D 모델이 같은 표를 씀
	/// - 물들임은 표 위 줄 우선 하나 (깜빡임 적용), 테두리는 걸린 것 중 첫 테두리
	/// - activeMask 는 StatusDetonationRules.Bit 로 켠 비트 (UnitStatus.ActiveMask)
	/// </summary>
	public static class UnitStatusBodyLook
	{
		public static void Resolve(IReadOnlyList<UnitStatusStyle> styles, int activeMask, float time, out Color tint, out Color rim)
		{
			tint = Color.clear;
			rim = Color.clear;
			bool hasTint = false;
			bool hasRim = false;
			for (int i = 0; i < styles.Count; i++)
			{
				UnitStatusStyle style = styles[i];
				if ((activeMask & StatusDetonationRules.Bit(style.Type)) == 0)
					continue;
				if (hasTint == false && style.Tint.a > 0f)
				{
					tint = style.Tint;
					if (style.TintPulseRate > 0f)
						tint.a *= 1f - style.TintPulseDepth * (0.5f + 0.5f * Mathf.Sin(time * style.TintPulseRate * Mathf.PI * 2f));
					hasTint = true;
				}
				if (hasRim == false && style.Rim.a > 0f)
				{
					rim = style.Rim;
					hasRim = true;
				}
			}
		}
	}
}
