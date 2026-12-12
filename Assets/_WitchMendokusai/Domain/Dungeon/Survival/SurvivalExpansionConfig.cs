using UnityEngine;

namespace WitchMendokusai
{
	// 생존 던전 확장 규칙 전체 튜닝 정본 ScriptableObject
	[CreateAssetMenu(fileName = nameof(SurvivalExpansionConfig), menuName = "WM/Survival/" + nameof(SurvivalExpansionConfig))]
	public sealed class SurvivalExpansionConfig : ScriptableObject
	{
		private static SurvivalExpansionConfig cached;
		private static bool searched;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetCache()
		{
			cached = null;
			searched = false;
		}

		public static SurvivalExpansionConfig Current
		{
			get
			{
				if (searched == false)
				{
					searched = true;
					cached = Resources.Load<SurvivalExpansionConfig>(nameof(SurvivalExpansionConfig));
				}
				return cached;
			}
		}

		[Header("카드 시너지 및 오버클럭")]
		[field: SerializeField, Range(0.25f, 3f), Tooltip("카드 시너지 보너스 전체 배율")] public float SynergyBonusMultiplier { get; private set; } = 1f;
		[field: SerializeField, Min(0), Tooltip("만렙 이후 오버클럭 1스택당 공격력 보너스(%)")] public int OverclockDamagePerStack { get; private set; } = 3;
		[field: SerializeField, Min(0), Tooltip("만렙 이후 오버클럭 1스택당 치명타 확률(%)")] public int OverclockCritPerStack { get; private set; } = 2;

		[Header("무기 콤보 초월기")]
		[field: SerializeField, Min(5), Tooltip("무기 초월 폭발 발동에 필요한 적중 횟수")] public int OverdriveHitsRequired { get; private set; } = 45;
		[field: SerializeField, Min(1f), Tooltip("무기 초월 폭발 피해 배율")] public float OverdriveDamageMultiplier { get; private set; } = 1.75f;
		[field: SerializeField, Min(0.5f), Tooltip("무기 초월 폭발 반경 (m)")] public float OverdriveRadius { get; private set; } = 3.2f;

		[Header("원소 반응 연쇄")]
		[field: SerializeField, Min(0.5f), Tooltip("과부하(화상+감전) 폭발 반경 (m)")] public float OverloadRadius { get; private set; } = 3.0f;
		[field: SerializeField, Range(0.01f, 0.3f), Tooltip("과부하 최대 체력 비례 피해")] public float OverloadMaxHpPercent { get; private set; } = 0.06f;
		[field: SerializeField, Min(1), Tooltip("과부하 최소 피해")] public int OverloadMinDamage { get; private set; } = 15;
		[field: SerializeField, Range(0.01f, 0.3f), Tooltip("파쇄(빙결+출혈) 최대 체력 비례 피해")] public float ShatterMaxHpPercent { get; private set; } = 0.08f;
		[field: SerializeField, Min(1), Tooltip("파쇄 최소 피해")] public int ShatterMinDamage { get; private set; } = 20;
		[field: SerializeField, Min(0.5f), Tooltip("부식(중독+표식) 폭발 반경 (m)")] public float CorrosionRadius { get; private set; } = 2.2f;
		[field: SerializeField, Range(0.01f, 0.3f), Tooltip("부식 최대 체력 비례 피해")] public float CorrosionMaxHpPercent { get; private set; } = 0.05f;
		[field: SerializeField, Min(1), Tooltip("부식 최소 피해")] public int CorrosionMinDamage { get; private set; } = 12;
		[field: SerializeField, Range(0.05f, 1f), Tooltip("보스 대상 원소 반응 비례 피해 계수")] public float ElementalBossRatio { get; private set; } = 0.25f;

		[Header("정예 및 보스 약점 피해")]
		[field: SerializeField, Range(0.005f, 0.2f), Tooltip("정예 약점 적중 최대 체력 비례 피해")] public float WeaknessNormalMaxHpPercent { get; private set; } = 0.04f;
		[field: SerializeField, Range(0.005f, 0.1f), Tooltip("보스 약점 적중 최대 체력 비례 피해")] public float WeaknessBossMaxHpPercent { get; private set; } = 0.015f;
		[field: SerializeField, Min(1), Tooltip("약점 적중 최소 추가 피해")] public int WeaknessMinDamage { get; private set; } = 8;

