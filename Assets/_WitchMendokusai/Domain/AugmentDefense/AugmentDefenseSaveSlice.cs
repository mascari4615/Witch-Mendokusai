using System;
using Newtonsoft.Json;

namespace WitchMendokusai
{
	/// <summary>증강 타워 디펜스가 세이브에 남기는 것. 최고 기록뿐이고 하던 판은 남기지 않음</summary>
	public sealed class AugmentDefenseSaveSlice : IFeatureSaveSlice
	{
		public const string KEY = "augmentDefense";

		[JsonIgnore]
		public string Key => KEY;

		/// <summary>막아 낸 가장 먼 라운드</summary>
		public int BestWave { get; set; }

		/// <summary>끝까지 막은 횟수</summary>
		public int Clears { get; set; }

		public void Record(int clearedWave, bool isWon)
		{
			BestWave = Math.Max(BestWave, clearedWave);
			if (isWon)
				Clears++;
		}

		public void Reset()
		{
			BestWave = 0;
			Clears = 0;
		}

		public string Capture() => JsonConvert.SerializeObject(this);

		public void Restore(string json)
		{
			AugmentDefenseSaveSlice loaded = JsonConvert.DeserializeObject<AugmentDefenseSaveSlice>(json);
			BestWave = loaded.BestWave;
			Clears = loaded.Clears;
		}

		// 옛 세이브에 없던 갈래
		public void RestoreLegacy(GameData saveData)
		{
		}
	}
}
