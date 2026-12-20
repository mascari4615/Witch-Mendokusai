using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>놓인 유닛과 지형, 그리고 놓을 수 있는지의 판정. 국면과 골드는 모름</summary>
	public sealed class AugmentDefenseBoard
	{
		private readonly AugmentDefenseContent content;
		private readonly AugmentDefenseField field;
		private readonly List<AugmentDefenseUnit> units = new();
		private readonly List<AugmentDefenseTerrain> terrains = new();

		public AugmentDefenseBoard(AugmentDefenseContent content, AugmentDefenseField field)
		{
			this.content = content;
			this.field = field;
		}

		public IReadOnlyList<AugmentDefenseUnit> Units => units;
		public IReadOnlyList<AugmentDefenseTerrain> Terrains => terrains;

		public AugmentDefenseUnit FindUnit(int id) => units.Find(unit => unit.Id == id);
		public AugmentDefenseUnit UnitAt(AugmentDefenseCell cell) => units.Find(unit => unit.Plan.Covers(cell));
		public AugmentDefenseTerrain TerrainAt(AugmentDefenseCell cell) => terrains.Find(terrain => terrain.Plan.Covers(cell));

		internal void Add(AugmentDefenseUnit unit) => units.Add(unit);
		internal void Remove(AugmentDefenseUnit unit) => units.Remove(unit);
		internal void Add(AugmentDefenseTerrain terrain) => terrains.Add(terrain);

		/// <summary>위에 유닛이 서 있으면 못 치움</summary>
		internal bool TryRemoveTerrain(int id)
		{
			AugmentDefenseTerrain terrain = terrains.Find(candidate => candidate.Id == id);
			if (terrain == null || units.Exists(unit => unit.Plan.Overlaps(terrain.Plan)))
				return false;
			return terrains.Remove(terrain);
		}

		public AugmentDefensePlacementFailure JudgeUnit(AugmentDefensePlan plan, int ignoredUnitId)
		{
			AugmentDefensePlacementFailure ground = JudgeGround(plan);
			if (ground != AugmentDefensePlacementFailure.None)
				return ground;
			if (units.Exists(unit => unit.Id != ignoredUnitId && unit.Plan.Overlaps(plan)))
				return AugmentDefensePlacementFailure.OverlapsUnit;
			if (terrains.Exists(terrain => terrain.Definition.BlocksUnits && terrain.Plan.Overlaps(plan)))
				return AugmentDefensePlacementFailure.OnPond;

			string floor = FloorOf(plan.Cells[0]);
			foreach (AugmentDefenseCell cell in plan.Cells)
			{
				if (FloorOf(cell) != floor)
					return AugmentDefensePlacementFailure.UnevenGround;
			}
			return AugmentDefensePlacementFailure.None;
		}

		public AugmentDefensePlacementFailure JudgeTerrain(AugmentDefensePlan plan, AugmentDefenseTerrainDefinition definition)
		{
			AugmentDefensePlacementFailure ground = JudgeGround(plan);
			if (ground != AugmentDefensePlacementFailure.None)
				return ground;
			if (terrains.Exists(terrain => terrain.Plan.Overlaps(plan)))
				return AugmentDefensePlacementFailure.OverlapsTerrain;
			if (definition.BlocksUnits && units.Exists(unit => unit.Plan.Overlaps(plan)))
				return AugmentDefensePlacementFailure.PondUnderUnit;
			return AugmentDefensePlacementFailure.None;
		}

		/// <summary>같은 속성의 서로 다른 유닛 수. 같은 유닛 둘은 하나로 셈</summary>
		public int DistinctCount(AugmentDefenseFamily family)
		{
			HashSet<string> found = new();
			foreach (AugmentDefenseUnit unit in units)
			{
				if (unit.Definition.Family == family)
					found.Add(unit.Definition.Id);
			}
			return found.Count;
		}

		/// <summary>0 없음, 1 첫 단계, 2 둘째 단계</summary>
		public int SynergyTier(AugmentDefenseFamily family)
		{
			AugmentDefenseSynergyDefinition synergy = content.Synergy(family);
			int count = DistinctCount(family);
			if (count >= synergy.SecondCount)
				return 2;
			return count >= synergy.FirstCount ? 1 : 0;
		}

		private string FloorOf(AugmentDefenseCell cell) => TerrainAt(cell)?.Definition.Id;

		private AugmentDefensePlacementFailure JudgeGround(AugmentDefensePlan plan)
		{
			foreach (AugmentDefenseCell cell in plan.Cells)
			{
				if (field.Contains(cell) == false)
					return AugmentDefensePlacementFailure.OutsideField;
			}
			foreach (AugmentDefenseCell cell in plan.Cells)
			{
				if (field.IsRoad(cell))
					return AugmentDefensePlacementFailure.OnRoad;
			}
			foreach (AugmentDefenseCell cell in plan.Cells)
			{
				if (field.IsObstacle(cell))
					return AugmentDefensePlacementFailure.OnObstacle;
			}
			return AugmentDefensePlacementFailure.None;
		}
	}
}
