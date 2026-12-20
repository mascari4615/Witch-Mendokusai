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
			DrawEntry();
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
				// 바깥으로 꺾이는 모서리에서만 선을 테두리 굵기만큼 늘림. 다 늘리면 안으로 꺾이는 곳에서 길 위로 삐져나옴
				float left = IsCurb(cell, -1, 0) ? edge : 0f;
				float right = IsCurb(cell, 1, 0) ? edge : 0f;
				float back = IsCurb(cell, 0, -1) ? edge : 0f;
				float front = IsCurb(cell, 0, 1) ? edge : 0f;
				DrawRoadEdge(left, new Rect(area.xMin - edge, area.yMin - front, edge, size + front + back));
				DrawRoadEdge(right, new Rect(area.xMax, area.yMin - front, edge, size + front + back));
				DrawRoadEdge(back, new Rect(area.xMin - left, area.yMax, size + left + right, edge));
				DrawRoadEdge(front, new Rect(area.xMin - left, area.yMin - edge, size + left + right, edge));
			}
		}

		// 적이 들어오는 쪽. 길 첫머리에 나아가는 방향으로 누운 화살표, 안으로 갈수록 작아짐
		private void DrawEntry()
		{
			Vector3 start = settings.ToStage(field, field.Path[0]);
			Vector3 forward = (settings.ToStage(field, field.Path[1]) - start).normalized;
			Vector3 side = Vector3.Cross(Vector3.up, forward);
			float height = (settings.FloorLevels.y + settings.FloorLevels.z) / 2f;
			// 길의 첫 점은 전장 밖이라 화살표는 길이 보이기 시작하는 자리부터
			float edge = (-(float)field.Width / 2f / settings.UnitsPerMeter) - start.x;
			float stride = settings.EntryMarkSize.y;
			for (int i = 0; i < settings.EntryMarkCount; i++)
			{
				float size = settings.EntryMarkSize.x * (1f - (0.2f * i));
				Vector3 tip = start + (forward * (Mathf.Abs(edge) + (stride * (i + 1)))) + (Vector3.up * height);
				Vector3 thickness = forward * size * 0.45f;
				foreach (float direction in new[] { -1f, 1f })
				{
					Vector3 wing = tip - (forward * size * 0.6f) + (side * size * 0.75f * direction);
					solid.Pen.Quad(tip, wing, wing - thickness, tip - thickness, settings.EntryMark);
				}
			}
		}

		// 전장 밖으로 이어지는 쪽 (들어오는 길, 결계) 은 트여 있음
		private bool IsCurb(AugmentDefenseCell cell, int columnStep, int rowStep)
		{
			AugmentDefenseCell beside = new(cell.Column + columnStep, cell.Row + rowStep);
			return field.Contains(beside) && field.IsRoad(beside) == false;
		}

		private void DrawRoadEdge(float width, Rect area)
		{
			if (width <= 0f)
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

		// 길 끝의 결계. 여덟모 받침 위에 눕힌 고리와 가운데 보석. 배치할 때 바로 위에서 보므로 어느 각도에서든 같은 모양이게 눕힘
		private void DrawGate()
		{
			const int SIDES = 28;
			const float INNER = 0.78f;
			Vector3 center = settings.ToStage(field, field.Exit) + (Vector3.forward * settings.GateInset);
			float radius = settings.GateRadius;
			solid.Pen.Prism(center, radius * 1.3f, radius * 1.05f, radius * 0.45f, 8, settings.Shade(settings.GateStone));
			CastShadow(shadow.Pen, settings, new Bounds(center + (Vector3.up * radius * 0.4f), new Vector3(radius * 1.8f, radius * 0.8f, radius * 1.8f)));

			Vector3 rim = center + (Vector3.up * radius * 0.8f);
			Vector3 depth = Vector3.up * radius * 0.35f;
			Func<Vector3, Color> shade = settings.Shade(settings.GateRing);
			for (int i = 0; i < SIDES; i++)
			{
				Vector3 here = AugmentDefenseMeshPen.Direction(Mathf.PI * 2f * i / SIDES) * radius;
				Vector3 next = AugmentDefenseMeshPen.Direction(Mathf.PI * 2f * (i + 1) / SIDES) * radius;
				solid.Pen.Quad(rim + here, rim + next, rim + (next * INNER), rim + (here * INNER), shade(Vector3.up));
				solid.Pen.Quad(rim + here, rim + here - depth, rim + next - depth, rim + next, shade(here.normalized));
				solid.Pen.Quad(rim + (here * INNER), rim + (here * INNER) - depth, rim + (next * INNER) - depth, rim + (next * INNER), shade(-here.normalized));
				solid.Pen.Line(rim + here, rim + next, settings.Ink);
				solid.Pen.Line(rim + (here * INNER), rim + (next * INNER), settings.Ink);
			}
			solid.Pen.Gem(rim + (Vector3.up * radius * 0.2f), radius * 0.36f, radius * 0.5f, settings.Shade(settings.GateCore));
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
