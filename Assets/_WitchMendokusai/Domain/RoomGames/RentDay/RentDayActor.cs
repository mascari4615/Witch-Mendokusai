using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>방에 놓인 물건 하나의 몸. 떨어지고, 튀고, 찌그러지고, 먹히고, 사라짐</summary>
	public sealed class RentDayActor
	{
		private const float FALL_SECONDS = 0.3f;
		private const float SQUASH_SIZE = 0.2f;
		private const float LEVEL_SIZE = 0.17f;
		private const int BIGGEST_LEVEL = 4;
		private const int LAST_PAD = 5;
		private const float ROBOT_TURN = 46f;
		private const float ROULETTE_TURN = 800f;

		private enum Leaving
		{
			None = 0,
			Shrinking = 1,
			Swallowed = 2,
		}

		private readonly RentDayLook look;
		private readonly RoomModel body;
		private readonly Transform roulette;
		private Leaving leaving;
		private float leavingProgress;
		private RentDayActor swallower;
		private float fall;
		private float lying;

		public RentDayActor(RentDayLook look, RoomModelLibrary models, Transform parent, string art, RentDayPiece piece, int cell, Vector3 position, float delay)
		{
			this.look = look;
			Piece = piece;
			Cell = cell;
			Position = position;
			fall = -delay;
			Root = new GameObject($"Actor_{art}").transform;
			Root.SetParent(parent, false);
			Root.localPosition = position + (Vector3.up * look.FallHeight);
			body = models.Create($"item/{art}", Root);
			body.Root.localScale = Vector3.one * (1f + (Mathf.Min(piece.Level - 1, BIGGEST_LEVEL - 1) * LEVEL_SIZE));
			if (piece.Level > 1)
			{
				models.Create($"item-level/{Mathf.Min(piece.Level, LAST_PAD)}", Root);
				body.Root.localPosition = Vector3.up * look.PadHeight;
			}
			body.TryGetNode("spin", out roulette);
		}

		public RentDayPiece Piece { get; }
		public Transform Root { get; }
		public int Cell { get; private set; }
		public Vector3 Position { get; private set; }
		public RoomLabel Label { get; set; }

		/// <summary>지난 정산에서 이 물건이 받은 셈. 아직 없으면 null</summary>
		public RentDayCell Settled { get; set; }
		public float Hop { get; set; }
		public float Squash { get; set; }
		public bool IsLying { get; set; }

		/// <summary>손에 들려 있음. 자리는 드는 쪽이 정함</summary>
		public bool IsHeld { get; set; }
		public bool HasLanded { get; private set; }
		public bool IsLeaving => leaving != Leaving.None;
		public bool IsGone { get; private set; }

		public void MoveTo(int cell, Vector3 position)
		{
			if (Cell == cell && IsHeld == false)
				return;
			Cell = cell;
			Position = position;
			Root.localPosition = position;
			HasLanded = true;
			Hop = 0.6f;
			Squash = 1f;
		}

		public void Shrink()
		{
			if (IsLeaving == false)
				leaving = Leaving.Shrinking;
		}

		public void SwallowInto(RentDayActor other)
		{
			leaving = Leaving.Swallowed;
			swallower = other;
		}

		/// <summary>막 바닥에 닿았으면 참</summary>
		public bool Tick(float seconds, bool isSpinning)
		{
			if (IsLeaving)
			{
				TickLeaving(seconds);
				return false;
			}
			if (IsHeld)
				return false;

			bool hasJustLanded = TickFall(seconds);
			Hop = Mathf.Max(0f, Hop - (seconds * 3.4f));
			Squash = Mathf.Max(0f, Squash - (seconds * 4f));
			if (HasLanded)
				Root.localPosition = Position + (Vector3.up * (Mathf.Sin(Hop * Mathf.PI) * look.HopHeight));
			float squash = Mathf.Sin(Squash * Mathf.PI * 2f) * SQUASH_SIZE * Mathf.Min(1f, Squash);
			Root.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
			lying += ((IsLying ? look.LyingAngle : 0f) - lying) * Mathf.Min(1f, seconds * 9f);
			Root.localRotation = Quaternion.Euler(0f, 0f, lying);
			if (Piece.Kind == RentDayItemKind.RobotCleaner)
				body.Root.Rotate(0f, -ROBOT_TURN * seconds, 0f, Space.Self);
			if (roulette != null && (isSpinning || Hop > 0f))
				roulette.Rotate(0f, ROULETTE_TURN * seconds, 0f, Space.Self);
			return hasJustLanded;
		}

		public void Destroy()
		{
			IsGone = true;
			Object.Destroy(Root.gameObject);
		}

		private bool TickFall(float seconds)
		{
			if (HasLanded)
				return false;
			fall += seconds;
			if (fall <= 0f)
				return false;
			float progress = Mathf.Min(1f, fall / FALL_SECONDS);
			Root.localPosition = Position + (Vector3.up * (look.FallHeight * (1f - (progress * progress))));
			if (progress < 1f)
				return false;
			HasLanded = true;
			Squash = 1.3f;
			return true;
		}

		private void TickLeaving(float seconds)
		{
			leavingProgress += seconds * 4.5f;
			float progress = Mathf.Min(1f, leavingProgress);
			if (leaving == Leaving.Swallowed)
			{
				Vector3 lift = Vector3.up * ((Mathf.Sin(progress * Mathf.PI) * 1.6f) + (progress * 0.8f));
				Root.localPosition = Vector3.Lerp(Position, swallower.Position, progress) + lift;
			}
			Root.localScale = Vector3.one * Mathf.Max(0.01f, 1f - progress);
			if (progress >= 1f)
				Destroy();
		}
	}
}
