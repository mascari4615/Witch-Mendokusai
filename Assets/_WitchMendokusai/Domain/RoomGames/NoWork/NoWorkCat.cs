using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>고양이. 방을 어슬렁거리고 가끔 키보드를 밟음</summary>
	public sealed class NoWorkCat
	{
		private const float PACE = 1.3f;
		private const float ARRIVED = 0.06f;
		private const float STAY_AFTER_PET = 2f;
		private const float KEYBOARD_SECONDS = 3f;

		private static readonly Vector3 START = new(2.8f, 0f, -2.2f);
		private static readonly Vector3[] SPOTS = { new(2.8f, 0f, -2.4f), new(-1f, 0f, -2.6f), new(-1.6f, 0f, 1f), new(0.2f, 0f, 1.2f), new(3.4f, 0f, -0.4f) };
		private static readonly Bounds BODY = new(new Vector3(0f, 0.42f, 0f), new Vector3(1.1f, 0.85f, 1.1f));

		private readonly RoomModel model;
		private readonly Transform tail;
		private Vector3 target = START;
		private float rest;
		private float keyboardLeft;
		private float keyboardDepth;

		public NoWorkCat(RoomModelLibrary models, Transform room, NoWorkLight light)
		{
			model = models.Create("cat", room);
			tail = model.Node("tail");
			light.Add(model.Root);
		}

		public Transform Root => model.Root;
		public Vector3 Position => model.Root.localPosition;

		/// <summary>바닥에서의 자리. 키보드를 밟는 동안에도 그대로</summary>
		public Vector3 Floor { get; private set; } = START;
		public bool IsShown => model.Root.gameObject.activeSelf;
		public Bounds Body => new(BODY.center + Position, BODY.size);

		public void Show(bool isShown) => model.Show(isShown);

		public void StepOnKeyboard(float depth)
		{
			keyboardLeft = KEYBOARD_SECONDS;
			keyboardDepth = depth;
		}

		public void ComeDown() => keyboardLeft = 0f;

		/// <summary>isHeld 는 쓰다듬는 중이라 가만히 있음</summary>
		public void Tick(float seconds, float clock, bool isHeld)
		{
			tail.localRotation = NoWorkRig.Turn(0f, 0f, 2.5f + (Mathf.Sin(clock * 2.2f) * 0.4f));
			if (keyboardLeft > 0f)
			{
				keyboardLeft -= seconds;
				model.Root.localPosition = new Vector3(-3.75f, 1.45f, keyboardDepth + (Mathf.Sin(clock * 9f) * 0.3f));
				model.Root.localRotation = NoWorkRig.Turn(0f, Mathf.PI / 2f);
				return;
			}
			rest -= seconds;
			if (isHeld)
			{
				rest = STAY_AFTER_PET;
				target = Floor;
			}
			if (rest < 0f)
			{
				rest = Random.Range(4f, 11f);
				target = NoWorkRig.Pick(SPOTS);
			}
			Vector3 way = target - Floor;
			float left = way.magnitude;
			bool isMoving = left > ARRIVED;
			if (isMoving)
			{
				Floor += way / left * Mathf.Min(left, seconds * PACE);
				// 모형 앞면이 +x
				model.Root.localRotation = NoWorkRig.Turn(0f, Mathf.Atan2(way.z, way.x));
			}
			model.Root.localPosition = Floor + (Vector3.up * (isMoving ? Mathf.Abs(Mathf.Sin(clock * 10f)) * 0.05f : 0f));
		}
	}
}
