using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>놓은 지형, 유닛 받침, 배치 미리보기, 사거리. 매 프레임 판을 읽어 다시 그림</summary>
	public sealed class AugmentDefensePieceView
	{
		private readonly AugmentDefenseSettings settings;
		private readonly AugmentDefenseMeshLayer solid;
		private readonly AugmentDefenseMeshLayer shadow;
		private readonly AugmentDefenseMeshLayer floor;

		public AugmentDefensePieceView(Transform root, AugmentDefenseSettings settings)
		{
			this.settings = settings;
			solid = new AugmentDefenseMeshLayer(root, "Pieces", settings.Solid, 0);
			shadow = new AugmentDefenseMeshLayer(root, "PieceShadow", settings.Shadow, 0);
			// 인물 그림 (정렬 0) 아래에 깔림
			floor = new AugmentDefenseMeshLayer(root, "FloorMarks", settings.Overlay, -1);
		}

		/// <summary>바닥에 까는 연출도 같은 장에 그림</summary>
		public AugmentDefenseMeshPen FloorPen => floor.Pen;
		public AugmentDefenseMeshPen ShadowPen => shadow.Pen;

		public void Dispose()
		{
			solid.Dispose();
			shadow.Dispose();
			floor.Dispose();
		}

		public void Clear()
		{
			solid.Pen.Clear();
			shadow.Pen.Clear();
			floor.Pen.Clear();
		}

		public void Apply()
		{
			solid.Apply();
			shadow.Apply();
			floor.Apply();
		}

		public void Draw(AugmentDefenseSession session)
		{
			AugmentDefenseRun run = session.Run;
			if (session.IsPlacing)
				DrawGrid(run.Field);

			foreach (AugmentDefenseTerrain terrain in run.Board.Terrains)
			{
				Color color = terrain == session.SelectedTerrain ? settings.Merge : settings.Terrain(terrain.Definition.Id);
				Block(run.Field, terrain.Plan, 0f, (float)terrain.Definition.Height, color);
			}

			foreach (AugmentDefenseUnit unit in run.Board.Units)
				DrawUnitBase(session, unit);

			AugmentDefenseUnit shown = session.SelectedUnit ?? session.MergeTarget;
			if (shown != null)
				DrawRange(run, shown.Definition, shown.Position);
			if (session.Plan != null)
				DrawGhost(session);
		}

		/// <summary>유닛이 서는 바닥의 높이. 한 유닛은 고른 높이에만 놓이므로 첫 칸이 전부를 대표</summary>
		public static float GroundHeight(AugmentDefenseRun run, AugmentDefensePlan plan) =>
			(float)(run.Board.TerrainAt(plan.Cells[0])?.Definition.Height ?? 0);

		private void DrawUnitBase(AugmentDefenseSession session, AugmentDefenseUnit unit)
		{
			float ground = GroundHeight(session.Run, unit.Plan);
			Color color = settings.UnitBase;
			// 자리를 고치는 동안 그림을 감추므로 받침이 속성 색으로 유닛을 대신함
			if (session.IsPlacing)
				color = settings.Family(unit.Definition.Family);
			if (unit == session.MergeTarget)
				color = settings.Merge;
			if (unit == session.HeldUnit)
				color = Color.Lerp(color, settings.UnitBase, 0.7f);
			Block(session.Run.Field, unit.Plan, ground, ground + settings.UnitBaseHeight, color);
		}

		private void DrawGrid(AugmentDefenseField field)
		{
			const float WIDTH = 0.02f;
			float level = settings.FloorLevels.z;
			Vector3 corner = settings.ToStage(field, new AugmentDefensePoint(0, field.Height));
			Vector2 size = new(-corner.x * 2f, -corner.z * 2f);
			float cell = (float)field.CellSize / settings.UnitsPerMeter;
			for (int column = 0; column <= field.Columns; column++)
				floor.Pen.Floor(new Rect(corner.x + (column * cell) - (WIDTH / 2f), corner.z, WIDTH, size.y), level, settings.GridLine);
			for (int row = 0; row <= field.Rows; row++)
				floor.Pen.Floor(new Rect(corner.x, corner.z + (row * cell) - (WIDTH / 2f), size.x, WIDTH), level, settings.GridLine);
		}

		private void DrawGhost(AugmentDefenseSession session)
		{
			AugmentDefenseField field = session.Run.Field;
			Color color = settings.Invalid;
			if (session.MergeTarget != null)
				color = settings.Merge;
			else if (session.CanDrop)
				color = settings.Valid;

			const float LIFT = 0.5f;
			float size = (float)field.CellSize / settings.UnitsPerMeter * 0.94f;
			foreach (AugmentDefenseCell cell in session.Plan.Cells)
			{
				Vector3 center = settings.ToStage(field, field.CenterOf(cell));
				floor.Pen.Floor(new Rect(center.x - (size / 2f), center.z - (size / 2f), size, size), LIFT, color);
			}
			if (session.HeldUnit != null && session.MergeTarget == null)
				DrawRange(session.Run, session.HeldUnit.Definition, session.Plan.Center);
		}

		private void DrawRange(AugmentDefenseRun run, AugmentDefenseUnitDefinition unit, AugmentDefensePoint center)
		{
			const int SIDES = 64;
			float radius = (float)run.Battle.RangeOf(unit) / settings.UnitsPerMeter;
			Color line = settings.Family(unit.Family);
			Color fill = line;
			fill.a = settings.RangeFillAlpha;
			Vector3 position = settings.ToStage(run.Field, center, settings.FloorLevels.z + 0.01f);
			floor.Pen.Disk(position, radius, SIDES, fill, fill);
			floor.Pen.Ring(position, radius - settings.RangeLineWidth, radius, SIDES, line, line);
		}

		// 맞닿은 칸 사이의 벽은 그리지 않아 조각 하나가 한 덩어리로 보임
		private void Block(AugmentDefenseField field, AugmentDefensePlan plan, float bottom, float top, Color color)
		{
			Func<Vector3, Color> shade = settings.Shade(color);
			float half = (float)field.CellSize / settings.UnitsPerMeter / 2f;
			foreach (AugmentDefenseCell cell in plan.Cells)
			{
				Vector3 center = settings.ToStage(field, field.CenterOf(cell));
				Bounds bounds = new(center + (Vector3.up * (bottom + top) / 2f), new Vector3(half * 2f, top - bottom, half * 2f));
				AugmentDefenseFieldView.CastShadow(shadow.Pen, settings, bounds, bottom);
				solid.Pen.Floor(new Rect(bounds.min.x, bounds.min.z, half * 2f, half * 2f), top, shade(Vector3.up));
				Side(plan, cell, -1, 0, bounds, Vector3.left, shade);
				Side(plan, cell, 1, 0, bounds, Vector3.right, shade);
				Side(plan, cell, 0, -1, bounds, Vector3.forward, shade);
				Side(plan, cell, 0, 1, bounds, Vector3.back, shade);
			}
		}

		private void Side(AugmentDefensePlan plan, AugmentDefenseCell cell, int columnStep, int rowStep, Bounds bounds, Vector3 normal, Func<Vector3, Color> shade)
		{
			if (plan.Covers(new AugmentDefenseCell(cell.Column + columnStep, cell.Row + rowStep)))
				return;
			Vector3 along = Vector3.Cross(Vector3.up, normal) * bounds.extents.x;
			Vector3 face = bounds.center + (normal * bounds.extents.x);
			Vector3 up = Vector3.up * bounds.extents.y;
			solid.Pen.Quad(face - along - up, face - along + up, face + along + up, face + along - up, shade(normal));
			solid.Pen.Line(face - along + up, face + along + up, settings.Ink);
			solid.Pen.Line(face - along - up, face + along - up, settings.Ink);
		}
	}
}
