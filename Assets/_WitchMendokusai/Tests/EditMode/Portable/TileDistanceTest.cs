using System.Collections.Generic;
using NUnit.Framework;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai.Tests
{
	public sealed class TileDistanceTest
	{
		private const float CORNER = 0.4f;
		private const float FILLET = 0.5f;

		private static float At(float x, float z, params (int X, int Z)[] cells) =>
			TileDistance.Signed(new HashSet<(int X, int Z)>(cells), x, z, CORNER, FILLET);

		[Test]
		public void SingleCell_CenterInside_CornerCutOff()
		{
			Assert.That(At(0.5f, 0.5f, (0, 0)), Is.EqualTo(-0.5f).Within(0.001f));
			Assert.That(At(0.02f, 0.02f, (0, 0)), Is.GreaterThan(0f));
		}

		[Test]
		public void Block_HasNoHoleInTheMiddle() =>
			Assert.That(At(1f, 1f, (0, 0), (1, 0), (0, 1), (1, 1)), Is.LessThanOrEqualTo(-0.4f));

		[Test]
		public void Turn_FillsTheInsideCorner()
		{
			Assert.That(At(1.05f, 1.05f, (0, 0), (1, 0), (0, 1)), Is.LessThan(0f));
			Assert.That(At(0.98f, 0.98f, (0, 0), (1, 0), (0, 1)), Is.LessThan(-0.15f));
		}

		[Test]
		public void Outside_GrowsWithDistance()
		{
			Assert.That(At(1.3f, 0.5f, (0, 0)), Is.EqualTo(0.3f).Within(0.001f));
			Assert.That(At(5f, 5f, (0, 0)), Is.EqualTo(TileDistance.FAR));
		}
	}
}
