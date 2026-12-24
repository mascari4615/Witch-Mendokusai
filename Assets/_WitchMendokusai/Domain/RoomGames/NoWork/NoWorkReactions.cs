using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>규칙에서 일어난 일 하나를 소리, 조각, 말, 큰 글로</summary>
	public sealed class NoWorkReactions
	{
		private const int TAP_PIECES_UNTIL = 200;
		private const int AUTO_PIECES_UNTIL = 120;

		private readonly NoWorkSession session;
		private readonly NoWorkStage stage;
		private readonly NoWorkHud hud;
		private readonly NoWorkDialogs dialogs;
		private readonly NoWorkRoomActions actions;

		public NoWorkReactions(NoWorkSession session, NoWorkStage stage, NoWorkHud hud, NoWorkDialogs dialogs, NoWorkRoomActions actions)
		{
			this.session = session;
			this.stage = stage;
			this.hud = hud;
			this.dialogs = dialogs;
			this.actions = actions;
		}

		private NoWorkRoomTexts Texts => session.Content.Room;

		public void Show(NoWorkNotice notice)
		{
			if (notice.Text.Length > 0)
				hud.Effects.Toast(notice.Text, session.State.Roulette != null);
			switch (notice.Kind)
			{
				case NoWorkNoticeKind.Tapped:
					ShowTap(notice.IsBig);
					break;
				case NoWorkNoticeKind.AutoTapped:
					if (stage.Pieces.Count < AUTO_PIECES_UNTIL)
						stage.Pieces.FromMonitor(RandomMonitor(), 1, NoWorkPieces.MINT);
					break;
				case NoWorkNoticeKind.FeverStarted:
				case NoWorkNoticeKind.SuperFeverStarted:
					UiSfx.Play(UiSfxEvent.Evolve);
					break;
				case NoWorkNoticeKind.JobReady:
				case NoWorkNoticeKind.ParcelArrived:
					UiSfx.Play(UiSfxEvent.WindowOpen);
					break;
				case NoWorkNoticeKind.JobSold:
					if (notice.IsBig)
						Celebrate(notice.Slot);
					else
						stage.Pieces.FromMonitor(DepthOf(notice.Slot), 14, NoWorkPieces.GOLD);
					UiSfx.Play(notice.IsBig ? UiSfxEvent.Chest : UiSfxEvent.Confirm);
					break;
				case NoWorkNoticeKind.JobRetrying:
				case NoWorkNoticeKind.RouletteSpinning:
					UiSfx.Play(UiSfxEvent.Reroll);
					break;
				case NoWorkNoticeKind.JobImproved:
					UiSfx.Play(notice.IsBig ? UiSfxEvent.Chest : UiSfxEvent.LevelUp);
					break;
				case NoWorkNoticeKind.JobLost:
					Mourn(notice.Slot);
					break;
				case NoWorkNoticeKind.CatStepped:
					stage.Cat.StepOnKeyboard(DepthOf(notice.Slot));
					hud.Bubble.Say(NoWorkRig.Pick(Texts.CatStepShouts), true);
					break;
				case NoWorkNoticeKind.ParcelDays:
				case NoWorkNoticeKind.ParcelDrink:
				case NoWorkNoticeKind.ParcelGames:
				case NoWorkNoticeKind.ParcelEmpty:
					stage.Pieces.FromParcel(stage.BoxPosition);
					UiSfx.Play(UiSfxEvent.Confirm);
					break;
				case NoWorkNoticeKind.RouletteOpened:
					stage.Pieces.FromParcel(stage.BoxPosition);
					hud.OpenRoulette();
					UiSfx.Play(UiSfxEvent.WindowOpen);
					break;
				case NoWorkNoticeKind.RouletteHit:
					if (notice.IsBig)
						Celebrate(1);
					UiSfx.Play(notice.IsBig ? UiSfxEvent.Chest : UiSfxEvent.LevelUp);
					break;
				case NoWorkNoticeKind.RouletteBust:
					Mourn(0);
					break;
				case NoWorkNoticeKind.RouletteTaken:
					if (notice.IsBig)
						Celebrate(0);
					UiSfx.Play(notice.IsBig ? UiSfxEvent.Chest : UiSfxEvent.Confirm);
					break;
				case NoWorkNoticeKind.Bought:
					ShowBought(notice.Upgrade.Value, (int)notice.Amount);
					break;
				case NoWorkNoticeKind.PerksOffered:
					dialogs.OpenPerks();
					UiSfx.Play(UiSfxEvent.WindowOpen);
					break;
				case NoWorkNoticeKind.Moved:
					stage.ShowHouse(session.State, session.Formulas.House);
					stage.Sync(session.State, session.Formulas.Slots);
					hud.Shop.Refresh();
					foreach (NoWorkMonitor monitor in stage.Monitors)
						stage.Pieces.FromMonitor(monitor.Depth, 60);
					UiSfx.Play(UiSfxEvent.Evolve);
					break;
				case NoWorkNoticeKind.AlarmRang:
					dialogs.OpenAlarm();
					CombatSfx.Play(CombatSfxEvent.Warning);
					break;
				case NoWorkNoticeKind.AlarmStopped:
					UiSfx.Play(UiSfxEvent.WindowClose);
					break;
			}
		}

		private void ShowTap(bool isCritical)
		{
			if (stage.Pieces.Count < TAP_PIECES_UNTIL)
			{
				int count = isCritical ? 16 : actions.Mood.IsFever ? 4 : 2;
				for (int i = 0; i < count; i++)
					stage.Pieces.FromMonitor(RandomMonitor(), 1, isCritical ? NoWorkPieces.GOLD : null);
			}
			if (isCritical)
			{
				stage.Shake = 0.25f;
				CombatSfx.Play(CombatSfxEvent.CriticalHit);
				return;
			}
			CombatSfx.Play(CombatSfxEvent.WeaponHitLight);
		}

		private void ShowBought(NoWorkUpgradeKind kind, int level)
		{
			stage.Shake = 0.35f;
			stage.Sync(session.State, session.Formulas.Slots);
			stage.DropBought(kind, level);
			hud.Bubble.Say(NoWorkRig.Pick(session.Content.Upgrade(kind).Shouts), false);
			UiSfx.Play(UiSfxEvent.Purchase);
		}

		private void Celebrate(int slot)
		{
			stage.Pieces.FromMonitor(DepthOf(slot), 90);
			stage.Shake = 0.5f;
			hud.Bubble.Say(NoWorkRig.Pick(Texts.BigShouts), false);
		}

		private void Mourn(int slot)
		{
			stage.Pieces.FromMonitor(DepthOf(slot), 26, NoWorkPieces.RED);
			stage.Shake = 0.3f;
			hud.Bubble.Say(NoWorkRig.Pick(Texts.LostShouts), false);
			UiSfx.Play(UiSfxEvent.Blocked);
		}

		private float RandomMonitor() => DepthOf(Random.Range(0, session.Formulas.Slots));
		private float DepthOf(int slot) => stage.Monitors[slot % stage.Monitors.Count].Depth;
	}
}
