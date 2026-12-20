using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>유닛이나 적이 쓰는 본편 모델. 캐릭터와 몬스터 중 한 쪽만 채움</summary>
	[Serializable]
	public class AugmentDefenseModelArt
	{
		[field: SerializeField, Tooltip("본편 캐릭터 (PlayerAvatarModels 의 Id). 몬스터면 비움")] public string AvatarModelId { get; private set; } = string.Empty;
		[field: SerializeField, Tooltip("본편 몬스터의 3D 몸. 캐릭터면 비움")] public GameObject MonsterBody { get; private set; }
		[field: SerializeField, Min(0.1f), Tooltip("무대에서의 키 (m)")] public float Height { get; private set; } = 1.3f;

		public string Name => MonsterBody == null ? AvatarModelId : MonsterBody.name;
	}
}
