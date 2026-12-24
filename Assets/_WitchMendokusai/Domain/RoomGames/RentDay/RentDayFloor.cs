using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>바닥의 칸. 못 쓰는 칸, 놓을 수 있는 칸, 가리키는 칸과 그 이웃, 물건이 때리는 곳</summary>
	public sealed class RentDayFloor
	{
		public const float CELL = 1.95f;
		public const int NO_CELL = -1;
		private const float FIRST_X = -3.9f;
		private const float FIRST_Z = 2.85f;
		private const float TILE = 1.86f;
		private const float BEAM_LENGTH = 40f;
		private const float RING_WIDTH = 0.09f;

		private static readonly Color LOCKED = new(0.12f, 0.16f, 0.2f, 0.78f);
		private static readonly Color FREE = new(0.56f, 0.89f, 0.84f, 0.38f);
		private static readonly Color TAKEN = new(1f, 0.5f, 0.56f, 0.3f);
		private static readonly Color NEAR = new(1f, 1f, 1f, 0.42f);
		private static readonly Color HERE = new(0.56f, 0.89f, 0.84f, 0.9f);
		private static readonly Color REACH = new(1f, 0.82f, 0.29f, 0.3f);
		private static readonly Color REACH_EDGE = new(1f, 0.82f, 0.29f, 0.95f);

		private readonly List<MeshRenderer> tiles = new();
		private readonly RentDayLook look;
		private readonly Transform reach;
		private readonly Transform beams;
		private readonly Dictionary<RentDayStyleKind, Transform> discs = new();
		private readonly int columns;
		private readonly int rows;

		public RentDayFloor(RentDayLook look, Transform parent, RoomShapes shapes, Material overlay, RentDayContent content)
		{
			this.look = look;
			columns = content.Rules.Columns;
			rows = content.Rules.Rows;
			for (int cell = 0; cell < content.Rules.CellCount; cell++)
			{
				MeshRenderer tile = RoomShapes.AddRenderer(parent, shapes.Plate, overlay);
				tile.transform.localPosition = PositionOf(cell) + (Vector3.up * look.TileHeight);
				tile.transform.localScale = Vector3.one * TILE;
				tiles.Add(tile);
			}

			reach = new GameObject("Reach").transform;
			reach.SetParent(parent, false);
			beams = new GameObject("Beams").transform;
			beams.SetParent(reach, false);
			AddReach(beams, shapes.Plate, overlay, new Vector3(BEAM_LENGTH, 1f, TILE), REACH);
			AddReach(beams, shapes.Plate, overlay, new Vector3(TILE, 1f, BEAM_LENGTH), REACH);
			foreach (RentDayStyleDefinition style in content.Styles)
			{
				if (style.Reach <= 0d)
					continue;
				float radius = (float)style.Reach * CELL;
				Transform disc = new GameObject($"Reach_{style.Kind}").transform;
				disc.SetParent(reach, false);
				AddReach(disc, shapes.Disc, overlay, Vector3.one * radius, REACH);
				AddReach(disc, shapes.Ring(1f - (RING_WIDTH / radius)), overlay, Vector3.one * radius, REACH_EDGE);
				discs.Add(style.Kind, disc);
			}
			HideReach();
		}

		public static float ToX(double column) => FIRST_X + ((float)column * CELL);
		public static float ToZ(double row) => FIRST_Z - ((float)row * CELL);

		public Vector3 PositionOf(int cell) => new(ToX(cell % columns), 0f, ToZ(cell / columns));

		/// <summary>무대 기준 바닥 위 한 점이 든 칸. 방 밖이면 NO_CELL</summary>
		public int CellAt(Vector3 point)
		{
			int column = Mathf.RoundToInt((point.x - FIRST_X) / CELL);
			int row = Mathf.RoundToInt((FIRST_Z - point.z) / CELL);
			return column >= 0 && column < columns && row >= 0 && row < rows ? (row * columns) + column : NO_CELL;
		}

		/// <summary>aimed 는 가리키는 칸, held 는 손에 든 것 (제 칸은 빈 칸으로 침)</summary>
		public void Paint(RentDaySession session, bool isPlacing, int aimed, RentDayPiece held)
		{
			for (int cell = 0; cell < tiles.Count; cell++)
			{
				bool isOpen = session.Room.IsOpen(cell);
				tiles[cell].gameObject.SetActive(isOpen == false || isPlacing);
				Color color = LOCKED;
				if (isOpen)
				{
					int here = cell;
					if (cell == aimed)
						color = HERE;
					else if (aimed >= 0 && session.Room.IsNear(cell, aimed))
						color = NEAR;
					else
						color = session.Run.Pieces.Exists(piece => piece.Place == here && piece != held) ? TAKEN : FREE;
				}
				RoomModel.Tint(tiles[cell], color);
			}
		}

		public void ShowReach(int cell, RentDayStyleKind style)
		{
			reach.gameObject.SetActive(true);
			reach.localPosition = PositionOf(cell) + (Vector3.up * look.ReachHeight);
			beams.gameObject.SetActive(style == RentDayStyleKind.Beam);
			foreach (KeyValuePair<RentDayStyleKind, Transform> disc in discs)
				disc.Value.gameObject.SetActive(disc.Key == style);
		}

		public void HideReach() => reach.gameObject.SetActive(false);

		private static void AddReach(Transform parent, Mesh mesh, Material material, Vector3 size, Color color)
		{
			MeshRenderer renderer = RoomShapes.AddRenderer(parent, mesh, material);
			renderer.transform.localScale = size;
			RoomModel.Tint(renderer, color);
		}
	}
}
