using System.Collections.Generic;

namespace WitchMendokusai.DomainSDK.Homestead
{
	public enum PathShape
	{
		// 길로 꽉 참
		Full = 0,
		// X 쪽 옆 칸이 길이 아님 (그 면이 가장자리)
		EdgeX = 1,
		// Z 쪽 옆 칸이 길이 아님
		EdgeZ = 2,
		// 길 칸의 바깥 모서리. 둥글게 깎음
		OuterCorner = 3,
		// 빈 칸의 안쪽 모서리. 둥글게 조금 채움
		InnerFillet = 4,
	}

	// 1m 칸의 네 귀퉁이 가운데 하나. SignX, SignZ 는 칸 가운데에서 본 방향 (-1 또는 1)
	public readonly struct PathQuarter
	{
		public readonly int X;
		public readonly int Z;
		public readonly int SignX;
		public readonly int SignZ;
		public readonly PathShape Shape;

		public PathQuarter(int x, int z, int signX, int signZ, PathShape shape)
		{
			X = x;
			Z = z;
			SignX = signX;
			SignZ = signZ;
			Shape = shape;
		}
	}

	// 길 칸 모음에서 귀퉁이마다 어떤 조각을 놓을지 고름. 그림은 Unity 쪽 몫
	// 대각선으로만 닿은 두 길 칸은 사이 빈 칸의 안쪽 채움이 이어 줌
	public static class PathTiling
	{
		private static readonly int[] SIGNS = { -1, 1 };

		public static List<PathQuarter> Build(ICollection<(int X, int Z)> cells)
		{
			List<PathQuarter> quarters = new();
			HashSet<(int X, int Z)> visited = new();
			foreach ((int X, int Z) cell in cells)
			{
				for (int offsetX = -1; offsetX <= 1; offsetX++)
				{
					for (int offsetZ = -1; offsetZ <= 1; offsetZ++)
					{
						(int X, int Z) target = (cell.X + offsetX, cell.Z + offsetZ);
						if (visited.Add(target))
							AddQuarters(cells, target, quarters);
					}
				}
			}
			return quarters;
		}

		private static void AddQuarters(ICollection<(int X, int Z)> cells, (int X, int Z) cell, List<PathQuarter> quarters)
		{
			bool isPath = cells.Contains(cell);
			foreach (int signX in SIGNS)
			{
				foreach (int signZ in SIGNS)
				{
					bool besideX = cells.Contains((cell.X + signX, cell.Z));
					bool besideZ = cells.Contains((cell.X, cell.Z + signZ));
					if (isPath)
						quarters.Add(new PathQuarter(cell.X, cell.Z, signX, signZ, ShapeOfPathQuarter(cells, cell, signX, signZ, besideX, besideZ)));
					else if (besideX && besideZ)
						quarters.Add(new PathQuarter(cell.X, cell.Z, signX, signZ, PathShape.InnerFillet));
				}
			}
		}

		private static PathShape ShapeOfPathQuarter(ICollection<(int X, int Z)> cells, (int X, int Z) cell, int signX, int signZ, bool besideX, bool besideZ)
		{
			if (besideX && besideZ)
				return PathShape.Full;
			if (besideX)
				return PathShape.EdgeZ;
			if (besideZ)
				return PathShape.EdgeX;
			// 대각선으로 닿은 모서리를 깎으면 가운데에 별 모양 구멍이 남음. 채우고 둥글림은 옆 빈 칸의 채움이 함
			return cells.Contains((cell.X + signX, cell.Z + signZ)) ? PathShape.Full : PathShape.OuterCorner;
		}
	}
}
