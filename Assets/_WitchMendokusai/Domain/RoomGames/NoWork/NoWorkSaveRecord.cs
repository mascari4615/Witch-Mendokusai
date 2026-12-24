using Newtonsoft.Json.Utilities;

namespace WitchMendokusai
{
	/// <summary>세이브에 글로 남기는 판. 난수까지 이어져야 다시 열어도 같은 흐름</summary>
	public sealed class NoWorkSaveRecord
	{
		static NoWorkSaveRecord()
		{
			// 값 타입 목록이라 IL2CPP 가 코드를 미리 안 만듦. 나머지 타입은 RoomGameJson 이 보장
			AotHelper.EnsureList<NoWorkSpot>();
		}

		public NoWorkState State { get; set; }
		public int Random { get; set; }

		/// <summary>하던 판이 없으면 새 판</summary>
		public static NoWorkSaveRecord Read(string text, NoWorkContent content) => text.Length > 0
			? RoomGameJson.Read<NoWorkSaveRecord>(text)
			: new NoWorkSaveRecord { State = NoWorkState.CreateNew(content), Random = System.Environment.TickCount };

		public static string Write(NoWorkState state, NoWorkRandom random) => RoomGameJson.Write(new NoWorkSaveRecord { State = state, Random = random.State });
	}
}
