namespace WitchMendokusai
{
	/// <summary>사람이 지금 하는 것</summary>
	public enum NoWorkAct
	{
		Bed = 0,
		Eat = 1,
		Window = 2,
		Stand = 3,
		Fridge = 4,
		Plant = 5,
		Fish = 6,
		Cat = 7,
		Desk = 8,
	}

	/// <summary>눌러서 쓰는 방 물건</summary>
	public enum NoWorkThing
	{
		Fridge = 0,
		Bed = 1,
		Table = 2,
		Plant = 3,
		Lamp = 4,
		Window = 5,
		Cat = 6,
		Fish = 7,
		Monitor = 8,
	}

	/// <summary>방의 지금 모습. 규칙과 무관해 저장하지 않음. 움직임은 여럿이 읽고 고치는 것은 NoWorkRoomActions</summary>
	public sealed class NoWorkRoomMood
	{
		public NoWorkAct Act { get; set; } = NoWorkAct.Bed;
		public bool IsWalking { get; set; }
		public bool IsFridgeOpen { get; set; }
		public bool IsCurtainOpen { get; set; } = true;
		public bool IsLampOn { get; set; } = true;

		/// <summary>물 주는 중, 먹이 주는 중, 쓰다듬는 중의 남은 시간 (초)</summary>
		public float Wet { get; set; }
		public float Feed { get; set; }
		public float Pet { get; set; }

		/// <summary>방금 빨리를 눌러 두드리는 중</summary>
		public bool IsTyping { get; set; }
		public bool IsFever { get; set; }

		/// <summary>화면 시간 (초). 규칙이 멈춘 동안에도 흐름</summary>
		public float Clock { get; set; }
	}
}
