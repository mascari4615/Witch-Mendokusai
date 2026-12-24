using System.Collections.Generic;
using Newtonsoft.Json;

namespace WitchMendokusai
{
	/// <summary>방 놀이들이 세이브에 남기는 것. 놀이마다 이름 하나에 하던 판을 글로 통째로</summary>
	public sealed class RoomGameSaveSlice : IFeatureSaveSlice
	{
		public const string KEY = "roomGames";

		[JsonIgnore]
		public string Key => KEY;

		public Dictionary<string, string> Records { get; set; } = new();

		public string Load(string name) => Records.TryGetValue(name, out string record) ? record : string.Empty;
		public void Store(string name, string record) => Records[name] = record;
		public void Reset() => Records.Clear();
		public string Capture() => JsonConvert.SerializeObject(Records);
		public void Restore(string json) => Records = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

		// 옛 세이브에 없던 갈래
		public void RestoreLegacy(GameData saveData)
		{
		}
	}
}
