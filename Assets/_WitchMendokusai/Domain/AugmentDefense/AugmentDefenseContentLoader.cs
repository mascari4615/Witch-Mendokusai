using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Utilities;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>규칙 자료와 배경 자료 읽기. 자료 타입의 가지치기 보존은 Core/link.xml</summary>
	public static class AugmentDefenseContentLoader
	{
		static AugmentDefenseContentLoader()
		{
			// 반사로 생성하는 목록의 IL2CPP 제네릭 코드 생성 보장 (AspectPuzzleLoader 와 같은 까닭)
			AotHelper.EnsureList<AugmentDefenseWaveDefinition>();
			AotHelper.EnsureList<AugmentDefensePoint>();
			AotHelper.EnsureList<AugmentDefenseObstacle>();
			AotHelper.EnsureList<AugmentDefenseCell>();
			AotHelper.EnsureList<AugmentDefenseAttackDefinition>();
			AotHelper.EnsureList<AugmentDefenseEnemyDefinition>();
			AotHelper.EnsureList<AugmentDefenseSynergyDefinition>();
			AotHelper.EnsureList<AugmentDefenseAugmentDefinition>();
			AotHelper.EnsureList<AugmentDefenseUnitDefinition>();
			AotHelper.EnsureList<AugmentDefenseTerrainDefinition>();
			AotHelper.EnsureList<AugmentDefenseCourtyardBlock>();
			AotHelper.EnsureList<double>();
			AotHelper.EnsureList<float>();
		}

		public static AugmentDefenseContent LoadContent(TextAsset asset) =>
			JsonConvert.DeserializeObject<AugmentDefenseContent>(asset.text);

		public static List<AugmentDefenseCourtyardBlock> LoadCourtyard(TextAsset asset) =>
			JsonConvert.DeserializeObject<List<AugmentDefenseCourtyardBlock>>(asset.text);
	}
}
