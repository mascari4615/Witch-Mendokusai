using System;

namespace WitchMendokusai
{
	/// <summary>판에서 화면과 소리가 따라야 할 순간</summary>
	public enum AugmentDefenseNotice
	{
		RoundStarted = 0,
		RoundCleared = 1,
		Won = 2,
		Lost = 3,
		Bought = 4,
		Rerolled = 5,
		Placed = 6,
		Merged = 7,
		Sold = 8,
		TerrainRemoved = 9,
		Refused = 10,
		Chosen = 11,
		Returned = 12,
	}

	/// <summary>
	/// 한 판을 만지는 손. 무엇을 들었고 어디를 가리키고 무엇을 골랐나, 시간이 얼마나 빠른가.
	/// 규칙의 허락은 <see cref="AugmentDefenseRun"/>, 여기는 그 명령을 어떤 순서로 부르는지만 앎. 엔진을 모르므로 시험이 그대로 돌림
	/// </summary>
	public sealed class AugmentDefenseSession
	{
		// 탭을 떠났다 온 긴 프레임이 전투를 몰아 돌리지 않게
		private const int LONGEST_FRAME_STEPS = 8;

		public AugmentDefenseSession(AugmentDefenseContent content, int seed, int maxSpeed)
		{
			Run = new AugmentDefenseRun(content, seed);
			MaxSpeed = maxSpeed;
		}

		public event Action<AugmentDefenseNotice> Noticed = delegate { };

		public AugmentDefenseRun Run { get; }
		public int MaxSpeed { get; }
		public int Speed { get; private set; } = 1;
		public bool IsPaused { get; private set; }

		/// <summary>위에서 내려다보며 자리를 고치는 상태. 하나 놓아도 이어짐</summary>
		public bool IsEditing { get; private set; }

		/// <summary>들고 있는 유닛. 새로 영입했거나 옮기는 중</summary>
		public AugmentDefenseUnit HeldUnit { get; private set; }
		public AugmentDefenseTerrainDefinition HeldTerrain { get; private set; }
		public bool IsHolding => HeldUnit != null || HeldTerrain != null;
		public bool IsPlacing => IsEditing || IsHolding;
		public int Rotation { get; private set; }

		/// <summary>지금 가리키는 자리에 놓으면 생길 모습. 들지 않았거나 아직 가리키지 않았으면 null</summary>
		public AugmentDefensePlan Plan { get; private set; }
		public AugmentDefensePlacementFailure Failure { get; private set; }
		/// <summary>든 유닛을 합칠 수 있는 상대를 가리키는 중</summary>
		public AugmentDefenseUnit MergeTarget { get; private set; }
		public bool CanDrop => Plan != null && (MergeTarget != null || Failure == AugmentDefensePlacementFailure.None);

		public AugmentDefenseUnit SelectedUnit { get; private set; }
		public AugmentDefenseTerrain SelectedTerrain { get; private set; }

		/// <summary>실제로 흐른 시간을 배속만큼 전투에 넘김. 잘게 나눠 화면 속도와 결과를 떼어 놓음</summary>
		public void Advance(double elapsed)
		{
			if (IsPaused || Run.Phase != AugmentDefensePhase.Wave)
				return;

			double step = Run.Content.Rules.MaxStep;
			double left = Math.Min(elapsed, step * LONGEST_FRAME_STEPS) * Speed;
			while (left > 0 && Run.Phase == AugmentDefensePhase.Wave)
			{
				Run.Step(Math.Min(left, step));
				left -= step;
			}
			if (Run.Phase != AugmentDefensePhase.Wave)
				FinishRound();
		}

		public void TogglePause() => IsPaused = IsPaused == false;
		public void SetPaused(bool isPaused) => IsPaused = isPaused;
		public void CycleSpeed() => Speed = (Speed % MaxSpeed) + 1;

		public bool TryStartWave()
		{
			if (Run.TryStartWave() == false)
				return Refuse();
			LetGo();
			IsEditing = false;
			IsPaused = false;
			ClearSelection();
			Noticed(AugmentDefenseNotice.RoundStarted);
			return true;
		}

