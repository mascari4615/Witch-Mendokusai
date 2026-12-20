using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>조각 하나를 격자에 놓은 모습. 가리킨 칸이 왼쪽 위, 유닛이 서는 자리는 조각의 가운데</summary>
	public sealed class AugmentDefensePlan
	{
		private AugmentDefensePlan(AugmentDefenseCell origin, int rotation, List<AugmentDefenseCell> shape, List<AugmentDefenseCell> cells, AugmentDefensePoint center)
		{
			Origin = origin;
			Rotation = rotation;
			Shape = shape;
			Cells = cells;
			Center = center;
		}

		public AugmentDefenseCell Origin { get; }
		public int Rotation { get; }
		/// <summary>왼쪽 위를 0, 0 으로 둔 모양</summary>
		public IReadOnlyList<AugmentDefenseCell> Shape { get; }
		public IReadOnlyList<AugmentDefenseCell> Cells { get; }
		public AugmentDefensePoint Center { get; }

		public static AugmentDefensePlan Create(AugmentDefenseField field, IReadOnlyList<AugmentDefenseCell> piece, double x, double y, int rotation)
		{
			int turns = ((rotation % 4) + 4) % 4;
			AugmentDefenseCell origin = field.CellAt(x, y);
			List<AugmentDefenseCell> shape = Rotate(piece, turns);
			List<AugmentDefenseCell> cells = new(shape.Count);
			double sumX = 0;
			double sumY = 0;
			foreach (AugmentDefenseCell part in shape)
			{
				AugmentDefenseCell cell = new(origin.Column + part.Column, origin.Row + part.Row);
				AugmentDefensePoint center = field.CenterOf(cell);
				cells.Add(cell);
				sumX += center.X;
				sumY += center.Y;
			}
			return new AugmentDefensePlan(origin, turns, shape, cells, new AugmentDefensePoint(sumX / cells.Count, sumY / cells.Count));
		}

		public static List<AugmentDefenseCell> Rotate(IReadOnlyList<AugmentDefenseCell> piece, int turns)
		{
			List<AugmentDefenseCell> shape = new(piece);
			for (int i = 0; i < turns; i++)
			{
				for (int j = 0; j < shape.Count; j++)
					shape[j] = new AugmentDefenseCell(-shape[j].Row, shape[j].Column);
			}

			int left = int.MaxValue;
			int top = int.MaxValue;
			foreach (AugmentDefenseCell cell in shape)
			{
				left = System.Math.Min(left, cell.Column);
				top = System.Math.Min(top, cell.Row);
			}
			for (int i = 0; i < shape.Count; i++)
				shape[i] = new AugmentDefenseCell(shape[i].Column - left, shape[i].Row - top);
			return shape;
		}

		public bool Covers(AugmentDefenseCell cell)
		{
			foreach (AugmentDefenseCell own in Cells)
			{
				if (own.Equals(cell))
					return true;
			}
			return false;
		}

		public bool Overlaps(AugmentDefensePlan other)
		{
			foreach (AugmentDefenseCell cell in other.Cells)
			{
				if (Covers(cell))
					return true;
			}
			return false;
		}
	}
}
