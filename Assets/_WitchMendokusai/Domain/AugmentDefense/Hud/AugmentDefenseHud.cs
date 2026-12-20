using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>한 판의 화면 전부. 판마다 새로 지어서 지난 판의 표시가 남을 자리가 없음</summary>
	public sealed class AugmentDefenseHud
	{
		private const string TOAST_SHOWN_CLASS = "ad-toast--on";

		private readonly AugmentDefenseHudContext context;
		private readonly VisualElement root;
		private readonly FullScreenFrame dialogFrame;
		private readonly Label toast;
		private readonly AugmentDefenseStatusBar status;
		private readonly AugmentDefenseShopBar shop;
		private readonly AugmentDefensePlacingBar placing;
		private readonly AugmentDefenseInspectPanel inspect;
		private readonly AugmentDefenseActorLabels labels;

		public AugmentDefenseHud(UIRoot uiRoot, AugmentDefenseHudContext context)
		{
			this.context = context;
			root = AugmentDefenseHudKit.Box(uiRoot.ModeHudLayer, "ad-hud");
			root.styleSheets.Add(context.Settings.Style);
			labels = new AugmentDefenseActorLabels(root, context);
			context.Card = new AugmentDefenseInfoCard(root, context.IsTouch);
			status = new AugmentDefenseStatusBar(root, context);
			shop = new AugmentDefenseShopBar(root, context);
			placing = new AugmentDefensePlacingBar(root, context);
			inspect = new AugmentDefenseInspectPanel(root, context);
			toast = AugmentDefenseHudKit.Text(AugmentDefenseHudKit.Box(root, "ad-toast-row"), "ad-toast");

			dialogFrame = uiRoot.CreateFullScreenFrame(uiRoot.ModeHudLayer, "AugmentDefenseDialog");
			dialogFrame.Root.styleSheets.Add(context.Settings.Style);
			Dialogs = new AugmentDefenseDialogs(dialogFrame, context);
			context.Session.Noticed += OnNoticed;
		}

		public AugmentDefenseDialogs Dialogs { get; }

		public void StartOrPause()
		{
			if (Dialogs.IsOpen == false)
				shop.StartOrPause();
		}

		public void Refresh(AugmentDefenseActorView actors, Camera camera)
		{
			status.Refresh();
			shop.Refresh();
			placing.Refresh();
			inspect.Refresh();
			Dialogs.Refresh();
			labels.Refresh(actors, camera);
		}

		public void Dispose()
		{
			context.Session.Noticed -= OnNoticed;
			root.RemoveFromHierarchy();
			dialogFrame.Root.RemoveFromHierarchy();
		}

		private void OnNoticed(AugmentDefenseNotice notice)
		{
			PlaySound(notice);
			if (notice == AugmentDefenseNotice.RoundStarted)
				ShowToast($"{context.Run.Wave} 라운드");
			else if (notice == AugmentDefenseNotice.Merged)
				ShowToast("2성");
		}

		private void PlaySound(AugmentDefenseNotice notice)
		{
			AugmentDefenseRun run = context.Run;
			if (notice == AugmentDefenseNotice.Won)
				CombatSfx.Play(CombatSfxEvent.Victory);
			else if (notice == AugmentDefenseNotice.Lost)
				CombatSfx.Play(CombatSfxEvent.Defeat);
			else if (notice == AugmentDefenseNotice.RoundStarted && run.Battle.KindAt(run.Wave, run.Battle.Total - 1) == AugmentDefenseEnemyKind.Boss)
				CombatSfx.Play(CombatSfxEvent.BossWarning);
			else
				UiSfx.Play(SoundOf(notice));
		}

		private void ShowToast(string text)
		{
			toast.text = text;
			toast.AddToClassList(TOAST_SHOWN_CLASS);
			toast.schedule.Execute(() => toast.RemoveFromClassList(TOAST_SHOWN_CLASS)).StartingIn(context.Settings.ToastMilliseconds);
		}

		private static UiSfxEvent SoundOf(AugmentDefenseNotice notice) => notice switch
		{
			AugmentDefenseNotice.Bought => UiSfxEvent.Purchase,
			AugmentDefenseNotice.Sold => UiSfxEvent.Purchase,
			AugmentDefenseNotice.Rerolled => UiSfxEvent.Reroll,
			AugmentDefenseNotice.Merged => UiSfxEvent.LevelUp,
			AugmentDefenseNotice.Chosen => UiSfxEvent.CardSelect,
			AugmentDefenseNotice.Refused => UiSfxEvent.Blocked,
			AugmentDefenseNotice.Returned => UiSfxEvent.Cancel,
			AugmentDefenseNotice.TerrainRemoved => UiSfxEvent.Cancel,
			AugmentDefenseNotice.RoundCleared => UiSfxEvent.WindowOpen,
			_ => UiSfxEvent.Confirm,
		};
	}
}
