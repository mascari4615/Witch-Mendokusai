using System;
using System.Collections.Generic;

namespace WitchMendokusai.DomainSDK.Homestead
{
	// 칸 모음이 만드는 둥근 모양까지의 거리 (m). 안쪽 음수. 귀퉁이 규칙은 PathTiling 과 같음
	// 바닥 셰이더가 읽는 마스크를 CPU 에서 굽는 데 씀
	public static class TileDistance
	{
		// 이보다 먼 곳은 모두 같은 값
		public const float FAR = 1f;

		private const float HALF = 0.5f;

		public static float Signed(ICollection<(int X, int Z)> cells, float x, float z, float cornerRadius, float filletRadius)
		{
			float nearest = FAR;
			int cellX = (int)Math.Floor(x);
			int cellZ = (int)Math.Floor(z);
			for (int offsetX = -1; offsetX <= 1; offsetX++)
			{
				for (int offsetZ = -1; offsetZ <= 1; offsetZ++)
				{
					int column = cellX + offsetX;
					int row = cellZ + offsetZ;
					if (cells.Contains((column, row)) == false)
						continue;
					nearest = Math.Min(nearest, Box(x - (column + HALF), z - (row + HALF), cornerRadius));
					bool east = cells.Contains((column + 1, row));
					bool north = cells.Contains((column, row + 1));
					// 이웃한 두 칸 사이의 둥근 모서리 틈을 곧게 메움
					if (east)
						nearest = Math.Min(nearest, Box(x - (column + 1), z - (row + HALF), 0f));
					if (north)
						nearest = Math.Min(nearest, Box(x - (column + HALF), z - (row + 1), 0f));
					if (east && north && cells.Contains((column + 1, row + 1)))
						nearest = Math.Min(nearest, Box(x - (column + 1), z - (row + 1), 0f));
				}
			}
			nearest = Math.Min(nearest, Joints(cells, x, z, cellX, cellZ, filletRadius * 0.4f));
			if (cells.Contains((cellX, cellZ)) == false)
				nearest = Math.Min(nearest, Fillets(cells, x, z, cellX, cellZ, filletRadius));
			return nearest;
		}

		// 세 칸이 모였거나 대각선으로 닿은 꼭짓점의 팬 자리를 원으로 메움
		private static float Joints(ICollection<(int X, int Z)> cells, float x, float z, int cellX, int cellZ, float radius)
		{
			float nearest = FAR;
			for (int cornerX = cellX; cornerX <= cellX + 1; cornerX++)
			{
				for (int cornerZ = cellZ; cornerZ <= cellZ + 1; cornerZ++)
				{
					bool southWest = cells.Contains((cornerX - 1, cornerZ - 1));
					bool southEast = cells.Contains((cornerX, cornerZ - 1));
					bool northWest = cells.Contains((cornerX - 1, cornerZ));
					bool northEast = cells.Contains((cornerX, cornerZ));
					int count = (southWest ? 1 : 0) + (southEast ? 1 : 0) + (northWest ? 1 : 0) + (northEast ? 1 : 0);
					bool diagonal = count == 2 && southWest == northEast;
					if (count >= 3 || diagonal)
						nearest = Math.Min(nearest, Length(x - cornerX, z - cornerZ) - radius);
				}
			}
			return nearest;
		}

		// 빈 칸에서 두 이웃이 만나는 귀퉁이를 오목한 호까지 채움
		private static float Fillets(ICollection<(int X, int Z)> cells, float x, float z, int cellX, int cellZ, float radius)
		{
			float nearest = FAR;
			for (int signX = -1; signX <= 1; signX += 2)
			{
				for (int signZ = -1; signZ <= 1; signZ += 2)
				{
					if (cells.Contains((cellX + signX, cellZ)) == false || cells.Contains((cellX, cellZ + signZ)) == false)
						continue;
					float localX = (x - (cellX + HALF)) * signX - (HALF - radius);
					float localZ = (z - (cellZ + HALF)) * signZ - (HALF - radius);
					if (localX >= 0f && localZ >= 0f)
						nearest = Math.Min(nearest, radius - Length(localX, localZ));
				}
			}
			return nearest;
		}

		// 한 변 1m, 모서리 반지름 radius 인 네모까지의 거리
		private static float Box(float x, float z, float radius)
		{
			float outsideX = Math.Abs(x) - (HALF - radius);
			float outsideZ = Math.Abs(z) - (HALF - radius);
			return Length(Math.Max(outsideX, 0f), Math.Max(outsideZ, 0f)) + Math.Min(Math.Max(outsideX, outsideZ), 0f) - radius;
		}

		private static float Length(float x, float z) => (float)Math.Sqrt(x * x + z * z);
	}
}
