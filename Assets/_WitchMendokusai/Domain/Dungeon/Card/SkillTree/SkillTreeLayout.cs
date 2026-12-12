using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	public readonly struct SkillTreeCell
	{
		public readonly float Column;
		public readonly int Row;

		public SkillTreeCell(float column, int row)
		{
			Column = column;
			Row = row;
		}
	}

	// 노드 자동 배치와 방향키 이동 대상 계산
	public static class SkillTreeLayout
	{
		public static Dictionary<string, SkillTreeCell> Compute(SkillTree tree, int maxPerRow)
		{
			Dictionary<SkillTreeNode, int> depths = new();
			for (int i = 0; i < tree.Nodes.Count; i++)
				DepthOf(tree.Nodes[i], depths);

			SortedDictionary<int, List<SkillTreeNode>> layers = new();
			for (int i = 0; i < tree.Nodes.Count; i++)
			{
				SkillTreeNode node = tree.Nodes[i];
				int depth = depths[node];
				if (layers.TryGetValue(depth, out List<SkillTreeNode> list) == false)
				{
					list = new List<SkillTreeNode>();
					layers[depth] = list;
				}
				list.Add(node);
			}

			Dictionary<string, SkillTreeCell> cells = new();
			int row = 0;
			int safeMaxPerRow = Mathf.Max(1, maxPerRow);
			foreach (KeyValuePair<int, List<SkillTreeNode>> layerPair in layers)
			{
				List<SkillTreeNode> ordered = layerPair.Value;
				ordered.Sort((a, b) => ParentColumn(a, cells).CompareTo(ParentColumn(b, cells)));
				for (int start = 0; start < ordered.Count; start += safeMaxPerRow)
				{
					int count = Mathf.Min(safeMaxPerRow, ordered.Count - start);
					for (int i = 0; i < count; i++)
						cells.Add(ordered[start + i].Id, new SkillTreeCell(i - (count - 1) / 2f, row));
					row++;
				}
			}
			return cells;
		}

		public static int RowCount(Dictionary<string, SkillTreeCell> cells)
		{
			if (cells == null || cells.Count == 0)
				return 0;
			int maxRow = 0;
			foreach (SkillTreeCell cell in cells.Values)
			{
				if (cell.Row > maxRow)
					maxRow = cell.Row;
			}
			return maxRow + 1;
		}

		// 방향에 노드가 없으면 null
		public static string Next(Dictionary<string, SkillTreeCell> cells, string from, Vector2Int direction)
		{
			SkillTreeCell origin = cells[from];
			string best = null;
			int bestRowGap = int.MaxValue;
			float bestColumnGap = float.MaxValue;
			foreach (KeyValuePair<string, SkillTreeCell> pair in cells)
			{
				if (pair.Key == from)
					continue;

				float columnDelta = pair.Value.Column - origin.Column;
				int rowDelta = pair.Value.Row - origin.Row;
				float along = direction.x != 0 ? columnDelta * direction.x : rowDelta * -direction.y;
				if (along <= 0f)
					continue;

				int rowGap = Mathf.Abs(rowDelta);
				float columnGap = Mathf.Abs(columnDelta);
				if (rowGap < bestRowGap || (rowGap == bestRowGap && columnGap < bestColumnGap))
				{
					bestRowGap = rowGap;
					bestColumnGap = columnGap;
					best = pair.Key;
				}
			}
			return best;
		}

		private static int DepthOf(SkillTreeNode node, Dictionary<SkillTreeNode, int> depths)
		{
			if (depths.TryGetValue(node, out int depth))
				return depth;

			depth = 0;
			for (int i = 0; i < node.Requirements.Count; i++)
			{
				SkillTreeRequirement requirement = node.Requirements[i];
				if (requirement.IsExternal == false)
					depth = Mathf.Max(depth, DepthOf(requirement.Node, depths) + 1);
			}
			depths.Add(node, depth);
			return depth;
		}

		private static float ParentColumn(SkillTreeNode node, Dictionary<string, SkillTreeCell> cells)
		{
			float sum = 0f;
			int count = 0;
			for (int i = 0; i < node.Requirements.Count; i++)
			{
				SkillTreeRequirement requirement = node.Requirements[i];
				if (requirement.IsExternal == false && cells.TryGetValue(requirement.Node.Id, out SkillTreeCell cell))
				{
					sum += cell.Column;
					count++;
				}
			}
			return count == 0 ? 0f : sum / count;
		}
	}
}
