using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>크기가 다른 묶음을 단에 나눔. 가장 긴 단이 짧아지게, 읽는 순서는 원래 순서대로</summary>
	public static class KeybindColumns
	{
		/// <param name="heights">묶음마다의 높이 (줄 단위)</param>
		/// <returns>단마다 들어갈 묶음 번호</returns>
		public static List<List<int>> Split(IReadOnlyList<int> heights, int columnCount)
		{
			List<List<int>> columns = Enumerable.Range(0, columnCount).Select(_ => new List<int>()).ToList();
			// 큰 묶음부터 가장 짧은 단에
			foreach (int index in Enumerable.Range(0, heights.Count).OrderByDescending(index => heights[index]))
				columns.OrderBy(column => column.Sum(member => heights[member])).First().Add(index);

			foreach (List<int> column in columns)
				column.Sort();
			return columns.Where(column => column.Count > 0).OrderBy(column => column[0]).ToList();
		}
	}
}
