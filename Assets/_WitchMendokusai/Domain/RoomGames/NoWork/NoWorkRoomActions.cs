using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>방 물건 쓰기. 그 자리까지 걸어가서 씀. 보상도 쉬는 시간도 없음</summary>
	public sealed class NoWorkRoomActions
	{
		public static readonly Vector3 BED = new(1.5f, 0f, 2.8f);

		private const float WET_SECONDS = 1.6f;
		private const float FEED_SECONDS = 3f;
		private const float PET_SECONDS = 5f;
		private const float TYPING_SECONDS = 0.35f;
		private const double BORED_SECONDS = 5d;

		private static readonly Vector3 TABLE = new(0.55f, 0f, -1.3f);
		private static readonly Vector3 WINDOW = new(-1f, 0f, 2.1f);
		private static readonly Vector3 FRIDGE = new(-1.7f, 0f, 1.9f);
		private static readonly Vector3 PLANT = new(-3.2f, 0f, -3.2f);
		private static readonly Vector3 FISH = new(-0.5f, 0f, 2.2f);
		private static readonly Vector3 DESK = new(-2.9f, 0f, -0.6f);
		private static readonly Vector3 STEAM = new(1.45f, 1.05f, -1.3f);
		private static readonly Vector3 FOOD = new(-0.6f, 2.15f, 3.4f);

		private readonly NoWorkSession session;
		private readonly NoWorkStage stage;
		private readonly Action<string, bool> say;

		private Vector3 target = BED;
		private Action arrived = delegate { };
		private double lastTap = double.NegativeInfinity;
		private double lastTouch = double.NegativeInfinity;

		/// <summary>say 의 둘째 값은 고양이가 하는 말</summary>
		public NoWorkRoomActions(NoWorkSession session, NoWorkStage stage, Action<string, bool> say)
		{
			this.session = session;
			this.stage = stage;
			this.say = say;
		}

		public NoWorkRoomMood Mood { get; } = new();

		private NoWorkRoomTexts Texts => session.Content.Room;
		private double Now => session.State.Time;

		public string LabelOf(NoWorkThing thing)
		{
			NoWorkRoomThing text = Texts.Thing(IdOf(thing));
			bool isUndo = thing switch
			{
				NoWorkThing.Fridge => Mood.IsFridgeOpen && Mood.Act == NoWorkAct.Fridge,
				NoWorkThing.Bed => Mood.Act == NoWorkAct.Bed,
				NoWorkThing.Lamp => Mood.IsLampOn,
				NoWorkThing.Window => Mood.IsCurtainOpen,
				_ => false,
			};
			return isUndo ? text.UndoLabel : text.UseLabel;
		}

		public void Use(NoWorkThing thing, int slot)
		{
			UiSfx.Play(UiSfxEvent.FocusMove);
			if (thing == NoWorkThing.Monitor)
				stage.WiggleThing(stage.Monitors[slot].Body);
			else if (thing == NoWorkThing.Cat)
				stage.WiggleThing(stage.Cat.Root);
			else if (stage.Furniture.TryGet(thing, out Transform root))
				stage.WiggleThing(root);

			NoWorkRoomThing text = Texts.Thing(IdOf(thing));
			switch (thing)
			{
				case NoWorkThing.Fridge:
					UseFridge(text);
					break;
				case NoWorkThing.Bed:
					if (Mood.Act == NoWorkAct.Bed && Mood.IsWalking == false)
						Go(NoWorkAct.Window, WINDOW, () => say(NoWorkRig.Pick(text.UndoLines), false));
					else
						LieDown();
					break;
				case NoWorkThing.Table:
					Go(NoWorkAct.Eat, TABLE, () =>
					{
						UiSfx.Play(UiSfxEvent.FocusMove);
						say(NoWorkRig.Pick(text.UseLines), false);
						stage.Pieces.Puff(STEAM, 5, NoWorkPieces.WHITE);
					});
					break;
				case NoWorkThing.Plant:
					Go(NoWorkAct.Plant, PLANT, () =>
					{
						Mood.Wet = WET_SECONDS;
						UiSfx.Play(UiSfxEvent.FocusMove);
						say(NoWorkRig.Pick(text.UseLines), false);
					});
					break;
				case NoWorkThing.Lamp:
					Mood.IsLampOn = Mood.IsLampOn == false;
					break;
				case NoWorkThing.Window:
					Go(NoWorkAct.Window, WINDOW, () =>
					{
						Mood.IsCurtainOpen = Mood.IsCurtainOpen == false;
						UiSfx.Play(UiSfxEvent.FocusMove);
						say(NoWorkRig.Pick(Mood.IsCurtainOpen ? text.UseLines : text.UndoLines), false);
					});
					break;
				case NoWorkThing.Cat:
					PetCat(text);
					break;
				case NoWorkThing.Fish:
					Go(NoWorkAct.Fish, FISH, () =>
					{
						Mood.Feed = FEED_SECONDS;
						stage.Pieces.Puff(FOOD, 7, NoWorkPieces.FOOD);
						say(NoWorkRig.Pick(text.UseLines), false);
					});
					break;
				case NoWorkThing.Monitor:
					lastTouch = Now;
					Go(NoWorkAct.Desk, DESK, delegate { });
					session.Answer(slot, NoWorkRig.Pick(text.UseLines));
					break;
			}
		}

		/// <summary>바닥을 누르면 거기까지 걸음</summary>
		public void WalkTo(Vector3 floor)
		{
			lastTouch = Now;
			Go(NoWorkAct.Stand, new Vector3(Mathf.Clamp(floor.x, -3.2f, 4.5f), 0f, Mathf.Clamp(floor.z, -3.9f, 1.9f)), delegate { });
		}

		public void LieDown() => Go(NoWorkAct.Bed, BED, () => say(NoWorkRig.Pick(Texts.Pose("bed").Lines), false));

		/// <summary>빨리를 누르면 책상으로</summary>
		public void Hurry()
		{
			lastTap = Now;
			if (Mood.Act != NoWorkAct.Desk)
				Go(NoWorkAct.Desk, DESK, delegate { });
		}

		public void Tick(float seconds)
		{
			Mood.Clock += seconds;
			Mood.Wet = Mathf.Max(0f, Mood.Wet - seconds);
			Mood.Feed = Mathf.Max(0f, Mood.Feed - seconds);
			Mood.Pet = Mathf.Max(0f, Mood.Pet - seconds);
			Mood.IsTyping = Now - lastTap < TYPING_SECONDS;
			Mood.IsFever = session.Formulas.IsFever;
			if (Mood.IsWalking && stage.Person.Walk(target, Mood, seconds))
			{
				Mood.IsWalking = false;
				Action done = arrived;
				arrived = delegate { };
				done();
			}
			if (Mood.IsWalking == false)
				stage.Person.Pose(Mood, stage.Cat.Position);
			if (Mood.Act == NoWorkAct.Desk && Now - Math.Max(lastTap, lastTouch) > BORED_SECONDS)
				WanderOff();
			if (Mood.Act != NoWorkAct.Fridge)
				Mood.IsFridgeOpen = false;
		}

		private void UseFridge(NoWorkRoomThing text)
		{
			if (Mood.IsFridgeOpen && Mood.Act == NoWorkAct.Fridge && Mood.IsWalking == false)
			{
				Mood.IsFridgeOpen = false;
				return;
			}
			Go(NoWorkAct.Fridge, FRIDGE, () =>
			{
				Mood.IsFridgeOpen = true;
				UiSfx.Play(UiSfxEvent.FocusMove);
				say(NoWorkRig.Pick(text.UseLines), false);
			});
		}

		/// <summary>고양이 옆에 쪼그려 앉음. 상 위에는 안 섬</summary>
		private void PetCat(NoWorkRoomThing text)
		{
			stage.Cat.ComeDown();
			Mood.Pet = PET_SECONDS;
			Vector3 cat = stage.Cat.Floor;
			Vector3 beside = new(Mathf.Clamp(cat.x + 0.75f, -3f, 4f), 0f, Mathf.Clamp(cat.z - 0.45f, -3.6f, 1.6f));
			if (Mathf.Abs(beside.x - 1.7f) < 1.2f && Mathf.Abs(beside.z + 1.3f) < 1f)
				beside.z = -2.5f;
			Go(NoWorkAct.Cat, beside, () =>
			{
				Mood.Pet = PET_SECONDS;
				say(NoWorkRig.Pick(text.UseLines), true);
			});
		}

		private void WanderOff()
		{
			switch (UnityEngine.Random.Range(0, 3))
			{
				case 0:
					Go(NoWorkAct.Bed, BED, delegate { });
					break;
				case 1:
					Go(NoWorkAct.Eat, TABLE, delegate { });
					break;
				default:
					Go(NoWorkAct.Window, WINDOW, delegate { });
					break;
			}
		}

		private void Go(NoWorkAct act, Vector3 spot, Action done)
		{
			Mood.Act = act;
			Mood.IsWalking = true;
			target = spot;
			arrived = done;
		}

		private static string IdOf(NoWorkThing thing) => thing switch
		{
			NoWorkThing.Fridge => "fridge",
			NoWorkThing.Bed => "bed",
			NoWorkThing.Table => "table",
			NoWorkThing.Plant => "plant",
			NoWorkThing.Lamp => "lamp",
			NoWorkThing.Window => "window",
			NoWorkThing.Cat => "cat",
			NoWorkThing.Fish => "fishtank",
			NoWorkThing.Monitor => "monitor",
			_ => throw new ArgumentOutOfRangeException(nameof(thing), thing, null),
		};
	}
}
