using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>방에서 하는 손짓. 물건을 누르고, 끌어 옮기고, 보관함과 주고받음. 마우스와 손가락이 같은 길</summary>
	public sealed class RentDayHand
	{

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly RentDayHud hud;
		private readonly RentDayStage stage;
		private readonly Func<RentDaySession> sessionOf;
		private readonly Func<RentDayStep> stepOf;

		private RentDayActor held;
		private RentDayPiece benched;
		private VisualElement benchSlot;
		private int benchPointer;
		private Vector2 pressed;
		private bool isDragging;

		public RentDayHand(RoomGameContext context, RentDayContent content, RentDayHud hud, RentDayStage stage, Func<RentDaySession> sessionOf, Func<RentDayStep> stepOf)
		{
			this.context = context;
			this.content = content;
			this.hud = hud;
			this.stage = stage;
			this.sessionOf = sessionOf;
			this.stepOf = stepOf;
			hud.Field.RegisterCallback<PointerDownEvent>(Press);
			hud.Field.RegisterCallback<PointerMoveEvent>(Move);
			hud.Field.RegisterCallback<PointerUpEvent>(Release);
			hud.Field.RegisterCallback<PointerCaptureOutEvent>(_ => DropHeld(null));
		}

		/// <summary>끌기가 시작되거나 놓은 뒤. 카드와 칸을 다시 그릴 때</summary>
		public event Action Changed = delegate { };

		/// <summary>방 안에서 물건을 다 옮긴 뒤</summary>
		public event Action<RentDayActionResult> Moved = delegate { };

		/// <summary>고른 물건을 이 칸에</summary>
		public event Action<RentDayPiece, int> PlaceAsked = delegate { };

		/// <summary>보관함의 것을 살짝 누름. 놓을 칸을 고르러 감</summary>
		public event Action<RentDayPiece> PlaceStarted = delegate { };

		/// <summary>정산이 도는 중에 누름</summary>
		public event Action Hurried = delegate { };

		public int Aimed { get; private set; } = RentDayFloor.NO_CELL;
		public bool IsDragging => isDragging;

		/// <summary>지금 끌고 있는 것</summary>
		public RentDayPiece Dragged => isDragging == false ? null : held != null ? held.Piece : benched;

		private static Camera View => ViewCameraResolver.Current;

		public void Clear()
		{
			Aimed = RentDayFloor.NO_CELL;
			DropHeld(null);
			DropBenched(null);
		}

		/// <summary>보관함 칸을 누름. 끌면 방으로 옮기고, 그냥 떼면 놓을 칸 고르기</summary>
		public void GrabFromBench(RentDayPiece piece, VisualElement slot, PointerDownEvent input)
		{
			if (stepOf() != RentDayStep.Choose && stepOf() != RentDayStep.Place)
				return;
			if (benched != null || held != null)
				return;
			benched = piece;
			benchSlot = slot;
			benchPointer = input.pointerId;
			pressed = input.position;
			slot.RegisterCallback<PointerMoveEvent>(MoveBenched);
			slot.RegisterCallback<PointerUpEvent>(ReleaseBenched);
			slot.RegisterCallback<PointerCaptureOutEvent>(LoseBenched);
			slot.CapturePointer(input.pointerId);
			input.StopPropagation();
		}

		private Ray RayAt(Vector2 panelPosition) => RoomHudKit.RayFrom(hud.Field, panelPosition, View);

		private int CellAt(Vector2 panelPosition, bool isFloorOnly)
		{
			Ray ray = RayAt(panelPosition);
			if (isFloorOnly == false && stage.TryPick(ray, out RentDayActor actor))
				return actor.Cell;
			int cell = stage.Floor.CellAt(stage.PointOnFloor(ray));
			return sessionOf().Room.IsOpen(cell) ? cell : RentDayFloor.NO_CELL;
		}

		private void Aim(int cell)
		{
			if (cell == Aimed)
				return;
			Aimed = cell;
			Changed();
		}

		private void Press(PointerDownEvent input)
		{
			RentDayStep step = stepOf();
			if (step == RentDayStep.Menu || step == RentDayStep.Over)
				return;
			if (step == RentDayStep.Place)
			{
				int cell = CellAt(input.position, false);
				if (cell >= 0)
					PlaceAsked(null, cell);
				return;
			}
			hud.Tip.Hide();
			if (step != RentDayStep.Choose)
			{
				Hurried();
				return;
			}
			if (stage.TryPick(RayAt(input.position), out RentDayActor actor) == false)
				return;
			actor.Hop = 1f;
			actor.Squash = 1f;
			UiSfx.Play(UiSfxEvent.FocusMove);
			RentDaySession session = sessionOf();
			bool canMove = session.Mode.PlacesByHand;
			bool hasButtons = canMove && actor.Piece.Kind != RentDayItemKind.Me;
			ShowTip(actor, input.position, hasButtons);
			if (hasButtons)
				hud.Tip.AddPieceButtons(session, actor.Piece);
			if (canMove == false)
				return;
			held = actor;
			pressed = input.position;
			hud.Field.CapturePointer(input.pointerId);
		}

		private void Move(PointerMoveEvent input)
		{
			Vector2 position = input.position;
			if (stepOf() == RentDayStep.Place)
			{
				Aim(CellAt(position, false));
				return;
			}
			if (stepOf() != RentDayStep.Choose || benched != null)
				return;
			if (held == null)
			{
				if (input.pointerType == UnityEngine.UIElements.PointerType.mouse && hud.Tip.IsPinned == false)
					Hover(position);
				return;
			}
			if (isDragging == false && Vector2.Distance(position, pressed) < context.Settings.RentDayLook.DragDistance)
				return;
			if (isDragging == false)
			{
				isDragging = true;
				held.IsHeld = true;
				hud.Tip.Hide();
				Changed();
			}
			held.Root.localPosition = stage.PointOnFloor(RayAt(position)) + (Vector3.up * context.Settings.RentDayLook.HeldHeight);
			Aim(CellAt(position, true));
		}

		private void Hover(Vector2 position)
		{
			if (stage.TryPick(RayAt(position), out RentDayActor actor) == false)
			{
				hud.Tip.Hide();
				return;
			}
			if (hud.Tip.Subject != actor.Piece)
				ShowTip(actor, position, false);
		}

		private void ShowTip(RentDayActor actor, Vector2 position, bool isPinned)
		{
			RentDaySession session = sessionOf();
			hud.Tip.ShowItem(session, actor.Piece, actor.Piece.Grown, position, isPinned);
			if (actor.Settled != null && actor.Settled.IsGone == false && actor.Settled.Log.Count > 0)
				hud.Tip.AddYesterday(actor.Settled, session.IsFight);
		}

		private void Release(PointerUpEvent input)
		{
			DropHeld(input.position);
			if (hud.Field.HasPointerCapture(input.pointerId))
				hud.Field.ReleasePointer(input.pointerId);
		}

		/// <summary>자리가 없으면 (손짓이 끊김) 제자리로</summary>
		private void DropHeld(Vector2? position)
		{
			if (held == null)
				return;
			RentDayPiece piece = held.Piece;
			bool wasDragging = isDragging;
			int cell = Aimed;
			held.IsHeld = false;
			held.Root.localPosition = held.Position;
			held = null;
			isDragging = false;
			Aimed = RentDayFloor.NO_CELL;
			if (wasDragging == false)
				return;
			RentDayActionResult result = RentDayActionResult.NotNow;
			if (position.HasValue && hud.Bench.Contains(position.Value))
			{
				result = sessionOf().Store(piece);
				if (piece.Kind == RentDayItemKind.Me)
					hud.Banner.Announce("나는 못 넣는다");
			}
			else if (position.HasValue && cell >= 0 && cell != piece.Place)
				result = sessionOf().Place(piece, cell);
			Moved(result);
		}

		private void MoveBenched(PointerMoveEvent input)
		{
			Vector2 position = input.position;
			if (benched == null || (isDragging == false && Vector2.Distance(position, pressed) < context.Settings.RentDayLook.DragDistance))
				return;
			if (isDragging == false)
			{
				isDragging = true;
				hud.Tip.Hide();
				hud.ShowGhost(context.Icons.Get($"item/{content.Item(benched.Kind).Art}"));
				Changed();
			}
			hud.MoveGhost(position);
			Aim(hud.Bench.Contains(position) ? RentDayFloor.NO_CELL : CellAt(position, true));
		}

		private void ReleaseBenched(PointerUpEvent input) => DropBenched(input.position);
		private void LoseBenched(PointerCaptureOutEvent input) => DropBenched(null);

		private void DropBenched(Vector2? position)
		{
			if (benched == null)
				return;
			RentDayPiece piece = benched;
			VisualElement slot = benchSlot;
			bool wasDragging = isDragging;
			int cell = Aimed;
			benched = null;
			benchSlot = null;
			isDragging = false;
			Aimed = RentDayFloor.NO_CELL;
			hud.HideGhost();
			slot.UnregisterCallback<PointerMoveEvent>(MoveBenched);
			slot.UnregisterCallback<PointerUpEvent>(ReleaseBenched);
			slot.UnregisterCallback<PointerCaptureOutEvent>(LoseBenched);
			if (slot.HasPointerCapture(benchPointer))
				slot.ReleasePointer(benchPointer);

			if (position.HasValue && wasDragging == false)
				PlaceStarted(piece);
			else if (position.HasValue && cell >= 0)
				PlaceAsked(piece, cell);
			else if (wasDragging)
				Moved(RentDayActionResult.NotNow);
		}
	}
}
