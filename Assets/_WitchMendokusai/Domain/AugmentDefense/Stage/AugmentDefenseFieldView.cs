using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>움직이지 않는 안뜰. 바닥돌, 길, 바위, 결계 문과 둘레 건물. 판을 새로 시작해도 그대로 씀</summary>
	public sealed class AugmentDefenseFieldView
	{
		private readonly AugmentDefenseSettings settings;
		private readonly AugmentDefenseField field;
		private readonly AugmentDefenseMeshLayer solid;
		private readonly AugmentDefenseMeshLayer shadow;

		public AugmentDefenseFieldView(Transform root, AugmentDefenseSettings settings, AugmentDefenseField field)
		{
			this.settings = settings;
			this.field = field;
			solid = new AugmentDefenseMeshLayer(root, "Courtyard", settings.Solid, 0);
			shadow = new AugmentDefenseMeshLayer(root, "CourtyardShadow", settings.Shadow, 0);
			DrawGround();
			DrawRoad();
			DrawObstacles();
			DrawGate();
			foreach (AugmentDefenseCourtyardBlock block in AugmentDefenseContentLoader.LoadCourtyard(settings.Courtyard))
				DrawBlock(block);
			solid.Apply();
			shadow.Apply();
		}

		public void Dispose()
		{
			solid.Dispose();
			shadow.Dispose();
		}

		/// <summary>상자 하나가 바닥에 드리우는 그림자. 해 반대쪽으로 민 윗면과 밑면을 감싼 육각형</summary>
		public static void CastShadow(AugmentDefenseMeshPen pen, AugmentDefenseSettings settings, Bounds bounds, float ground = 0f)
		{
			Vector3 sun = settings.SunDirection;
			Vector3 low = bounds.min;
			Vector3 high = bounds.max;
			Vector3 slope = new(-sun.x / sun.y, 0f, -sun.z / sun.y);
			Vector3 near = slope * (low.y - ground);
			Vector3 far = slope * (high.y - ground);
			Vector3 Ground(float x, float z) => new(x, ground + settings.FloorLevels.z, z);
			pen.Fan(settings.ShadowColor,
				Ground(low.x, low.z) + near, Ground(high.x, low.z) + near, Ground(high.x, low.z) + far,
				Ground(high.x, high.z) + far, Ground(low.x, high.z) + far, Ground(low.x, high.z) + near);
		}

		private void DrawGround()
		{
			Vector2 ground = settings.GroundSize;
			Vector2 paver = settings.PaverSize;
			Vector2 tile = paver - (Vector2.one * settings.PaverGap);
			solid.Pen.Floor(new Rect(-ground / 2f, ground), 0f, settings.Grout);
			int rows = Mathf.CeilToInt(ground.y / paver.y);
			int columns = Mathf.CeilToInt(ground.x / paver.x);
			for (int row = 0; row < rows; row++)
			{
				// 벽돌처럼 줄마다 반 장씩 어긋남
				float shift = row % 2 * 0.5f;
				for (int column = 0; column < columns; column++)
				{
					Vector2 corner = (-ground / 2f) + new Vector2((column + shift) * paver.x, row * paver.y);
					Color color = settings.Pavers[(column + (row * 2)) % settings.Pavers.Count];
					solid.Pen.Floor(new Rect(corner, tile), settings.FloorLevels.x, color);
				}
			}
		}

		private void DrawRoad()
		{
			float size = (float)field.CellSize / settings.UnitsPerMeter;
			float edge = settings.RoadEdgeWidth;
			foreach (AugmentDefenseCell cell in field.RoadCells)
			{
				Vector3 center = settings.ToStage(field, field.CenterOf(cell));
				Rect area = new(center.x - (size / 2f), center.z - (size / 2f), size, size);
				solid.Pen.Floor(area, settings.FloorLevels.y, settings.Road);
				DrawRoadEdge(cell, -1, 0, new Rect(area.xMin - edge, area.yMin - edge, edge, size + (edge * 2f)));
				DrawRoadEdge(cell, 1, 0, new Rect(area.xMax, area.yMin - edge, edge, size + (edge * 2f)));
				DrawRoadEdge(cell, 0, -1, new Rect(area.xMin - edge, area.yMax, size + (edge * 2f), edge));
				DrawRoadEdge(cell, 0, 1, new Rect(area.xMin - edge, area.yMin - edge, size + (edge * 2f), edge));
			}
		}

		private void DrawRoadEdge(AugmentDefenseCell cell, int columnStep, int rowStep, Rect area)
		{
			// 전장 밖으로 이어지는 쪽 (들어오는 길, 결계) 은 트여 있음
			AugmentDefenseCell beside = new(cell.Column + columnStep, cell.Row + rowStep);
			if (field.Contains(beside) == false || field.IsRoad(beside))
				return;
			Bounds bounds = new();
			bounds.SetMinMax(new Vector3(area.xMin, 0f, area.yMin), new Vector3(area.xMax, settings.FloorLevels.y * 2f, area.yMax));
			solid.Pen.Box(bounds, settings.Shade(settings.RoadEdge));
		}

		private void DrawObstacles()
		{
			foreach (AugmentDefenseObstacle obstacle in field.Obstacles)
			{
				Vector3 center = settings.ToStage(field, new AugmentDefensePoint(obstacle.X, obstacle.Y));
				float width = (float)obstacle.Radius / settings.UnitsPerMeter * 1.5f;
				float height = settings.ObstacleHeight;
				DrawBox(new Bounds(center + (Vector3.up * height / 2f), new Vector3(width, height, width)), settings.Tone(AugmentDefenseTone.Cap), true);
				DrawBox(new Bounds(center + (Vector3.up * height), new Vector3(width * 0.8f, height * 0.3f, width * 0.8f)), settings.Tone(AugmentDefenseTone.Moss), true);
			}
		}

		// 길 끝의 결계 문. 여덟모 받침, 세운 고리, 가운데 보석
		private void DrawGate()
		{
			const int SIDES = 28;
			const float INNER = 0.78f;
			Vector3 center = settings.ToStage(field, field.Exit) + (Vector3.forward * settings.GateInset);
			float radius = settings.GateRadius;
			solid.Pen.Prism(center, radius * 1.3f, radius * 1.05f, radius * 0.45f, 8, settings.Shade(settings.GateStone));
			CastShadow(shadow.Pen, settings, new Bounds(center + (Vector3.up * radius), new Vector3(radius * 1.6f, radius * 2f, radius * 0.4f)));

			Vector3 middle = center + (Vector3.up * radius * 1.35f);
			Vector3 depth = Vector3.forward * radius * 0.12f;
			Func<Vector3, Color> shade = settings.Shade(settings.GateRing);
			for (int i = 0; i < SIDES; i++)
			{
				Vector3 here = Upright(i, SIDES) * radius;
				Vector3 next = Upright(i + 1, SIDES) * radius;
				solid.Pen.Quad(middle + here - depth, middle + next - depth, middle + (next * INNER) - depth, middle + (here * INNER) - depth, shade(Vector3.up));
				solid.Pen.Quad(middle + here - depth, middle + here + depth, middle + next + depth, middle + next - depth, shade(here.normalized));
				solid.Pen.Quad(middle + (here * INNER) - depth, middle + (here * INNER) + depth, middle + (next * INNER) + depth, middle + (next * INNER) - depth, shade(-here.normalized));
				solid.Pen.Line(middle + here - depth, middle + next - depth, settings.Ink);
			}
			solid.Pen.Gem(middle, radius * 0.3f, radius * 0.42f, settings.Shade(settings.GateCore));
		}

		private static Vector3 Upright(int index, int sides)
		{
			float angle = Mathf.PI * 2f * index / sides;
			return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
		}

		private void DrawBlock(AugmentDefenseCourtyardBlock block)
		{
			Vector3 center = new(block.Center[0], block.Center[1], block.Center[2]);
			Vector3 size = new(block.Size[0], block.Size[1], block.Size[2]);
			Color color = settings.Tone(block.Tone);
			if (block.Shape == AugmentDefenseCourtyardShape.Gable)
				solid.Pen.Gable(center, size, settings.Shade(color), settings.Ink);
			else
				DrawBox(new Bounds(center, size), color, block.Outline);
		}

		private void DrawBox(Bounds bounds, Color color, bool hasOutline)
		{
			solid.Pen.Box(bounds, settings.Shade(color), hasOutline ? settings.Ink : null);
			CastShadow(shadow.Pen, settings, bounds);
		}
	}
}
