using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>움직이지 않는 전장. 길, 바위, 격자와 화면이 같은 판정을 봄</summary>
	public sealed class AugmentDefenseField
	{
		private readonly AugmentDefenseFieldDefinition definition;
		private readonly double[] segmentLengths;
		private readonly HashSet<AugmentDefenseCell> roadCells = new();

		public AugmentDefenseField(AugmentDefenseFieldDefinition definition)
		{
			this.definition = definition;
			segmentLengths = new double[definition.Path.Count - 1];
			for (int i = 0; i < segmentLengths.Length; i++)
			{
				segmentLengths[i] = AugmentDefensePoint.Distance(definition.Path[i], definition.Path[i + 1]);
				PathLength += segmentLengths[i];
			}

			for (int row = 0; row < definition.Rows; row++)
			{
				for (int column = 0; column < definition.Columns; column++)
				{
					AugmentDefenseCell cell = new(column, row);
					if (DistanceToRoad(CenterOf(cell)) < definition.RoadHalfWidth)
						roadCells.Add(cell);
				}
			}
		}

		public double PathLength { get; }
		public int Columns => definition.Columns;
		public int Rows => definition.Rows;
		public double CellSize => definition.CellSize;
		public double Width => definition.Columns * definition.CellSize;
		public double Height => definition.Rows * definition.CellSize;
		public IReadOnlyCollection<AugmentDefenseCell> RoadCells => roadCells;
		public IReadOnlyList<AugmentDefenseObstacle> Obstacles => definition.Obstacles;
		public IReadOnlyList<AugmentDefensePoint> Path => definition.Path;
		public AugmentDefensePoint Exit => definition.Path[definition.Path.Count - 1];

		public AugmentDefensePoint CenterOf(AugmentDefenseCell cell) =>
			new((cell.Column + 0.5) * definition.CellSize, (cell.Row + 0.5) * definition.CellSize);

		public AugmentDefenseCell CellAt(double x, double y) =>
			new((int)Math.Floor(x / definition.CellSize), (int)Math.Floor(y / definition.CellSize));

		public bool Contains(AugmentDefenseCell cell) =>
			cell.Column >= 0 && cell.Column < definition.Columns && cell.Row >= 0 && cell.Row < definition.Rows;

		public bool IsRoad(AugmentDefenseCell cell) => roadCells.Contains(cell);

		public bool IsObstacle(AugmentDefenseCell cell)
		{
			AugmentDefensePoint center = CenterOf(cell);
			foreach (AugmentDefenseObstacle obstacle in definition.Obstacles)
			{
				double distance = AugmentDefensePoint.Distance(center, new AugmentDefensePoint(obstacle.X, obstacle.Y));
				if (distance < obstacle.Radius + (definition.CellSize * 0.5))
					return true;
			}
			return false;
		}

		/// <summary>길 시작부터 잰 거리의 자리</summary>
		public AugmentDefensePoint PositionAt(double distance)
		{
			double left = distance;
			for (int i = 0; i < segmentLengths.Length; i++)
			{
				if (left <= segmentLengths[i])
				{
					double ratio = Math.Max(0, left) / segmentLengths[i];
					AugmentDefensePoint from = definition.Path[i];
					AugmentDefensePoint to = definition.Path[i + 1];
					return new AugmentDefensePoint(from.X + ((to.X - from.X) * ratio), from.Y + ((to.Y - from.Y) * ratio));
				}
				left -= segmentLengths[i];
			}
			return Exit;
		}

		private double DistanceToRoad(AugmentDefensePoint point)
		{
			double nearest = double.MaxValue;
			for (int i = 0; i < segmentLengths.Length; i++)
			{
				AugmentDefensePoint from = definition.Path[i];
				double deltaX = definition.Path[i + 1].X - from.X;
				double deltaY = definition.Path[i + 1].Y - from.Y;
				double ratio = (((point.X - from.X) * deltaX) + ((point.Y - from.Y) * deltaY)) / ((deltaX * deltaX) + (deltaY * deltaY));
				ratio = Math.Max(0, Math.Min(1, ratio));
				AugmentDefensePoint foot = new(from.X + (ratio * deltaX), from.Y + (ratio * deltaY));
				nearest = Math.Min(nearest, AugmentDefensePoint.Distance(point, foot));
			}
			return nearest;
		}
	}
}
