using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 단축키 안내의 단 나누기. 한 화면에 스크롤 없이 들어가야 함
	public class KeybindColumnsTest
	{
		private const int COLUMN_COUNT = 4;
		// KeybindHelp.uss 의 1080 기준 값
		private const int TOP = 200;
		private const int FRAME = 74;
		private const int GAP = 16;
		private const int ROW = 80;
		private const int COMPACT_ROW = 60;
		// 패널 높이 800 에서 760
		private const int BOTTOM_LIMIT = 1026;
		private const int FRAME_ROWS = 2;

		// 이동, 전투, 월드, UI 탐색, 카메라, 창, 대화
		private static readonly int[] RELEASE = { 7, 5, 3, 4, 3, 9, 5 };
		// 이동, 전투, 월드, 핫바, UI 탐색, 카메라, 창, 대화, 건설
		private static readonly int[] DEVELOPMENT = { 7, 5, 5, 4, 4, 5, 11, 5, 5 };

		[Test]
		public void Every_group_appears_once()
		{
			List<int> placed = KeybindColumns.Split(DEVELOPMENT, COLUMN_COUNT).SelectMany(column => column).OrderBy(index => index).ToList();
			CollectionAssert.AreEqual(Enumerable.Range(0, DEVELOPMENT.Length), placed);
		}

		[Test]
		public void Columns_fit_on_one_screen()
		{
			Assert.LessOrEqual(LongestBottom(RELEASE, ROW), BOTTOM_LIMIT);
			Assert.LessOrEqual(LongestBottom(DEVELOPMENT, COMPACT_ROW), BOTTOM_LIMIT);
		}

		private static int LongestBottom(int[] heights, int rowHeight)
			=> KeybindColumns.Split(heights, COLUMN_COUNT).Max(column =>
				TOP + column.Sum(index => FRAME + (heights[index] - FRAME_ROWS) * rowHeight) + (column.Count - 1) * GAP);

		[Test]
		public void First_group_leads_and_order_is_kept()
		{
			List<List<int>> columns = KeybindColumns.Split(RELEASE, COLUMN_COUNT);
			Assert.AreEqual(0, columns[0][0]);
			foreach (List<int> column in columns)
				CollectionAssert.IsOrdered(column);
			CollectionAssert.IsOrdered(columns.Select(column => column[0]).ToList());
		}

		[Test]
		public void Empty_columns_are_dropped()
			=> Assert.AreEqual(2, KeybindColumns.Split(new[] { 3, 3 }, COLUMN_COUNT).Count);
	}
}
