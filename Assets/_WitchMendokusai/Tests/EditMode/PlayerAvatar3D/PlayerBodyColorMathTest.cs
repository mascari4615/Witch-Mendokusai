using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 3D 몸 색 합성 순수 계산 (층 순서, 속성 이름 고르기, 테두리 값)
	public class PlayerBodyColorMathTest
	{
		private static readonly Color REST = new(0.8f, 0.6f, 0.4f, 1f);

		[Test]
		public void Color_property_prefers_base_color_then_color_then_none()
		{
			Assert.AreEqual("_BaseColor", PlayerBodyColorMath.ColorProperty(true, true));
			Assert.AreEqual("_BaseColor", PlayerBodyColorMath.ColorProperty(true, false));
			Assert.AreEqual("_Color", PlayerBodyColorMath.ColorProperty(false, true));
			Assert.IsNull(PlayerBodyColorMath.ColorProperty(false, false));
		}

		[Test]
		public void Without_layers_the_color_is_rest_times_form_times_outfit()
		{
			Color form = new(0.5f, 1f, 1f, 1f);
			Color outfit = new(1f, 0.5f, 1f, 1f);
			Color composed = PlayerBodyColorMath.Compose(REST, form, outfit, Color.clear, Color.clear, false, 0.35f, Color.white, 0f);
			Assert.That(composed.r, Is.EqualTo(0.4f).Within(1e-5f));
			Assert.That(composed.g, Is.EqualTo(0.3f).Within(1e-5f));
			Assert.That(composed.b, Is.EqualTo(0.4f).Within(1e-5f));
			Assert.That(composed.a, Is.EqualTo(1f).Within(1e-5f));
		}

		[Test]
		public void Status_tint_alpha_is_the_mix_amount_and_keeps_alpha()
		{
			Color tint = new(0f, 0f, 1f, 0.5f);
			Color composed = PlayerBodyColorMath.Compose(REST, Color.white, Color.white, tint, Color.clear, false, 0f, Color.white, 0f);
			Assert.That(composed.r, Is.EqualTo(0.4f).Within(1e-5f));
			Assert.That(composed.b, Is.EqualTo(0.7f).Within(1e-5f));
			Assert.That(composed.a, Is.EqualTo(REST.a).Within(1e-5f));

			Color none = PlayerBodyColorMath.Compose(REST, Color.white, Color.white, new Color(0f, 0f, 1f, 0f), Color.clear, false, 0f, Color.white, 0f);
			Assert.That(none, Is.EqualTo(REST));
		}

		[Test]
		public void Rim_blends_into_the_body_only_when_the_material_has_no_outline()
		{
			Color rim = new(1f, 0f, 0f, 1f);
			Color withoutOutline = PlayerBodyColorMath.Compose(REST, Color.white, Color.white, Color.clear, rim, false, 0.5f, Color.white, 0f);
			Assert.That(withoutOutline.r, Is.EqualTo(0.9f).Within(1e-5f));
			Assert.That(withoutOutline.g, Is.EqualTo(0.3f).Within(1e-5f));

			Color withOutline = PlayerBodyColorMath.Compose(REST, Color.white, Color.white, Color.clear, rim, true, 0.5f, Color.white, 0f);
			Assert.That(withOutline, Is.EqualTo(REST));
		}

		[Test]
		public void Flash_multiplies_rgb_by_the_lerped_flash_color_and_keeps_alpha()
		{
			Color flash = new(2f, 0.5f, 0.5f, 1f);
			Color composed = PlayerBodyColorMath.Compose(REST, Color.white, Color.white, Color.clear, Color.clear, false, 0f, flash, 1f);
			Assert.That(composed.r, Is.EqualTo(REST.r * 2f).Within(1e-5f), "번쩍임 색이 1 을 넘으면 몸 색이 밝아짐");
			Assert.That(composed.g, Is.EqualTo(REST.g * 0.5f).Within(1e-5f));
			Assert.That(composed.a, Is.EqualTo(1f).Within(1e-5f));

			Color half = PlayerBodyColorMath.Compose(REST, Color.white, Color.white, Color.clear, Color.clear, false, 0f, new Color(1f, 0f, 0f, 1f), 0.5f);
			Assert.That(half.g, Is.EqualTo(REST.g * 0.5f).Within(1e-5f));
		}

		[Test]
		public void Outline_values_follow_the_rim_only_when_rim_is_active()
		{
			Color restTint = new(0.4f, 0.38f, 0.46f, 1f);
			Assert.AreEqual(0.0022f, PlayerBodyColorMath.OutlineWidth(0.0022f, Color.clear, 0.006f));
			Assert.AreEqual(0.006f, PlayerBodyColorMath.OutlineWidth(0.0022f, new Color(1f, 1f, 1f, 1f), 0.006f));
			Assert.AreEqual(0.01f, PlayerBodyColorMath.OutlineWidth(0.01f, new Color(1f, 1f, 1f, 1f), 0.006f), "재질 값이 더 두꺼우면 그대로");

			Assert.AreEqual(restTint, PlayerBodyColorMath.OutlineTint(restTint, Color.clear, 2f));
			Color tinted = PlayerBodyColorMath.OutlineTint(restTint, new Color(0.5f, 0.25f, 1f, 1f), 2f);
			Assert.That(tinted.r, Is.EqualTo(1f).Within(1e-5f));
			Assert.That(tinted.g, Is.EqualTo(0.5f).Within(1e-5f));
			Assert.That(tinted.a, Is.EqualTo(restTint.a).Within(1e-5f));
		}
	}
}
