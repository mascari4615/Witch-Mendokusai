using Newtonsoft.Json;

namespace WitchMendokusai
{
	/// <summary>투기장 갈래가 세이브에 남기는 것. 리그 하나</summary>
	public sealed class ArenaSaveSlice : IFeatureSaveSlice
	{
		public const string KEY = "arena";

		public string Key => KEY;

		public LeagueSave League { get; private set; } = new();

		public void Reset() => League = new LeagueSave();

		public string Capture() => JsonConvert.SerializeObject(League);

		public void Restore(string json) => League = JsonConvert.DeserializeObject<LeagueSave>(json);

		public void RestoreLegacy(GameData saveData)
		{
			// 조각이 생기기 전 투기장은 남기던 것이 없음
			Reset();
		}
	}
}
