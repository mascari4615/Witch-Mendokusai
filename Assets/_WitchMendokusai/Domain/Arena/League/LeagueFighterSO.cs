using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>리그 선수 한 명의 원본. 능력치, 기본 작전, 겉모습</summary>
	[CreateAssetMenu(fileName = nameof(LeagueFighterSO), menuName = "WM/Arena/League Fighter")]
	public class LeagueFighterSO : ScriptableObject
	{
		[field: SerializeField, Tooltip("저장 키. 한 번 정하면 바꾸지 않음")] public string Key { get; private set; } = string.Empty;
		[field: SerializeField, Tooltip("이름, 속성, 역할, 능력치, 기술")] public LeagueFighter Fighter { get; private set; } = new();
		[field: SerializeField, Tooltip("따로 짜지 않았을 때 쓰는 작전")] public LeaguePlan DefaultPlan { get; private set; } = new();
		[field: SerializeField, Min(0), Tooltip("영입에 드는 자금")] public int RecruitCost { get; private set; }
		[field: SerializeField, Tooltip("PlayerAvatarModels 의 Id")] public string AvatarModelId { get; private set; } = string.Empty;
	}
}
