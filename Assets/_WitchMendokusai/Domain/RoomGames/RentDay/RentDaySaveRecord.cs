using System;
using Newtonsoft.Json;

namespace WitchMendokusai
{
	/// <summary>놀이 하나에 남는 것. 하던 판과 최고 기록</summary>
	public sealed class RentDaySaveRecord
	{
		public RentDayRun Run { get; set; }
		public int Best { get; set; }

		[JsonIgnore]
		public bool CanResume => Run != null && Run.IsLost == false;
	}

	/// <summary>놀이마다 따로 적어 둠. 하나를 하다 다른 것을 해도 안 지워짐</summary>
	public sealed class RentDaySaves
	{
		private readonly RoomGameContext context;

		public RentDaySaves(RoomGameContext context) => this.context = context;

		public RentDaySaveRecord Load(RentDayMode mode)
		{
			string text = context.Load(KeyOf(mode));
			return text.Length > 0 ? RoomGameJson.Read<RentDaySaveRecord>(text) : new RentDaySaveRecord();
		}

		public void Store(RentDayRun run, int best) =>
			context.Store(KeyOf(run.Mode), RoomGameJson.Write(new RentDaySaveRecord { Run = run, Best = best }));

		private static string KeyOf(RentDayMode mode) => $"rentDay.{mode}";
	}
}