		public bool TryBuy(int index)
		{
			if (Run.Pending == null && IsHolding)
				LetGo();
			if (Run.TryBuy(index) == false)
				return Refuse();
			Hold(Run.Pending);
			Noticed(AugmentDefenseNotice.Bought);
			return true;
		}

		public bool TryReroll()
		{
			if (Run.TryReroll() == false)
				return Refuse();
			Noticed(AugmentDefenseNotice.Rerolled);
			return true;
		}

		public bool TryChooseAugment(AugmentDefenseAugmentKind kind)
		{
			if (Run.TryChooseAugment(kind) == false)
				return Refuse();
			Noticed(AugmentDefenseNotice.Chosen);
			return true;
		}

		public bool TryChooseReward(int index)
		{
			if (Run.TryChooseReward(index) == false)
				return Refuse();
			if (Run.Pending != null)
				Hold(Run.Pending);
			Noticed(AugmentDefenseNotice.Chosen);
			return true;
		}

		public void ToggleEditing()
		{
			if (Run.Pending != null)
				return;
			LetGo();
			ClearSelection();
			IsEditing = IsEditing == false && Run.Phase == AugmentDefensePhase.Build;
		}

		/// <summary>놓인 유닛을 다시 듦. 전투 중에는 남은 재배치가 있을 때만</summary>
		public bool TryPickUp(AugmentDefenseUnit unit)
		{
			bool isAllowed = Run.Phase == AugmentDefensePhase.Build || (Run.Phase == AugmentDefensePhase.Wave && Run.RepositionsLeft > 0);
			if (isAllowed == false || Run.Pending != null)
				return Refuse();
			Hold(unit);
			return true;
		}

		/// <summary>지형 조각을 듦. 같은 것을 다시 고르면 내려놓음</summary>
		public void ToggleTerrain(AugmentDefenseTerrainDefinition terrain)
		{
			if (Run.Phase != AugmentDefensePhase.Build || Run.Pending != null)
				return;
			bool isSame = HeldTerrain == terrain;
			LetGo();
			ClearSelection();
			if (isSame == false)
				HeldTerrain = terrain;
		}

		public void Rotate()
		{
			if (IsHolding == false)
				return;
			Rotation = (Rotation + 1) % 4;
			PointAt(pointerX, pointerY);
		}

		private double pointerX;
		private double pointerY;

		/// <summary>가리키는 자리 (전장 좌표). 조각의 가운데가 손끝에 오게 맞춤</summary>
		public void PointAt(double x, double y)
		{
			pointerX = x;
			pointerY = y;
			MergeTarget = null;
			Plan = null;
			if (IsHolding == false)
				return;

			(double left, double top) = Corner();
			if (HeldTerrain != null)
			{
				Plan = Run.PlanFor(HeldTerrain, left, top, Rotation);
				Failure = Run.JudgeTerrain(HeldTerrain, left, top, Rotation);
				return;
			}

			Plan = Run.PlanFor(HeldUnit.Definition, left, top, Rotation);
			Failure = Run.JudgeUnit(HeldUnit.Id, left, top, Rotation);
			AugmentDefenseUnit under = Run.Board.UnitAt(Run.Field.CellAt(x, y));
			if (under != null && Run.CanMerge(HeldUnit.Id, under.Id))
				MergeTarget = under;
		}

		/// <summary>가리킨 자리에 놓음. 합칠 상대 위면 합침</summary>
		public bool TryDrop()
		{
			if (CanDrop == false)
				return Refuse();

			(double left, double top) = Corner();
			if (MergeTarget != null)
			{
				AugmentDefenseUnit target = MergeTarget;
				Run.TryMerge(HeldUnit.Id, target.Id);
				LetGo();
				Select(target);
				Noticed(AugmentDefenseNotice.Merged);
				return true;
			}

			if (HeldTerrain != null)
			{
				// 지형은 이어서 여러 개 놓음
				Run.TryPlaceTerrain(HeldTerrain, left, top, Rotation);
				PointAt(pointerX, pointerY);
			}
			else
			{
				Run.TryPlaceUnit(HeldUnit.Id, left, top, Rotation);
				LetGo();
			}
			Noticed(AugmentDefenseNotice.Placed);
			return true;
		}

