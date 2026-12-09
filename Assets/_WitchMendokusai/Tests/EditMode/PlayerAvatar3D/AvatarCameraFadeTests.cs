using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public sealed class AvatarCameraFadeTests
	{
		[TestCase(5f, 0f)]
		[TestCase(2f, 0f)]
		[TestCase(1.5f, 0.5f)]
		[TestCase(1f, 1f)]
		[TestCase(0.2f, 1f)]
		public void Coverage_rises_from_start_to_end_distance(float distance, float expected)
			=> Assert.AreEqual(expected, AvatarCameraFade.Coverage(distance, 2f, 1f), 0.0001f);

		[Test]
		public void Coverage_with_equal_distances_does_not_divide_by_zero()
			=> Assert.AreEqual(1f, AvatarCameraFade.Coverage(0.5f, 1f, 1f), 0.0001f);
	}
}
