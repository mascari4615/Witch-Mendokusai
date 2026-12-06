using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class GroundFitMathTest
	{
		private static readonly float RADIUS = 1f;
		private static readonly float MAX_TILT = 30f;
		private static readonly float MAX_DROP = 0.4f;
		private static readonly float MAX_RAISE = 0.4f;

		private static GroundFit Fit(float rootY, float plusX, float minusX, float plusZ, float minusZ) =>
			GroundFitMath.Fit(rootY, plusX, minusX, plusZ, minusZ, RADIUS, MAX_TILT, MAX_DROP, MAX_RAISE);

		[Test]
		public void FlatGroundNeedsNoTiltAndNoOffset()
		{
			GroundFit fit = Fit(2f, 2f, 2f, 2f, 2f);
			Assert.That(Quaternion.Angle(Quaternion.identity, fit.Tilt), Is.LessThan(0.01f));
			Assert.That(fit.YOffset, Is.EqualTo(0f).Within(0.0001f));
		}

		[Test]
		public void SlopeTiltsBodyUpToGroundAndFeetEdgesTouch()
		{
			// +x 쪽이 0.5 높고 -x 쪽이 0.5 낮은 경사 (기울기 1 = 45 도 -> 상한 30 도)
			GroundFit fit = Fit(0f, 0.5f, -0.5f, 0f, 0f);
			Assert.That(Quaternion.Angle(Quaternion.identity, fit.Tilt), Is.EqualTo(MAX_TILT).Within(0.01f));
			// 기울인 몸의 +x 가장자리는 올라가고 -x 가장자리는 내려감
			Vector3 plusEdge = fit.Tilt * Vector3.right * RADIUS;
			Assert.That(plusEdge.y, Is.GreaterThan(0f));
		}

		[Test]
		public void GentleSlopeTiltMatchesGroundAngle()
		{
			// 반지름 1 에서 높이차 0.2 -> tan = 0.2
			GroundFit fit = Fit(0f, 0.1f, -0.1f, 0f, 0f);
			float expected = Mathf.Atan(0.1f) * Mathf.Rad2Deg;
			Assert.That(Quaternion.Angle(Quaternion.identity, fit.Tilt), Is.EqualTo(expected).Within(0.05f));
			Assert.That(fit.YOffset, Is.EqualTo(0f).Within(0.0001f));
		}

		[Test]
		public void OffsetFollowsMeanGroundHeightWithinLimits()
		{
			Assert.That(Fit(0f, 0.2f, 0.2f, 0.2f, 0.2f).YOffset, Is.EqualTo(0.2f).Within(0.0001f));
			Assert.That(Fit(0f, 5f, 5f, 5f, 5f).YOffset, Is.EqualTo(MAX_RAISE).Within(0.0001f));
			Assert.That(Fit(0f, -5f, -5f, -5f, -5f).YOffset, Is.EqualTo(-MAX_DROP).Within(0.0001f));
		}

		[Test]
		public void ZeroRadiusIsIdentity()
		{
			GroundFit fit = GroundFitMath.Fit(0f, 1f, -1f, 0f, 0f, 0f, MAX_TILT, MAX_DROP, MAX_RAISE);
			Assert.That(fit.YOffset, Is.EqualTo(0f));
			Assert.That(Quaternion.Angle(Quaternion.identity, fit.Tilt), Is.LessThan(0.01f));
		}
	}
}