		/// <summary>들지 않았을 때 그 자리를 누름. 고치는 중이면 유닛을 바로 듦</summary>
		public void Touch(AugmentDefenseUnit unit, AugmentDefenseTerrain terrain)
		{
			if (unit != null && IsEditing)
			{
				TryPickUp(unit);
				return;
			}
			if (unit != null)
				Select(unit);
			else
			{
				SelectedUnit = null;
				SelectedTerrain = terrain;
			}
		}

		/// <summary>고른 유닛에 합칠 수 있는 다른 유닛. 없으면 null</summary>
		public AugmentDefenseUnit MergePartner(AugmentDefenseUnit target)
		{
			foreach (AugmentDefenseUnit unit in Run.Board.Units)
			{
				if (Run.CanMerge(unit.Id, target.Id))
					return unit;
			}
			return null;
		}

		/// <summary>짝을 고른 유닛 쪽으로 합침. 고른 유닛의 자리와 방향이 남음</summary>
		public bool TryMergeIntoSelected()
		{
			AugmentDefenseUnit partner = SelectedUnit == null ? null : MergePartner(SelectedUnit);
			if (partner == null || Run.TryMerge(partner.Id, SelectedUnit.Id) == false)
				return Refuse();
			Noticed(AugmentDefenseNotice.Merged);
			return true;
		}

		public bool TrySellSelected()
		{
			if (SelectedUnit == null || Run.TrySell(SelectedUnit.Id) == false)
				return Refuse();
			ClearSelection();
			Noticed(AugmentDefenseNotice.Sold);
			return true;
		}

		public bool TryRemoveSelectedTerrain()
		{
			if (SelectedTerrain == null || Run.TryRemoveTerrain(SelectedTerrain.Id) == false)
				return Refuse();
			ClearSelection();
			Noticed(AugmentDefenseNotice.TerrainRemoved);
			return true;
		}

		public void ClearSelection()
		{
			SelectedUnit = null;
			SelectedTerrain = null;
		}

		/// <summary>하나 물러섬. 든 것, 고치기, 고른 것 순서. 물릴 것이 없으면 false (그때 화면이 메뉴를 엶)</summary>
		public bool TryStepBack()
		{
			if (IsHolding)
			{
				// 영입한 유닛은 상점이나 보상 선택으로 돌아감
				Run.TryCancelPending();
				LetGo();
				Noticed(AugmentDefenseNotice.Returned);
				return true;
			}
			if (IsEditing)
			{
				IsEditing = false;
				return true;
			}
			if (SelectedUnit != null || SelectedTerrain != null)
			{
				ClearSelection();
				return true;
			}
			return false;
		}

		private void FinishRound()
		{
			// 옮기던 유닛은 원래 자리에 그대로 있음
			LetGo();
			ClearSelection();
			if (Run.Phase == AugmentDefensePhase.Lost)
				Noticed(AugmentDefenseNotice.Lost);
			else if (Run.Phase == AugmentDefensePhase.Won)
				Noticed(AugmentDefenseNotice.Won);
			else
				Noticed(AugmentDefenseNotice.RoundCleared);
		}

		private void Hold(AugmentDefenseUnit unit)
		{
			LetGo();
			ClearSelection();
			HeldUnit = unit;
			Rotation = unit.Plan?.Rotation ?? 0;
		}

		private void LetGo()
		{
			HeldUnit = null;
			HeldTerrain = null;
			MergeTarget = null;
			Plan = null;
			Rotation = 0;
		}

		private void Select(AugmentDefenseUnit unit)
		{
			SelectedUnit = unit;
			SelectedTerrain = null;
		}

		private bool Refuse()
		{
			Noticed(AugmentDefenseNotice.Refused);
			return false;
		}

		// 규칙은 조각의 왼쪽 위 칸을 받음. 손끝이 조각 가운데에 오게 반 조각만큼 당김
		private (double Left, double Top) Corner()
		{
			int right = 0;
			int bottom = 0;
			foreach (AugmentDefenseCell cell in AugmentDefensePlan.Rotate(HeldTerrain?.Cells ?? HeldUnit.Definition.Cells, Rotation))
			{
				right = Math.Max(right, cell.Column);
				bottom = Math.Max(bottom, cell.Row);
			}
			double half = Run.Field.CellSize / 2;
			return (pointerX - (right * half), pointerY - (bottom * half));
		}
	}
}
