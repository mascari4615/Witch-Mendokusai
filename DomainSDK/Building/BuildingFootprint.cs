using System.Collections.Generic;
using WitchMendokusai.Numerics;

namespace WitchMendokusai
{
	/// <summary>
	/// 건물이 <b>몇 칸을 깔고 앉는가</b> (TASK-WM-215).
	///
	/// 여러 칸짜리 건물은 기준 칸(pivot)에서 <b>-X, +Z</b> 방향으로 퍼진다.
	/// 이 규칙이 갈리면 서버는 「빈 자리」라고 하고 화면은 「겹친다」고 한다 —
	/// 공유 건설(여럿이 같이 짓기)에서 곧바로 사고가 된다.
	/// </summary>
	public static class BuildingFootprint
	{
		/// <summary>기준 칸과 크기로 차지하는 칸 목록 생성</summary>
		public static List<Vector3Int> Cells(Vector3Int pivot, Vector2Int size)
		{
			int count = size.x > 0 && size.y > 0 ? size.x * size.y : 0;
			List<Vector3Int> cells = new List<Vector3Int>(count);

			for (int x = 0; x < size.x; x++)
			{
				for (int z = 0; z < size.y; z++)
				{
					cells.Add(new Vector3Int(pivot.x - x, pivot.y, pivot.z + z));
				}
			}

			return cells;
		}

		/// <summary>차지할 칸 중 하나라도 이미 점유됐으면 true</summary>
		public static bool IsBlocked(Vector3Int pivot, Vector2Int size, ICollection<Vector3Int> occupiedCells)
		{
			if (occupiedCells == null)
				return false;

			for (int x = 0; x < size.x; x++)
			{
				for (int z = 0; z < size.y; z++)
				{
					if (occupiedCells.Contains(new Vector3Int(pivot.x - x, pivot.y, pivot.z + z)))
						return true;
				}
			}

			return false;
		}

		/// <summary>사전 키 직접 조회로 할당 없이 겹침 판정</summary>
		public static bool IsBlocked<TValue>(Vector3Int pivot, Vector2Int size, Dictionary<Vector3Int, TValue> occupiedCells)
		{
			if (occupiedCells == null)
				return false;

			for (int x = 0; x < size.x; x++)
			{
				for (int z = 0; z < size.y; z++)
				{
					if (occupiedCells.ContainsKey(new Vector3Int(pivot.x - x, pivot.y, pivot.z + z)))
						return true;
				}
			}

			return false;
		}

		/// <summary>차지하는 칸 전부에 점유 값 기록</summary>
		public static void MarkOccupied<TValue>(Vector3Int pivot, Vector2Int size, Dictionary<Vector3Int, TValue> occupiedCells, TValue value)
		{
			for (int x = 0; x < size.x; x++)
			{
				for (int z = 0; z < size.y; z++)
				{
					occupiedCells[new Vector3Int(pivot.x - x, pivot.y, pivot.z + z)] = value;
				}
			}
		}
	}
}
