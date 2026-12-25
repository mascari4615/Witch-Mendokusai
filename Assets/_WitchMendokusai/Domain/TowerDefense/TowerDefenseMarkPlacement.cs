using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 화면 가장자리에 붙는 표식 (다음 파도, 알림) 이 HUD 판 위에 겹치지 않을 자리. 가장 적게 움직이는 쪽으로 비킴
	/// </summary>
	public static class TowerDefenseMarkPlacement
	{
		/// <param name="gap">판과 표식 사이</param>
		public static Rect Place(Rect mark, Rect area, IReadOnlyList<Rect> blocks, float gap)
		{
			mark.x = ClampInside(mark.x, mark.width, area.xMin, area.xMax);
			mark.y = ClampInside(mark.y, mark.height, area.yMin, area.yMax);
			if (IsFree(mark, blocks))
				return mark;

			// 비킬 수 있는 자리는 판의 변에 붙은 곳뿐. 가로와 세로 후보를 모두 짝지어 봄
			Rect best = mark;
			float bestDistance = float.MaxValue;
			for (int column = -1; column < blocks.Count * 2; column++)
			{
				float x = column < 0 ? mark.x : Beside(blocks[column / 2].xMin, blocks[column / 2].xMax, mark.width, gap, column % 2 == 0);
				for (int row = -1; row < blocks.Count * 2; row++)
				{
					float y = row < 0 ? mark.y : Beside(blocks[row / 2].yMin, blocks[row / 2].yMax, mark.height, gap, row % 2 == 0);
					Rect candidate = new(x, y, mark.width, mark.height);
					float distance = (candidate.position - mark.position).sqrMagnitude;
					if (distance >= bestDistance || IsInside(candidate, area) == false || IsFree(candidate, blocks) == false)
						continue;
					best = candidate;
					bestDistance = distance;
				}
			}
			return best;
		}

		public static bool IsFree(Rect mark, IReadOnlyList<Rect> blocks)
		{
			foreach (Rect block in blocks)
			{
				if (block.Overlaps(mark))
					return false;
			}
			return true;
		}

		private static float Beside(float min, float max, float size, float gap, bool isBefore) => isBefore ? min - gap - size : max + gap;

		private static float ClampInside(float start, float size, float min, float max) => Mathf.Clamp(start, min, Mathf.Max(min, max - size));

		private static bool IsInside(Rect mark, Rect area) =>
			mark.xMin >= area.xMin && mark.yMin >= area.yMin && mark.xMax <= area.xMax && mark.yMax <= area.yMax;
	}
}
