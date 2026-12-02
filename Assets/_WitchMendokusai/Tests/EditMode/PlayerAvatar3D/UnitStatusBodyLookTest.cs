using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 상태이상 몸 물들임과 테두리 표. 2D 몸 그림과 3D 모델이 같은 표 (UnitStatusBodyLook) 를 씀
	public class UnitStatusBodyLookTest
	{
		private static UnitStatusStyle Style(UnitStatusType type, Color tint, Color rim, float pulseRate = 0f, float pulseDepth = 0f)
			=> new() { Type = type, Tint = tint, Rim = rim, TintPulseRate = pulseRate, TintPulseDepth = pulseDepth };

		private static int Mask(params UnitStatusType[] types)
		{
			int mask = 0;
			foreach (UnitStatusType type in types)
				mask |= StatusDetonationRules.Bit(type);
			return mask;
		}

		[Test]
		public void Nothing_active_gives_clear_colors()
		{
			List<UnitStatusStyle> styles = new() { Style(UnitStatusType.Burn, new Color(1f, 0.4f, 0.1f, 0.5f), Color.clear) };
			UnitStatusBodyLook.Resolve(styles, 0, 0f, out Color tint, out Color rim);
			Assert.AreEqual(Color.clear, tint);
			Assert.AreEqual(Color.clear, rim);
		}

		[Test]
		public void First_active_row_wins_tint_and_first_rim_wins_rim()
		{
			Color burnTint = new(1f, 0.4f, 0.1f, 0.5f);
			Color freezeRim = new(0.9f, 0.98f, 1f, 1f);
			Color shockRim = new(1f, 0.35f, 0.6f, 1f);
			List<UnitStatusStyle> styles = new()
			{
				Style(UnitStatusType.Burn, burnTint, Color.clear),
				Style(UnitStatusType.Freeze, new Color(0.5f, 0.8f, 1f, 0.6f), freezeRim),
				Style(UnitStatusType.Shock, Color.clear, shockRim),
			};
			UnitStatusBodyLook.Resolve(styles, Mask(UnitStatusType.Freeze, UnitStatusType.Shock, UnitStatusType.Burn), 0f, out Color tint, out Color rim);
			Assert.AreEqual(burnTint, tint, "표 위 줄 (Burn) 이 물들임 우선");
			Assert.AreEqual(freezeRim, rim, "테두리는 걸린 것 중 표 위 줄");

			UnitStatusBodyLook.Resolve(styles, Mask(UnitStatusType.Shock), 0f, out tint, out rim);
			Assert.AreEqual(0f, tint.a);
			Assert.AreEqual(shockRim, rim);
		}

		[Test]
		public void Pulse_lowers_alpha_between_full_and_one_minus_depth()
		{
			List<UnitStatusStyle> styles = new() { Style(UnitStatusType.Burn, new Color(1f, 0.4f, 0.1f, 0.8f), Color.clear, 1f, 0.5f) };
			int mask = Mask(UnitStatusType.Burn);
			UnitStatusBodyLook.Resolve(styles, mask, 0.75f, out Color atPeak, out _);
			UnitStatusBodyLook.Resolve(styles, mask, 0.25f, out Color atTrough, out _);
			Assert.That(atPeak.a, Is.EqualTo(0.8f).Within(1e-4f), "사인이 -1 인 순간 세기 최대");
			Assert.That(atTrough.a, Is.EqualTo(0.8f * 0.5f).Within(1e-4f), "사인이 +1 인 순간 깊이만큼 약해짐");
		}
	}
}