		[Header("오버타임 스케일링")]
		[field: SerializeField, Min(0f), Tooltip("오버타임 분당 적 체력 선형 증가")] public float OvertimeHealthLinearPerMin { get; private set; } = 0.25f;
		[field: SerializeField, Min(0f), Tooltip("오버타임 분당 적 체력 2차 증가")] public float OvertimeHealthQuadPerMin { get; private set; } = 0.03f;
		[field: SerializeField, Min(0f), Tooltip("오버타임 분당 적 공격력 증가")] public float OvertimeDamagePerMin { get; private set; } = 0.15f;
		[field: SerializeField, Min(0f), Tooltip("오버타임 분당 스폰 배율 증가")] public float OvertimeSpawnRatePerMin { get; private set; } = 0.12f;
		[field: SerializeField, Min(1f), Tooltip("오버타임 스폰 배율 상한")] public float OvertimeMaxSpawnRate { get; private set; } = 3.0f;
		[field: SerializeField, Min(0f), Tooltip("오버타임 분당 냥 보상 보너스")] public float OvertimeNyangBonusPerMin { get; private set; } = 0.20f;

		[Header("도전의 종, 피의 제단, 제약 시너지")]
		[field: SerializeField, Min(5f), Tooltip("도전의 종 지속 시간 (초)")] public float ChallengeBellDurationSeconds { get; private set; } = 30f;
		[field: SerializeField, Min(1f), Tooltip("도전의 종 활성 시 스폰 배율")] public float ChallengeBellSpawnMultiplier { get; private set; } = 2.0f;
		[field: SerializeField, Min(0f), Tooltip("피의 제단 1회당 희귀도 행운 보너스")] public float BloodAltarLuckPerUse { get; private set; } = 0.5f;
		[field: SerializeField, Min(0f), Tooltip("피의 제단 행운 보너스 상한")] public float BloodAltarMaxLuck { get; private set; } = 2.5f;
		[field: SerializeField, Min(0f), Tooltip("제약 2개 이상 추가 1개당 냥 보상 배율 증가")] public float ConstraintSynergyBonusPerExtra { get; private set; } = 0.15f;

		private void OnValidate()
		{
			SynergyBonusMultiplier = Mathf.Clamp(SynergyBonusMultiplier, 0.25f, 3f);
			OverclockDamagePerStack = Mathf.Max(0, OverclockDamagePerStack);
			OverclockCritPerStack = Mathf.Max(0, OverclockCritPerStack);
			OverdriveHitsRequired = Mathf.Max(5, OverdriveHitsRequired);
			OverdriveDamageMultiplier = Mathf.Max(1f, OverdriveDamageMultiplier);
			OverdriveRadius = Mathf.Max(0.5f, OverdriveRadius);
			OverloadRadius = Mathf.Max(0.5f, OverloadRadius);
			OverloadMaxHpPercent = Mathf.Clamp(OverloadMaxHpPercent, 0.01f, 0.3f);
			OverloadMinDamage = Mathf.Max(1, OverloadMinDamage);
			ShatterMaxHpPercent = Mathf.Clamp(ShatterMaxHpPercent, 0.01f, 0.3f);
			ShatterMinDamage = Mathf.Max(1, ShatterMinDamage);
			CorrosionRadius = Mathf.Max(0.5f, CorrosionRadius);
			CorrosionMaxHpPercent = Mathf.Clamp(CorrosionMaxHpPercent, 0.01f, 0.3f);
			CorrosionMinDamage = Mathf.Max(1, CorrosionMinDamage);
			ElementalBossRatio = Mathf.Clamp(ElementalBossRatio, 0.05f, 1f);
			WeaknessNormalMaxHpPercent = Mathf.Clamp(WeaknessNormalMaxHpPercent, 0.005f, 0.2f);
			WeaknessBossMaxHpPercent = Mathf.Clamp(WeaknessBossMaxHpPercent, 0.005f, 0.1f);
			WeaknessMinDamage = Mathf.Max(1, WeaknessMinDamage);
			OvertimeMaxSpawnRate = Mathf.Max(1f, OvertimeMaxSpawnRate);
			ChallengeBellDurationSeconds = Mathf.Max(5f, ChallengeBellDurationSeconds);
			ChallengeBellSpawnMultiplier = Mathf.Max(1f, ChallengeBellSpawnMultiplier);
			BloodAltarMaxLuck = Mathf.Max(BloodAltarLuckPerUse, BloodAltarMaxLuck);
		}
	}
}
