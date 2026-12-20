using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>팀 하나의 출전 명단</summary>
	[Serializable]
	public class LeagueTeamData
	{
		[Serializable]
		public class Member
		{
			[field: SerializeField] public LeagueFighterSO Source { get; private set; }
			[field: SerializeField] public LeagueSlot Slot { get; private set; }
		}

		[field: SerializeField] public string TeamName { get; private set; } = string.Empty;
		[field: SerializeField] public List<Member> Members { get; private set; } = new();
	}

	/// <summary>마계 투기장 리그의 규칙 수치, 명부와 대진, 무대, 화면 모양을 한데 묶음</summary>
	[CreateAssetMenu(fileName = nameof(LeagueSettingsSO), menuName = "WM/Arena/League Settings")]
	public class LeagueSettingsSO : ScriptableObject
	{
		[field: SerializeField] public LeagueRuleSettings Rules { get; private set; } = new();
		[field: SerializeField] public LeagueClubRules ClubRules { get; private set; } = new();
		[field: SerializeField, Tooltip("모든 선수. 순서가 스카우트가 후보를 도는 순서")] public List<LeagueFighterSO> Fighters { get; private set; } = new();
		[field: SerializeField, Tooltip("처음 받는 팀")] public LeagueTeamData StartingTeam { get; private set; } = new();
		[field: SerializeField, Tooltip("지역 리그 상대. 라운드 순서")] public List<LeagueTeamData> RegionalTeams { get; private set; } = new();
		[field: SerializeField, Tooltip("상위 결선의 남는 자리를 채우는 팀")] public List<LeagueTeamData> UpperTeams { get; private set; } = new();
		[field: SerializeField] public LeagueStageSettings Stage { get; private set; } = new();
		[field: SerializeField] public LeagueHudSettings Hud { get; private set; } = new();
		[field: SerializeField] public LeaguePortraitSettings Portrait { get; private set; } = new();

		/// <summary>순수 규칙이 읽는 명부와 대진으로 옮김</summary>
		public LeagueCatalog CreateCatalog() => new()
		{
			MatchRules = Rules,
			ClubRules = ClubRules,
			Fighters = Fighters.ConvertAll(source => new LeagueCatalogFighter
			{
				Key = source.Key,
				Fighter = source.Fighter,
				DefaultPlan = source.DefaultPlan,
				RecruitCost = source.RecruitCost,
			}),
			StartingLineup = CreateLineup(StartingTeam),
			RegionalOpponents = RegionalTeams.ConvertAll(CreateOpponent),
			UpperOpponents = UpperTeams.ConvertAll(CreateOpponent),
		};

		public LeagueFighterSO FindFighter(string fighterKey) =>
			Fighters.Find(source => source.Key == fighterKey)
			?? throw new InvalidOperationException($"{name} 명부에 없는 선수 '{fighterKey}'");

		private static LeagueOpponent CreateOpponent(LeagueTeamData team) => new() { Name = team.TeamName, Lineup = CreateLineup(team) };

		private static List<LeagueLineupSlot> CreateLineup(LeagueTeamData team) =>
			team.Members.ConvertAll(member => new LeagueLineupSlot { FighterKey = member.Source.Key, Slot = member.Slot });
	}

	[Serializable]
	public class LeagueStageSettings
	{
		[field: SerializeField, Tooltip("바닥. 무대 가운데가 원점")] public GameObject FloorPrefab { get; private set; }
		[field: SerializeField, Tooltip("우리 편 발밑 원. 프리팹의 높이가 바닥에서 뜬 높이")] public GameObject HomeMarker { get; private set; }
		[field: SerializeField, Tooltip("상대 편 발밑 원")] public GameObject AwayMarker { get; private set; }
		[field: SerializeField] public GameObject HitEffect { get; private set; }
		[field: SerializeField] public GameObject SupportEffect { get; private set; }
		[field: SerializeField, Min(0.1f)] public float EffectSeconds { get; private set; } = 2f;
		[field: SerializeField, Tooltip("효과가 터지는 높이")] public float EffectHeight { get; private set; } = 0.8f;

		[field: Header("자리")]
		[field: SerializeField, Min(0f), Tooltip("가운데에서 앞줄까지")] public float FrontRowDistance { get; private set; } = 2.1f;
		[field: SerializeField, Min(0f), Tooltip("가운데에서 뒷줄까지")] public float BackRowDistance { get; private set; } = 4.1f;
		[field: SerializeField, Min(0f), Tooltip("세로 칸 사이")] public float ColumnSpacing { get; private set; } = 2f;
		[field: SerializeField, Tooltip("안쪽 칸일수록 옆으로 밀어 서로 가리지 않게")] public float ColumnStagger { get; private set; } = 0.6f;
		[field: SerializeField, Range(0f, 90f), Tooltip("서 있을 때 상대보다 카메라 쪽으로 튼 각도")] public float IdleTurnToCamera { get; private set; } = 35f;

		[field: Header("시간 (1배속, 초)")]
		[field: SerializeField, Min(0f)] public float OpeningSeconds { get; private set; } = 1.2f;
		[field: SerializeField, Min(0.1f)] public float ActionSeconds { get; private set; } = 1.1f;
		[field: SerializeField, Min(0f), Tooltip("행동 시작부터 맞는 순간까지")] public float LandingSeconds { get; private set; } = 0.5f;
		[field: SerializeField, Min(0.1f)] public float StatusSeconds { get; private set; } = 0.6f;
		[field: SerializeField, Min(0f), Tooltip("마지막 공격 뒤 결과 화면까지")] public float EndingSeconds { get; private set; } = 1.6f;

		[field: Header("움직임")]
		[field: SerializeField, Min(0f), Tooltip("때릴 때 상대 앞에 멈추는 거리")] public float AttackReach { get; private set; } = 1.1f;
		[field: SerializeField, Min(0.01f)] public float ApproachSeconds { get; private set; } = 0.3f;
		[field: SerializeField, Min(0.01f)] public float ReturnSeconds { get; private set; } = 0.3f;
		[field: SerializeField, Min(0.01f)] public float TurnSmoothTime { get; private set; } = 0.08f;
		[field: SerializeField, Range(0f, 90f), Tooltip("쓰러졌을 때 뒤로 넘어간 각도")] public float DownAngle { get; private set; } = 80f;
		[field: SerializeField, Min(0.01f)] public float DownSmoothTime { get; private set; } = 0.12f;
	}

	/// <summary>관리 화면 얼굴을 찍는 카메라</summary>
	[Serializable]
	public class LeaguePortraitSettings
	{
		[field: SerializeField, Min(16)] public int TextureSize { get; private set; } = 256;
		[field: SerializeField, Range(1f, 90f)] public float FieldOfView { get; private set; } = 20f;
		[field: SerializeField, Min(0.1f), Tooltip("머리에서 카메라까지")] public float Distance { get; private set; } = 3f;
		[field: SerializeField, Tooltip("머리 뼈보다 얼마나 위를 보는지")] public float LookHeight { get; private set; } = 0.25f;
		[field: SerializeField, Range(-90f, 90f), Tooltip("정면에서 옆으로 돈 각도")] public float CameraYaw { get; private set; } = 18f;
		[field: SerializeField] public Color Background { get; private set; } = new(0.2f, 0.17f, 0.29f);
		[field: SerializeField, Tooltip("카메라가 보는 쪽에서 아래로, 옆으로 돌린 빛의 각도")] public Vector3 LightAngles { get; private set; } = new(30f, -30f, 0f);
		[field: SerializeField] public Color LightColor { get; private set; } = Color.white;
		[field: SerializeField, Min(0f)] public float LightIntensity { get; private set; } = 1f;
		[field: SerializeField, Tooltip("그늘에도 고르게 드는 빛")] public Color AmbientColor { get; private set; } = new(0.55f, 0.55f, 0.6f);
	}

	[Serializable]
	public class LeagueHudSettings
	{
		[field: SerializeField, Tooltip("앞에서부터 차례로 입힘")] public List<StyleSheet> Styles { get; private set; } = new();
		[field: SerializeField, Min(1f)] public float ReferenceHeight { get; private set; } = 1080f;
		[field: SerializeField, Min(1f)] public float MinimumWidth { get; private set; } = 1440f;
		[field: SerializeField, Tooltip("발에서 이름표까지")] public float PlateHeight { get; private set; } = 1.75f;
		[field: SerializeField, Tooltip("발에서 피해 숫자까지")] public float NumberHeight { get; private set; } = 1.1f;
		[field: SerializeField, Min(1)] public int NumberMilliseconds { get; private set; } = 900;
		[field: SerializeField, Tooltip("속도 단추가 도는 배속")] public List<float> Speeds { get; private set; } = new() { 1f, 2f, 4f };
		[field: SerializeField, Range(1, 100), Tooltip("작전 조건의 체력 기준을 한 번에 바꾸는 폭 (%)")] public int PlanThresholdStep { get; private set; } = 5;
		[field: SerializeField, Min(0f)] public float FocusOverlapTolerance { get; private set; } = 6f;
		[field: SerializeField, Min(0f)] public float FocusAcrossWeight { get; private set; } = 2f;
	}
}
