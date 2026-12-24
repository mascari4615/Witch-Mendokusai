using Newtonsoft.Json;
using Newtonsoft.Json.Utilities;

namespace WitchMendokusai
{
	/// <summary>규칙 자료와 하던 판을 글로 읽고 씀. 자료 타입의 가지치기 보존은 Core/link.xml</summary>
	public static class RoomGameJson
	{
		static RoomGameJson()
		{
			// 반사로 생성하는 목록과 사전의 IL2CPP 제네릭 코드 생성 보장 (AugmentDefenseContentLoader 와 같은 까닭)
			AotHelper.EnsureList<RentDayItemKind>();
			AotHelper.EnsureList<NoWorkPerkKind>();
			AotHelper.EnsureList<double>();
			AotHelper.EnsureList<int>();
			AotHelper.EnsureDictionary<RentDayItemKind, RentDayTally>();
			AotHelper.EnsureDictionary<NoWorkUpgradeKind, int>();
			AotHelper.EnsureDictionary<NoWorkPerkKind, int>();
		}

		public static T Read<T>(string text) => JsonConvert.DeserializeObject<T>(text);
		public static string Write(object value) => JsonConvert.SerializeObject(value);
	}
}
