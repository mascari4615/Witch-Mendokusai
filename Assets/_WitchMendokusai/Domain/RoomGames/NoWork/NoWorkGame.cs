using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 오늘도 출근 안 함. 규칙은 NoWorkSession 이 맡고, 여기는 시간을 흘리고 손을 넘기고 저장함.
	/// 일어난 일을 화면에 옮기는 것은 NoWorkReactions
	/// </summary>
	public sealed class NoWorkGame : IRoomGame, INoWorkControls
	{
		private const string SAVE_NAME = "no-work";
		private const float FLUSH_SECONDS = 30f;
		private const float PUNCH_FADE = 9f;

		private readonly RoomGameContext context;
		private readonly NoWorkRandom random;
		private readonly NoWorkSession session;
		private readonly NoWorkStage stage;
		private readonly NoWorkRoomActions actions;
		private readonly NoWorkHud hud;
		private readonly NoWorkDialogs dialogs;
		private readonly NoWorkReactions reactions;
		private readonly NoWorkRoomPointer pointer;

		private NoWorkMoveTrip trip;
		private Vector2 tapPoint;
		private float punch;
		private float flushWait = FLUSH_SECONDS;

		public NoWorkGame(RoomGameContext context)
		{
			this.context = context;
			NoWorkContent content = RoomGameJson.Read<NoWorkContent>(context.Settings.NoWorkContent.text);
			NoWorkSaveRecord record = NoWorkSaveRecord.Read(context.Load(SAVE_NAME), content);
			random = new NoWorkRandom(record.Random);
			session = new NoWorkSession(content, record.State, random);

			stage = new NoWorkStage(context);
			hud = new NoWorkHud(context, session, this);
			dialogs = new NoWorkDialogs(context, session, this);
			actions = new NoWorkRoomActions(session, stage, hud.Bubble.Say);
			pointer = new NoWorkRoomPointer(hud, stage, actions, session);
			reactions = new NoWorkReactions(session, stage, hud, dialogs, actions);
			session.Noticed += OnNoticed;

			stage.ShowHouse(session.State, session.Formulas.House);
			stage.Sync(session.State, session.Formulas.Slots);
			stage.Frame(0f, 0f, false);
			// 창이 떠 있을 때 닫았으면 그 창부터
			if (session.State.Phase == NoWorkPhase.ChoosingPerk)
				dialogs.OpenPerks();
			else if (session.State.Phase == NoWorkPhase.Alarm)
				dialogs.OpenAlarm();
		}

		public NoWorkSession Session => session;

		/// <summary>이사 연출이나 창이 떠 있으면 방도 버튼도 안 받음</summary>
		private bool IsReady => trip == null && session.IsPlaying;

		public void Tick(float seconds)
		{
			if (IsReady)
				session.Advance(seconds);
			TickTrip(seconds);
			actions.Tick(seconds);
			stage.Tick(seconds, session.State, actions.Mood, session.Formulas.IsSuperFever);
			punch = Mathf.Max(0f, punch - (seconds * PUNCH_FADE));
			stage.Frame(trip == null ? 0f : trip.Lift, punch, session.Formulas.IsFever);
			hud.Tick(seconds, actions.Mood.Clock, punch);
			dialogs.Tick(seconds);
			flushWait -= seconds;
			if (flushWait < 0f)
				Save();
		}

		public void LateTick(float seconds, Camera camera)
		{
			Vector3 head = hud.Bubble.IsCat ? stage.ToWorld(stage.Cat.Position + Vector3.up) : stage.Person.HeadPosition + (Vector3.up * 1.1f);
			hud.Bubble.Tick(seconds, head, camera);
			pointer.Tick(seconds, camera, IsReady);
		}

		/// <summary>원본에 숫자 키가 하는 일이 없음</summary>
		public void PressNumber(int index)
		{
		}

		public void PressSkip()
		{
			if (IsReady == false)
				return;
			hud.PressTap();
			Hurry(hud.TapPoint);
		}

		public void PressCancel() => Exit();

		public void Hurry(Vector2 point)
		{
			if (IsReady == false)
				return;
			tapPoint = point;
			punch = 1f;
			session.Tap();
			actions.Hurry();
		}

		public bool Buy(NoWorkUpgradeKind kind)
		{
			if (IsReady && session.TryBuy(kind))
				return true;
			UiSfx.Play(UiSfxEvent.PurchaseFail);
			return false;
		}

		public void Release(int slot)
		{
			if (IsReady)
				session.Release(slot);
		}

		public void Polish(int slot)
		{
			if (IsReady)
				session.Polish(slot);
		}

		public void Spin()
		{
			if (IsReady)
				session.Spin();
		}

		public void TakePot()
		{
			if (IsReady)
				session.TakePot();
		}

		public void StartMove()
		{
			if (IsReady)
				session.TryStartMove();
		}

		public void ChoosePerk(NoWorkPerkKind kind)
		{
			if (trip != null)
				return;
			dialogs.Close();
			NoWorkHouseDefinition next = session.Formulas.NextHouse;
			hud.Effects.ShowBanner(next.Name, next.ArrivalLine);
			UiSfx.Play(UiSfxEvent.CardSelect);
			trip = new NoWorkMoveTrip(kind);
		}

		public void StopAlarm()
		{
			if (session.StopAlarm() == false)
				return;
			dialogs.Close();
			actions.LieDown();
		}

		public void Exit() => context.Exit();

		public void Dispose()
		{
			session.Noticed -= OnNoticed;
			Store();
			hud.Dispose();
			dialogs.Dispose();
			stage.Dispose();
		}

		private void TickTrip(float seconds)
		{
			if (trip == null)
				return;
			trip.Tick(seconds);
			if (trip.IsOldRoomGone && trip.HasMoved == false)
			{
				trip.HasMoved = true;
				session.ChoosePerk(trip.Perk);
			}
			if (trip.IsDone)
				trip = null;
		}

		private void OnNoticed(NoWorkNotice notice)
		{
			if (notice.Kind == NoWorkNoticeKind.Tapped)
				hud.Effects.PopAt(tapPoint, session.Captions.TapGain(notice.Amount), notice.IsBig);
			else if (notice.Kind == NoWorkNoticeKind.Bought)
				punch = 2f;
			reactions.Show(notice);
			if (notice.Kind == NoWorkNoticeKind.Moved || notice.Kind == NoWorkNoticeKind.AlarmRang)
				Save();
		}

		private void Store() => context.Store(SAVE_NAME, NoWorkSaveRecord.Write(session.State, random));

		private void Save()
		{
			flushWait = FLUSH_SECONDS;
			Store();
			context.Flush();
		}
	}
}
