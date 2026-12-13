using NUnit.Framework;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai.Tests
{
	public sealed class HomesteadStepTest
	{
		private static PlaceableDef Def(PlaceableKind kind, int width = 1) => new() { Kind = kind, Width = width, Depth = 1 };

		[Test]
		public void Step_CarriesOneCellPathAndDecor()
		{
			Assert.That(VillageRules.CanShare(Def(PlaceableKind.Step), Def(PlaceableKind.Path)), Is.True);
			Assert.That(VillageRules.CanShare(Def(PlaceableKind.Decor), Def(PlaceableKind.Step)), Is.True);
		}

		[Test]
		public void Step_KeepsOneCellFromBuildings()
		{
			PlaceableDef building = Def(PlaceableKind.Building);
			PlacedPiece at = new() { X = 0, Z = 0 };
			Assert.That(VillageRules.Collides(Def(PlaceableKind.Step), new PlacedPiece { X = 1, Z = 1 }, building, at), Is.True);
			Assert.That(VillageRules.Collides(building, at, Def(PlaceableKind.Step), new PlacedPiece { X = 2, Z = 0 }), Is.False);
		}

		[Test]
		public void Step_RejectsSecondStepBuildingAndWidePiece()
		{
			Assert.That(VillageRules.CanShare(Def(PlaceableKind.Step), Def(PlaceableKind.Step)), Is.False);
			Assert.That(VillageRules.CanShare(Def(PlaceableKind.Step), Def(PlaceableKind.Building)), Is.False);
			Assert.That(VillageRules.CanShare(Def(PlaceableKind.Decor, 2), Def(PlaceableKind.Step)), Is.False);
		}
	}
}
