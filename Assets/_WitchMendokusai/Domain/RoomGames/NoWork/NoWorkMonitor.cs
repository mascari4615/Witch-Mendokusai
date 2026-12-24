using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>AI 하나의 모니터. 구워진 화면은 한 장뿐이라, 바뀌는 화면은 그림 시트의 한 칸을 그 자리에 띄움</summary>
	public sealed class NoWorkMonitor
	{
		// 한 칸 (64 x 64) 의 가운데 64 x 44 가 화면 1.46 x 1.01 m 에 딱 맞는 크기
		private static readonly Vector3 SCREEN_SIZE = new(1.46f, 1.47f, 1f);
		// 바탕판과 겹쳐 깜빡이지 않게 앞으로
		private static readonly Vector3 IN_FRONT = new(0f, 0f, -0.004f);

		private readonly RoomModel model;
		private readonly RoomIcons icons;
		private readonly SpriteRenderer screen;
		private readonly int slot;
		private string shown = string.Empty;

		public NoWorkMonitor(RoomModelLibrary models, RoomIcons icons, Transform room, int slot, NoWorkLight light)
		{
			this.icons = icons;
			this.slot = slot;
			model = models.Create($"nowork/mon{slot}", room);
			Body = model.Node("mon");
			light.Add(model.Root);

			Transform baked = model.Node("screen");
			foreach (Transform part in baked)
				part.gameObject.SetActive(false);
			Transform picture = NoWorkRig.Group(baked, "Picture");
			picture.localPosition = IN_FRONT;
			picture.localScale = SCREEN_SIZE;
			screen = picture.gameObject.AddComponent<SpriteRenderer>();
			Bounds = NoWorkRig.BoundsIn(room, Body);
			Depth = Body.localPosition.z;
			Watch(NoWorkJobPhase.Working, 0f);
		}

		public Transform Body { get; }
		public Bounds Bounds { get; }
		public float Depth { get; }
		public bool IsShown => model.Root.gameObject.activeSelf;

		public void Show(bool isShown) => model.Show(isShown);

		public void Watch(NoWorkJobPhase phase, float clock)
		{
			string name = NoWorkArt.Maker("screen", slot, phase, clock);
			if (name == shown)
				return;
			shown = name;
			screen.sprite = icons.Get(name);
		}
	}
}
