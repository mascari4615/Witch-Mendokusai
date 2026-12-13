using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai.Tests
{
	public sealed class PathTilingTest
	{
		private static List<PathQuarter> Build(params (int X, int Z)[] cells) => PathTiling.Build(new HashSet<(int X, int Z)>(cells));

		private static PathShape ShapeAt(List<PathQuarter> quarters, int x, int z, int signX, int signZ) =>
			quarters.Single(quarter => quarter.X == x && quarter.Z == z && quarter.SignX == signX && quarter.SignZ == signZ).Shape;

		[Test]
		public void SingleCell_HasFourRoundedCorners()
		{
			List<PathQuarter> quarters = Build((0, 0));
			Assert.That(quarters.Count, Is.EqualTo(4));
			Assert.That(quarters.All(quarter => quarter.Shape == PathShape.OuterCorner), Is.True);
		}

		[Test]
		public void StraightRun_HasStraightEdgesBetweenEnds()
		{
			List<PathQuarter> quarters = Build((0, 0), (1, 0), (2, 0));
			Assert.That(ShapeAt(quarters, 1, 0, 1, 1), Is.EqualTo(PathShape.EdgeZ));
			Assert.That(ShapeAt(quarters, 0, 0, -1, 1), Is.EqualTo(PathShape.OuterCorner));
			Assert.That(quarters.Any(quarter => quarter.Shape == PathShape.InnerFillet), Is.False);
		}

		[Test]
		public void Turn_FillsOnlyTheInsideCorner()
		{
			List<PathQuarter> quarters = Build((0, 0), (1, 0), (0, 1));
			PathQuarter fillet = quarters.Single(quarter => quarter.Shape == PathShape.InnerFillet);
			Assert.That((fillet.X, fillet.Z, fillet.SignX, fillet.SignZ), Is.EqualTo((1, 1, -1, -1)));
		}

		[Test]
		public void Block_IsFullInside()
		{
			List<PathQuarter> quarters = Build((0, 0), (1, 0), (0, 1), (1, 1));
			Assert.That(ShapeAt(quarters, 0, 0, 1, 1), Is.EqualTo(PathShape.Full));
			Assert.That(quarters.Count, Is.EqualTo(16));
		}

		[Test]
		public void DiagonalCells_AreJoinedByTwoFillets()
		{
			List<PathQuarter> quarters = Build((0, 0), (1, 1));
			Assert.That(quarters.Count(quarter => quarter.Shape == PathShape.InnerFillet), Is.EqualTo(2));
			Assert.That(quarters.Count(quarter => quarter.Shape == PathShape.OuterCorner), Is.EqualTo(6));
			Assert.That(ShapeAt(quarters, 0, 0, 1, 1), Is.EqualTo(PathShape.Full));
		}
	}
}
