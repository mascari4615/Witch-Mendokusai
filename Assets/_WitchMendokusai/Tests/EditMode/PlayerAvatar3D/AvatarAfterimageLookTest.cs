using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 3D 모델 잔상의 시간별 색 (알파 직선 감쇠, 녹음, 처음 번쩍임)
	public class AvatarAfterimageLookTest
	{
		[Test]
		public void Fading_look_goes_from_full_alpha_to_zero_in_a_straight_line()
		{
			AvatarAfterimageLook look = AvatarAfterimageLook.Fading(new Color(0.5f, 0.6f, 0.7f, 0.4f), 1f, 8);
			Assert.That(look.ColorAt(0f).a, Is.EqualTo(0.4f).Within(1e-5f));
			Assert.That(look.ColorAt(0.5f).a, Is.EqualTo(0.2f).Within(1e-5f));
			Assert.That(look.ColorAt(1f).a, Is.EqualTo(0f).Within(1e-5f));
			Assert.That(look.ColorAt(0.5f).r, Is.EqualTo(0.5f).Within(1e-5f), "번쩍임 층이 없으면 색은 그대로");
		}

		[Test]
		public void Dissolve_and_flash_curves_shape_the_color()
		{
			AvatarAfterimageLook look = new(new Color(0.2f, 0.4f, 0.6f, 0.5f), 1f, AnimationCurve.Linear(0f, 1f, 1f, 1f), AnimationCurve.Linear(0f, 0f, 1f, 1f), Color.white, AnimationCurve.Linear(0f, 1f, 1f, 0f), 8);
			Color start = look.ColorAt(0f);
			Assert.That(start.r, Is.EqualTo(1f).Within(1e-5f), "시작은 번쩍임 색으로 덮임");
			Assert.That(start.a, Is.EqualTo(0.5f).Within(1e-5f));
			Color middle = look.ColorAt(0.5f);
			Assert.That(middle.a, Is.EqualTo(0.25f).Within(1e-5f), "녹은 정도 0.5 면 알파 절반");
			Assert.That(middle.r, Is.EqualTo(Mathf.Lerp(0.2f, 1f, 0.5f)).Within(1e-5f));
			Assert.That(look.ColorAt(1f).a, Is.EqualTo(0f).Within(1e-5f));
		}
	}
}
