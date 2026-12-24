using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 월세 내는 날. 고르고, 하루나 밤을 보내고, 월세를 내고, 이사하는 차례를 맡음.
	/// 셈은 RentDaySession 이 하고 그림은 각 조각이 그림
	/// </summary>
	public sealed class RentDayGame : IRoomGame, IRentDayControls
	{
		private const float FAST = 7f;
		private const float FALL_SECONDS = 0.75f;
		private const float FALL_GAP = 0.045f;
		private const float CHAIN_GAP = 0.36f;
		private const float CHAIN_END = 0.5f;
		private const float DAY_END = 0.95f;
		private const float NIGHT_END = 1.5f;
		private const float MERGE_SECONDS = 0.95f;
		private const float SHAKE = 0.35f;
		private const float CASH_FOLLOW = 9f;

		// 카드가 바뀌자마자 눌려 엉뚱한 것을 사지 않게
		private const float CARD_GUARD = 0.45f;
		private const float SHOP_GUARD = 0.1f;
		private const int LAST_WIDER_HOUSE = 3;

		private static readonly Color BACKDROP = new Color32(11, 34, 40, 255);

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly RentDaySaves saves;
		private readonly RentDayHud hud;
		private readonly RentDayStage stage;
		private readonly RentDayBattleView battleView;
		private readonly RentDayChain chain;
		private readonly RentDayNight night;
		private readonly RentDayHand hand;
		private readonly RoomCamera camera;
		private readonly RentDayMove move = new();

		private RentDayStep step = RentDayStep.Menu;
		private RentDayPiece placing;
		private int house;
		private int best;
		private float clock;
		private float cardAge;
		private bool isFast;
		private bool isShopShut;
		private bool wantsRestart;
		private double shownCash;
		private double earning;

		public RentDayGame(RoomGameContext context)
		{
			this.context = context;
			content = RoomGameJson.Read<RentDayContent>(context.Settings.RentDayContent.text);
			saves = new RentDaySaves(context);
			camera = new RoomCamera(context.Stage, context.Settings.RentDayFraming, context.Settings);
			camera.SetBackdrop(context.Shapes, context.Settings.Plain, BACKDROP);
			hud = new RentDayHud(context, content, this);
			stage = new RentDayStage(context, content, hud.Labels);
			battleView = new RentDayBattleView(context, content, stage);
			chain = new RentDayChain(content, stage, hud);
			night = new RentDayNight(battleView, chain, hud);
			hand = new RentDayHand(context, content, hud, stage, () => Session, () => step);
			hand.Changed += Refresh;
			hand.Moved += AfterMove;
			hand.PlaceAsked += PlaceAt;
			hand.PlaceStarted += StartPlacing;
			hand.Hurried += PressSkip;

			// 고르는 창 뒤가 비지 않게 새 방을 하나 깔아 둠
			Show(RentDaySession.Start(content, RentDayMode.Room, NewSeed()));
			OpenMenu();
		}

		/// <summary>지금 하는 판</summary>
		public RentDaySession Session { get; private set; }
		public RentDayStep Step => step;

		private RentDayRun Run => Session.Run;

		public void Dispose()
		{
			hand.Clear();
			hud.Dispose();
			camera.Release();
		}

		public void Tick(float seconds)
		{
			hud.Tick(seconds);
			cardAge += seconds;
			clock += seconds * (isFast ? FAST : 1f);
			Flow(seconds);
			if (wantsRestart && (step == RentDayStep.Choose || step == RentDayStep.Place))
				StartNew(Run.Mode);

			float speed = isFast ? FAST : 1f;
			stage.Tick(seconds, speed, step == RentDayStep.Chain);
			if (Session.IsFight)
				battleView.Tick(seconds, step == RentDayStep.Night, stage.Floor.PositionOf(Run.Me.Place));
			camera.Apply(move.Lift, stage.Shake * SHAKE);
			ShowNumbers(seconds);
		}

		public void LateTick(float seconds, Camera view)
		{
			hud.Labels.Tick(seconds, view);
			if (Session.IsFight)
				battleView.Face(Session.Battle, view);
			ShowReach();
		}

		public void PressNumber(int index) => Take(index);

		public void PressSkip()
		{
			if (step != RentDayStep.Menu && step != RentDayStep.Choose && step != RentDayStep.Place && step != RentDayStep.Over)
				isFast = true;
		}

		public void PressCancel()
		{
			switch (step)
			{
				case RentDayStep.Place:
					StopPlacing();
					break;
				case RentDayStep.Menu:
					Exit();
					break;
				case RentDayStep.Choose when hud.Tip.IsPinned:
					hud.Tip.Hide();
					break;
				case RentDayStep.Choose:
				case RentDayStep.Over:
					OpenMenu();
					break;
				default:
					isFast = true;
					break;
			}
		}

		public void Take(int index)
		{
			if (step != RentDayStep.Choose || hand.IsDragging || cardAge < CARD_GUARD)
				return;
			if (Run.RelicChoices.Count > 0)
			{
				TakeRelic(index);
				return;
			}
			RentDayActionResult result = Session.Take(index, out List<RentDayMerged> merged);
			switch (result)
			{
				case RentDayActionResult.NotNow:
					return;
				case RentDayActionResult.BenchFull:
					Refuse("보관함이 꽉 찼다", "방에 놓거나 버리고 고르자");
					return;
				case RentDayActionResult.NoMoney:
					Refuse("동전이 모자란다", "다시 뽑거나 안 쓰는 걸 팔자");
					return;
			}
			UiSfx.Play(Session.IsFight ? UiSfxEvent.Purchase : UiSfxEvent.CardSelect);
			hud.Tip.Hide();
			ShowMerged(merged);
			if (Session.Mode.PlacesByHand)
			{
				cardAge = Session.IsFight ? CARD_GUARD - SHOP_GUARD : 0f;
				Settle();
				return;
			}
			// 떨어지는 방은 고르면 바로 다음 날. 합쳐졌으면 그것부터 보임
			if (merged.Count == 0)
			{
				BeginDay();
				return;
			}
			step = RentDayStep.Wait;
			clock = 0f;
			Refresh();
		}

		public void Begin()
		{
			if (step != RentDayStep.Choose || Run.RelicChoices.Count > 0 || cardAge < CARD_GUARD)
				return;
			if (Session.IsFight)
				BeginNight();
			else
				BeginDay();
		}

		public void Reroll()
		{
			if (step != RentDayStep.Choose)
				return;
			RentDayActionResult result = Session.Reroll();
			if (result == RentDayActionResult.NoMoney)
				Refuse(Session.IsFight ? "동전이 모자란다" : "돈이 모자란다", string.Empty);
			if (result != RentDayActionResult.Done)
				return;
			UiSfx.Play(UiSfxEvent.Reroll);
			cardAge = CARD_GUARD - SHOP_GUARD;
			Settle();
		}

		public void ToggleShop()
		{
			isShopShut = isShopShut == false;
			UiSfx.Play(isShopShut ? UiSfxEvent.WindowClose : UiSfxEvent.WindowOpen);
			Refresh();
		}

		public void Discard(RentDayPiece piece)
		{
			double cash = Run.Cash;
			if (Session.Discard(piece) != RentDayActionResult.Done)
				return;
			if (Session.IsFight)
				hud.Banner.Announce("팔았다", $"동전 +{Run.Cash - cash:0}");
			UiSfx.Play(UiSfxEvent.Cancel);
			hud.Tip.Hide();
			Settle();
		}

		public void Store(RentDayPiece piece)
		{
			hud.Tip.Hide();
			AfterMove(Session.Store(piece));
		}

		public void StopPlacing() => Settle();

		public void OpenMenu()
		{
			if (step != RentDayStep.Menu && step != RentDayStep.Choose && step != RentDayStep.Place && step != RentDayStep.Over)
				return;
			step = RentDayStep.Menu;
			placing = null;
			wantsRestart = false;
			hand.Clear();
			battleView.Clear();
			hud.Tip.Hide();
			hud.Dialogs.ShowMenu(saves.Load);
			Refresh();
		}

		public void Exit() => context.Exit();

		/// <summary>정산이 도는 중이면 끝난 뒤에 새 판</summary>
		public void Restart()
		{
			if (step == RentDayStep.Over)
			{
				StartNew(Run.Mode);
				return;
			}
			if (step == RentDayStep.Menu)
				return;
			wantsRestart = true;
			isFast = true;
		}

		public void Enter(RentDayMode mode)
		{
			RentDaySaveRecord save = saves.Load(mode);
			best = save.Best;
			UiSfx.Play(UiSfxEvent.Confirm);
			if (save.CanResume)
				Show(RentDaySession.Resume(content, save.Run, NewSeed()));
			else
				StartNew(mode);
		}

		public void KeepGoing()
		{
			hud.Dialogs.Hide();
			BeginMove();
		}

		public void GrabFromBench(RentDayPiece piece, VisualElement slot, PointerDownEvent pressed) => hand.GrabFromBench(piece, slot, pressed);

		private static int NewSeed() => UnityEngine.Random.Range(1, int.MaxValue);

		private void StartNew(RentDayMode mode)
		{
			Show(RentDaySession.Start(content, mode, NewSeed()));
			Save();
		}

		/// <summary>판을 처음부터 다시 그림</summary>
		private void Show(RentDaySession session)
		{
			Session = session;
			hand.Clear();
			hud.Dialogs.Hide();
			hud.Tip.Hide();
			hud.Banner.HideHouse();
			move.Stop();
			placing = null;
			wantsRestart = false;
			isFast = false;
			isShopShut = false;
			earning = 0d;
			shownCash = Run.Cash;
			hud.Log.Load(Run);
			ShowHouse();
			FillRoom();
			step = RentDayStep.Choose;
			Refresh();
		}

		private void ShowHouse()
		{
			house = Session.Room.House;
			stage.Clear();
			stage.ShowHouse(house);
		}

		private void FillRoom()
		{
			if (Session.Mode.PlacesByHand)
				stage.Sync(Run);
			else
				stage.Decorate(Run);
			battleView.Clear();
			if (Session.IsFight)
				battleView.Show(Session.Battle);
		}

		private void Save() => saves.Store(Run, best);

		/// <summary>고르는 화면으로 돌아와 방과 화면을 맞추고 적어 둠</summary>
		private void Settle()
		{
			step = RentDayStep.Choose;
			placing = null;
			if (Session.Mode.PlacesByHand)
				stage.Sync(Run);
			Save();
			Refresh();
		}

		private void Refresh()
		{
			bool isChoosing = step == RentDayStep.Choose;
			bool isLive = step == RentDayStep.Drop || step == RentDayStep.Chain || step == RentDayStep.Count || step == RentDayStep.Night;
			stage.Floor.Paint(Session, step == RentDayStep.Place || hand.IsDragging, hand.Aimed, hand.Dragged);
			hud.Top.Refresh(Session, house);
			hud.Log.SetLive(isLive);
			hud.Ledger.Refresh(Run);
			hud.Bench.Show(step != RentDayStep.Night);
			if (isChoosing && hand.IsDragging == false)
			{
				hud.Cards.Refresh(Session, isShopShut);
				hud.Cards.Show();
			}
			else
			{
				hud.Cards.Hide();
			}
			if (step == RentDayStep.Place)
				hud.Cards.ShowHand(Session, placing);
			else
				hud.Cards.HideHand();
			// 끄는 중에 칸을 다시 만들면 손이 놓침
			if (hand.IsDragging == false)
				hud.Bench.Refresh(Session, placing);
		}

		private void ShowNumbers(float seconds)
		{
			if (Session.IsFight)
			{
				hud.Top.ShowHealth(Run.Health, content.Battle.StartHealth, step == RentDayStep.Night ? night.FoesLeft : 0);
				return;
			}
			double target = Run.Cash + earning;
			shownCash += (target - shownCash) * Math.Min(1d, seconds * CASH_FOLLOW);
			if (Math.Abs(target - shownCash) < 0.6d)
				shownCash = target;
			hud.Top.ShowCash(shownCash, Session.Shop.Due);
		}

		/// <summary>전투에서 들고 있거나 누른 물건이 때리는 곳</summary>
		private void ShowReach()
		{
			RentDayPiece shown = hand.Dragged ?? placing ?? hud.Tip.Subject as RentDayPiece;
			bool isAiming = hand.Dragged != null || placing != null;
			int cell = isAiming ? hand.Aimed : shown?.Place ?? RentDayFloor.NO_CELL;
			bool isShown = Session.IsFight && (step == RentDayStep.Choose || step == RentDayStep.Place) && shown != null && cell >= 0;
			if (isShown)
				stage.Floor.ShowReach(cell, content.Item(shown.Kind).Style);
			else
				stage.Floor.HideReach();
		}

		private void Refuse(string title, string text)
		{
			hud.Banner.Announce(title, text);
			UiSfx.Play(UiSfxEvent.PurchaseFail);
		}

		private void TakeRelic(int index)
		{
			if (index >= Run.RelicChoices.Count)
				return;
			RentDayItemDefinition relic = content.Item(Run.RelicChoices[index]);
			if (Session.ChooseRelic(index, out List<RentDayMerged> merged) != RentDayActionResult.Done)
				return;
			hud.Banner.Announce(relic.Name, relic.Text);
			UiSfx.Play(UiSfxEvent.LevelUp);
			ShowMerged(merged);
			cardAge = 0f;
			Settle();
		}

		private void ShowMerged(List<RentDayMerged> merged)
		{
			if (merged.Count == 0)
				return;
			RentDayMerged last = merged[merged.Count - 1];
			hud.Banner.Announce($"{content.Item(last.Kind).Name} {last.Level}단계", "셋이 하나로 합쳐졌다");
			UiSfx.Play(UiSfxEvent.Evolve);
			stage.Shake = 0.3f;
		}

		private void StartPlacing(RentDayPiece piece)
		{
			hud.Tip.Hide();
			placing = piece;
			step = RentDayStep.Place;
			Refresh();
		}

		private void PlaceAt(RentDayPiece piece, int cell)
		{
			RentDayActionResult result = Session.Place(piece ?? placing, cell);
			if (result == RentDayActionResult.CellTaken)
				Refuse("거긴 내 자리", string.Empty);
			if (result == RentDayActionResult.Done)
				UiSfx.Play(UiSfxEvent.Confirm);
			// 놓을 칸을 고르는 중에 못 놓았으면 계속 고름
			if (result != RentDayActionResult.Done && piece == null)
				return;
			Settle();
		}

		private void AfterMove(RentDayActionResult result)
		{
			if (result == RentDayActionResult.BenchFull)
				Refuse("보관함이 꽉 찼다", string.Empty);
			if (result == RentDayActionResult.Done)
				UiSfx.Play(UiSfxEvent.Confirm);
			Settle();
		}

		private void Flow(float seconds)
		{
			switch (step)
			{
				case RentDayStep.Wait when clock > MERGE_SECONDS:
					BeginDay();
					break;
				case RentDayStep.Drop when clock > FALL_SECONDS + (Session.Mode.PlacesByHand ? 0f : Session.Settlement.Cells.Count * FALL_GAP):
					step = RentDayStep.Chain;
					clock = 0f;
					chain.ShowStart();
					break;
				case RentDayStep.Chain:
					int before = Session.Settlement.Events.Count;
					bool wasDone = chain.IsDone;
					chain.Tick(seconds * (isFast ? FAST : 1f), isFast);
					if (wasDone == false && chain.IsDone && before > 0)
						clock = 0f;
					if (chain.IsDone && clock > CHAIN_END)
						CountDay();
					break;
				case RentDayStep.Count when Session.IsFight && clock > NIGHT_END:
					EndNight();
					break;
				case RentDayStep.Count when Session.IsFight == false && clock > DAY_END:
					EndDay();
					break;
				case RentDayStep.Night:
					night.Tick(seconds, isFast);
					if (night.IsDone)
						CountNight();
					break;
				case RentDayStep.Move:
					if (move.Tick(seconds))
					{
						ShowHouse();
						Refresh();
					}
					if (move.IsRunning == false)
						Arrive();
					break;
			}
		}

		private void BeginDay()
		{
			hud.Tip.Hide();
			hud.Log.Begin(Run.Rent + 1, Run.Day + 1);
			stage.DropLabels();
			if (Session.Mode.PlacesByHand)
				stage.Sync(Run);
			RentDaySettlement settlement = Session.BeginDay();
			if (Session.Mode.PlacesByHand == false)
				stage.Scatter(settlement.Cells);
			chain.Begin(settlement, CHAIN_GAP);
			step = RentDayStep.Drop;
			clock = Session.Mode.PlacesByHand ? 0.1f : 0f;
			isFast = false;
			Refresh();
		}

		private void CountDay()
		{
			step = RentDayStep.Count;
			clock = 0f;
			double sum = Session.Settlement.Sum;
			bool isBest = sum >= Run.BestSum;
			chain.ShowFinal();
			earning = sum;
			hud.Log.AddTotal(sum);
			hud.Banner.Announce($"+{RentDayText.Amount(sum, false)}", isBest && Run.Day > 2 ? "제일 많이 번 날" : string.Empty);
			UiSfx.Play(isBest ? UiSfxEvent.LevelUp : UiSfxEvent.Purchase);
		}

		private void EndDay()
		{
			RentDayOutcome outcome = Session.FinishDay();
			earning = 0d;
			if (outcome.HasPaidRent && outcome.HasMoved == false)
				AnnounceRent(outcome);
			End(outcome);
		}

		private void AnnounceRent(RentDayOutcome outcome)
		{
			RentDayWeekDefinition week = content.Week(Run.Week);
			if (week != null)
				hud.Banner.Announce($"이번 주는 {week.Name}", week.Text);
			else
				hud.Banner.Announce("월세 냈다", $"-{RentDayText.Amount(outcome.Paid, false)} 원");
			UiSfx.Play(UiSfxEvent.LevelUp);
		}

		private void BeginNight()
		{
			hud.Tip.Hide();
			hud.Log.Begin(Run.Rent + 1, 0);
			stage.DropLabels();
			stage.Sync(Run);
			night.Begin(Session.BeginNight());
			step = RentDayStep.Night;
			isFast = false;
			bool hasBoss = Run.Wave.Any(foe => content.Foe(foe.Kind).IsBoss);
			hud.Banner.Announce("힘 계산", hasBoss ? "월요일이 온다" : "나온 숫자만큼 때린다");
			CombatSfx.Play(hasBoss ? CombatSfxEvent.BossWarning : CombatSfxEvent.SwarmWarning);
			Refresh();
		}

		private void CountNight()
		{
			step = RentDayStep.Count;
			clock = 0f;
			RentDayBattle battle = Session.Battle;
			hud.Log.AddTotal(battle.TotalDamage);
			if (battle.IsWon == true)
			{
				string hurt = battle.Hurt > 0d ? $"의지 -{battle.Hurt:0}, " : string.Empty;
				hud.Banner.Announce("버텼다", $"{hurt}동전 +{content.Battle.NightCoins}");
				CombatSfx.Play(CombatSfxEvent.Victory);
				return;
			}
			hud.Banner.Announce("의지가 꺾였다");
			CombatSfx.Play(CombatSfxEvent.Defeat);
		}

		private void EndNight()
		{
			battleView.EndNight();
			stage.DropLabels();
			RentDayOutcome outcome = Session.FinishNight();
			isShopShut = false;
			if (outcome.IsLost == false && outcome.HasMoved == false && outcome.HasWon == false)
				battleView.Show(Session.Battle);
			End(outcome);
		}

		/// <summary>하루나 밤이 끝난 뒤. 졌는지, 이겼는지, 이사하는지</summary>
		private void End(RentDayOutcome outcome)
		{
			isFast = false;
			cardAge = 0f;
			best = Math.Max(best, Run.Rent);
			ShowMerged(outcome.Merged);
			if (Session.Mode.PlacesByHand)
				stage.Sync(Run);
			Save();
			if (outcome.IsLost || outcome.HasWon)
			{
				step = RentDayStep.Over;
				Refresh();
				hud.Dialogs.ShowOver(Session, outcome.HasWon, best);
				context.Flush();
				return;
			}
			if (outcome.HasMoved)
			{
				BeginMove();
				return;
			}
			step = RentDayStep.Choose;
			Refresh();
			if (outcome.HasPaidRent || Session.IsFight)
				context.Flush();
		}

		private void BeginMove()
		{
			battleView.Clear();
			hud.Tip.Hide();
			stage.DropLabels();
			move.Begin();
			step = RentDayStep.Move;
			RentDayHouseDefinition next = content.House(Session.Room.House);
			bool isWider = Session.Mode.PlacesByHand && Session.Room.House <= LAST_WIDER_HOUSE;
			string line = isWider ? $"방이 {Session.Room.OpenCells().Count}칸으로 넓어졌다" : next.Text.Length > 0 ? next.Text : "이사 왔다";
			hud.Banner.ShowHouse(next.Name, line);
			UiSfx.Play(UiSfxEvent.Chest);
			Refresh();
		}

		private void Arrive()
		{
			hud.Banner.HideHouse();
			FillRoom();
			cardAge = 0f;
			isFast = false;
			step = RentDayStep.Choose;
			Refresh();
			context.Flush();
		}
	}
}
