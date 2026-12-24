using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>집주인. 자리까지 걷고 하는 일마다 다른 자세. 각도는 원본 그대로 라디안</summary>
	public sealed class NoWorkPerson
	{
		private const float WALK = 7f;
		private const float WALK_TO_DESK = 9f;
		private const float ARRIVED = 0.08f;
		private const float HALF_TURN = Mathf.PI / 2f;
		private const float BLINK_CYCLE = 16f;
		private const float ASLEEP = 9f;

		private static readonly Vector3 FRIDGE = new(-2.3f, 0f, 3.4f);
		private static readonly Vector3 PLANT = new(-4.3f, 0f, -3.65f);
		private static readonly Vector3 FISH = new(-0.6f, 0f, 3.4f);

		private sealed class Figure
		{
			public RoomModel Model;
			public Transform Body;
			public Transform Head;
			public Transform LeftArm;
			public Transform RightArm;
			public Transform LeftLeg;
			public Transform RightLeg;
			public Transform[] Parts;
		}

		private readonly Figure awake;
		private readonly Figure asleep;
		private Figure shown;
		private Vector3 position;
		private float facing;

		public NoWorkPerson(RoomModelLibrary models, Transform room, Vector3 start)
		{
			awake = Build(models, "man", room);
			asleep = Build(models, "man/shut", room);
			shown = awake;
			asleep.Model.Show(false);
			position = start;
		}

		public Vector3 Position => position;
		public Vector3 HeadPosition => shown.Head.position;
		public Transform Root => shown.Model.Root;

		public void AddTo(NoWorkLight light)
		{
			light.Add(awake.Model.Root);
			light.Add(asleep.Model.Root);
		}

		/// <summary>다 왔으면 true</summary>
		public bool Walk(Vector3 target, NoWorkRoomMood mood, float seconds)
		{
			Vector3 way = target - position;
			way.y = 0f;
			float left = way.magnitude;
			if (left <= ARRIVED)
				return true;
			float step = Mathf.Min(left, seconds * (mood.Act == NoWorkAct.Desk ? WALK_TO_DESK : WALK));
			position += way / left * step;
			facing = AngleOf(way);

			float swing = Mathf.Sin(mood.Clock * 13f) * 0.7f;
			Relax(awake);
			shown.LeftLeg.localRotation = NoWorkRig.Turn(swing, 0f);
			shown.RightLeg.localRotation = NoWorkRig.Turn(-swing, 0f);
			shown.LeftArm.localRotation = NoWorkRig.Turn(-swing, 0f);
			shown.RightArm.localRotation = NoWorkRig.Turn(swing, 0f);
			shown.Body.localPosition = Vector3.up * (Mathf.Abs(swing) * 0.08f);
			Place();
			return false;
		}

		public void Pose(NoWorkRoomMood mood, Vector3 cat)
		{
			float clock = mood.Clock;
			float breath = Mathf.Sin(clock * 2f) * 0.012f;
			bool isAsleep = mood.Act == NoWorkAct.Bed && clock % BLINK_CYCLE < ASLEEP;
			Relax(isAsleep ? asleep : awake);
			switch (mood.Act)
			{
				case NoWorkAct.Bed:
					facing = HALF_TURN;
					shown.Body.localRotation = NoWorkRig.Turn(-HALF_TURN, 0f);
					shown.Body.localPosition = new Vector3(0f, 1.2f + breath, -0.95f);
					shown.RightLeg.localRotation = NoWorkRig.Turn(0.5f, 0f);
					Arms(-2.7f, -2.7f);
					break;
				case NoWorkAct.Eat:
					facing = HALF_TURN;
					Raise(-0.5f);
					Legs(-1.5f, -1.5f);
					Arms(-0.9f, -1.1f - (Mathf.Abs(Mathf.Sin(clock * 2.4f)) * 0.9f));
					Look(0.12f + (Mathf.Sin(clock * 2.4f) * 0.06f), 0f);
					break;
				case NoWorkAct.Stand:
					Raise(breath);
					Look(0f, Mathf.Sin(clock * 0.8f) * 0.35f);
					break;
				case NoWorkAct.Fridge:
					Face(FRIDGE);
					Raise(breath);
					if (mood.IsFridgeOpen)
					{
						Look(0.18f + (Mathf.Sin(clock * 1.3f) * 0.1f), 0f);
						Arms(0f, clock % 6f > 3f ? -1.9f + (Mathf.Sin(clock * 9f) * 0.2f) : -1.1f);
					}
					break;
				case NoWorkAct.Plant:
					Face(PLANT);
					Raise(breath);
					Arms(0f, mood.Wet > 0f ? -1.35f : -0.1f);
					Look(0.2f, 0f);
					break;
				case NoWorkAct.Fish:
					Face(FISH);
					Raise(breath - 0.1f);
					Arms(0f, mood.Feed > 1.6f ? -1.7f : 0f);
					Look(0.12f, 0f);
					break;
				case NoWorkAct.Cat:
					Face(cat);
					Raise(-0.42f);
					Legs(-1.4f, 0.5f);
					Arms(0f, -1f + (Mathf.Sin(clock * 6f) * 0.22f));
					Look(0.3f, 0f);
					break;
				case NoWorkAct.Window:
					facing = Mathf.PI * 0.82f;
					Raise(breath);
					Look(0f, -0.35f);
					break;
				case NoWorkAct.Desk:
					PoseAtDesk(mood, breath);
					break;
			}
			Place();
		}

		private void PoseAtDesk(NoWorkRoomMood mood, float breath)
		{
			float clock = mood.Clock;
			facing = 0.5f - HALF_TURN;
			Raise(mood.IsFever ? Mathf.Abs(Mathf.Sin(clock * 12f)) * 0.14f : breath);
			if (mood.IsTyping)
			{
				float beat = Mathf.Sin(clock * 38f) * 0.55f;
				Arms(-1.15f + beat, -1.15f - beat);
				Look(Mathf.Sin(clock * 19f) * 0.12f, 0f);
				return;
			}
			Arms(-1.15f, -1.15f);
			Look(0f, Mathf.Sin(clock * 0.7f) * 0.3f);
		}

		private void Raise(float height) => shown.Body.localPosition = Vector3.up * height;
		private void Look(float down, float side) => shown.Head.localRotation = NoWorkRig.Turn(down, side);

		private void Arms(float left, float right)
		{
			shown.LeftArm.localRotation = NoWorkRig.Turn(left, 0f);
			shown.RightArm.localRotation = NoWorkRig.Turn(right, 0f);
		}

		private void Legs(float left, float right)
		{
			shown.LeftLeg.localRotation = NoWorkRig.Turn(left, 0f);
			shown.RightLeg.localRotation = NoWorkRig.Turn(right, 0f);
		}

		private void Face(Vector3 target) => facing = AngleOf(target - position);

		/// <summary>모형 앞면이 -z</summary>
		private static float AngleOf(Vector3 way) => Mathf.Atan2(way.x, -way.z);

		private void Relax(Figure figure)
		{
			if (figure != shown)
			{
				shown.Model.Show(false);
				figure.Model.Show(true);
				shown = figure;
			}
			shown.Body.localPosition = Vector3.zero;
			foreach (Transform part in shown.Parts)
				part.localRotation = Quaternion.identity;
		}

		private void Place()
		{
			shown.Model.Root.localPosition = position;
			shown.Model.Root.localRotation = NoWorkRig.Turn(0f, facing);
		}

		private static Figure Build(RoomModelLibrary models, string name, Transform room)
		{
			RoomModel model = models.Create(name, room);
			Figure figure = new()
			{
				Model = model,
				Body = model.Node("body"),
				Head = model.Node("head"),
				LeftArm = model.Node("armL"),
				RightArm = model.Node("armR"),
				LeftLeg = model.Node("legL"),
				RightLeg = model.Node("legR"),
			};
			figure.Parts = new[] { figure.Body, figure.Head, figure.LeftArm, figure.RightArm, figure.LeftLeg, figure.RightLeg };
			return figure;
		}
	}
}
