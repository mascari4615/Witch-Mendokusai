using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 한 순간의 흔들림, 전역 정지, 조각과 고리
	[Serializable]
	public class FeelMoment
	{
		[Min(0f)] public float Shake;
		[Min(0f), Tooltip("실제 시간 초")] public float Hitstop;
		[Range(0.01f, 1f)] public float HitstopScale = 0.05f;
		[Min(0)] public int Shards;
		[Min(0f)] public float ShardSpeed = 4f;
		[Min(0.01f)] public float ShardLife = 0.35f;
		[Min(0.01f)] public float ShardSize = 0.18f;
		[Min(0f), Tooltip("충돌 순간 번쩍이는 빛 덩이의 지름 (월드 단위). 0 이면 없음")] public float FlashSize;
		[Min(0.01f), Tooltip("번쩍임 수명 초")] public float FlashLife = 0.12f;
		[Min(0f)] public float RingSize;
		[Min(0.01f)] public float RingLife = 0.3f;
		public Color Color = Color.white;

		// 같은 값에 색만 바꾼 사본 (숙련 막대 색)
		public FeelMoment WithColor(Color color)
		{
			FeelMoment copy = (FeelMoment)MemberwiseClone();
			copy.Color = color;
			return copy;
		}
	}

	// 플레이어 탄의 가시성. 게임 카메라 거리에서 한눈에 보이는 크기와 대비 (스킬 design-wm 연출 가시성 기준)
	// 길이 단위는 월드 단위. 수치는 BulletGlow 가 매 발사마다 읽음
	[Serializable]
	public class BulletLook
	{
		[Tooltip("끄면 탄이 프리팹 그림만 보임")] public bool Enabled = true;
		[Min(0.05f), Tooltip("기본 1단계 탄 알맹이 지름 (강화 시 자동 확대)")] public float CoreDiameter = 0.16f;
		[Min(0.05f), Tooltip("기본 1단계 탄 알맹이 진행 방향 길이")] public float CoreLength = 0.68f;
		[ColorUsage(false, true), Tooltip("알맹이 색. 빛탄 색보다 밝게 (흰 핵)")] public Color CoreColor = new(1f, 0.98f, 0.88f, 1f);
		[Min(0.1f), Tooltip("기본 1단계 탄 후광 지름 (심플한 기본공격, 강화 시 단계 확대)")] public float HaloDiameter = 0.56f;
		public Color HaloColor = new(1f, 0.72f, 0.25f, 0.62f);
		[Min(0.01f), Tooltip("기본 1단계 꼬리 잔상 초")] public float TrailSeconds = 0.13f;
		[Min(0.01f), Tooltip("기본 1단계 꼬리 머리 쪽 굵기")] public float TrailWidth = 0.12f;
		public Color TrailColor = new(1f, 0.82f, 0.42f, 0.72f);
		[Tooltip("발사 순간 총구 섬광 (기본은 절제, 강화 시 확대)")] public FeelMoment Muzzle = new() { FlashSize = 0.45f, FlashLife = 0.06f, Shards = 2, ShardSpeed = 6f, ShardLife = 0.1f, ShardSize = 0.11f, Color = new Color(1f, 0.92f, 0.6f, 0.85f) };
		[Min(0), Tooltip("초당 총구 섬광 상한. 탄이 많을 때 섬광이 화면을 덮지 않게")] public int MuzzlePerSecond = 14;
	}

	[Serializable]
	public class ExpGemTier
	{
		[Min(0), Tooltip("이 경험치 이상이면 이 등급")] public int MinValue;
		[Min(0.1f)] public float Scale = 1f;
		public Color Color = Color.white;
		[Min(0f)] public float Emission = 3f;
	}

	[Serializable]
	public class SwordPattern
	{
		[Min(0.1f), Tooltip("적을 노리는 최대 거리")] public float TargetRange = 9f;
		[Min(0f), Tooltip("이동 방향 쪽 적을 이 거리만큼 가깝게 취급")] public float ForwardBias = 2.5f;
		[Min(0f), Tooltip("노릴 적이 모자랄 때 벌리는 각도")] public float FanDegrees = 35f;
		[Min(1), Tooltip("진화 뒤 이 횟수마다 전방위 베기")] public int ResonanceBurstEvery = 4;
		[Min(1)] public int ResonanceBurstSlashes = 6;
		[Min(0), Tooltip("전방위 베기 추가 피해")] public int ResonanceBurstDamage = 10;
	}

	[Serializable]
	public class WeaponHitColor
	{
		public int EquipmentId;
		public Color Color = Color.white;
	}

	// 영구 강화 중 레벨 값만으로 정해지지 않는 규칙 수치
	[Serializable]
	public class UpgradeTuning
	{
		[Min(0.1f), Tooltip("체력 재생 주기 초. 주기마다 HP_REGENERATION 만큼 회복")] public float HpRegenInterval = 20f;
		[Range(0.01f, 1f), Tooltip("부활 체력, 최대 체력 대비 비율")] public float ReviveHealthRatio = 0.5f;
		[Min(0f), Tooltip("부활 직후 무적 초")] public float ReviveInvincibility = 3f;
		[Min(1f), Tooltip("INVINCIBLE_TIME 스탯에서 1초에 해당하는 값")] public float InvincibleTimeStatPerSecond = 1000f;
	}

	[CreateAssetMenu(fileName = nameof(SurvivalFeelConfig), menuName = "WM/Variable/" + nameof(SurvivalFeelConfig))]
	public class SurvivalFeelConfig : ScriptableObject
	{
		[Header("Materials")]
		public Material ShardMaterial;
		public Material RingMaterial;
		[Tooltip("충돌 번쩍임과 탄 후광. 덮어 칠하는 빛 (WM/FxGlowParticle 흐릿한 원)")] public Material FlashMaterial;
		[Tooltip("탄 알맹이. 단색 밝은 재질 (URP Unlit)")] public Material BulletCoreMaterial;
		[Tooltip("탄 꼬리. WM/FxGlowParticle 띠")] public Material BulletTrailMaterial;

		[Header("Player bullet look")]
		public BulletLook PlayerBullet = new();

		[Header("Player hit flash")]
		public RuntimeAnimatorController PlayerHitFlashController;
		[Range(0f, 1f), Tooltip("피격 때 화면 전체 빨강의 세기 배율")] public float PlayerHitFlashStrength = 0.3f;
		[Tooltip("피격 화면 흔들림, 정지, 가장자리 빨강, 몸 번쩍임 (사용자 2026-11-21 피격 연출 약함)")] public PlayerHitFeelSettings PlayerHit = new();
		[Tooltip("세기 줄이기. 궁극기 화면 연출과 같은 에셋 (UltFeel_Comfort). 흔들림, 번쩍임, 정지에 곱함. 비우면 그대로")] public UltimateFeelComfort Comfort;

		[Header("Shake limit")]
		[Min(0f), Tooltip("쌓인 흔들림 상한. 대량 적에서 이 이상 쌓이지 않는다")] public float ShakeCap = 0.9f;
		[Min(0f), Tooltip("초당 빠지는 흔들림 양")] public float ShakeDecay = 2.5f;
		[Min(0f), Tooltip("적중과 처치 흔들림의 최소 간격")] public float SmallShakeInterval = 0.12f;

		[Header("Rate limit")]
		[Min(0f), Tooltip("처치 전역 정지 최소 간격")] public float KillHitstopInterval = 1.2f;
		[Min(0f), Tooltip("치명타 전역 정지 최소 간격")] public float CritHitstopInterval = 0.35f;
		[Min(0), Tooltip("초당 조각 터뜨리기 상한. 넘으면 고리와 조각을 생략")] public int BurstsPerSecond = 30;
		[Min(1)] public int MaxParticles = 800;
		[Min(0.1f), Tooltip("엘리트 주변 조각 주기")] public float EliteAuraInterval = 0.12f;
		[Min(0.1f)] public float EliteRingInterval = 0.9f;
		public float ImpactHeight = 0.6f;
		[Min(0f), Tooltip("조각 시작 위치 흩어짐")] public float ShardOriginSpread = 0.45f;
		[Min(0f), Tooltip("조각 속도 감쇠 (초당). 속도 상한으로 묶지 않음")] public float ShardDrag = 2.5f;
		[Range(0f, 1f), Tooltip("조각 위쪽 성분 최대치. 낮을수록 바닥을 따라 퍼짐")] public float ShardLift = 0.35f;
		[Range(0f, 1f), Tooltip("조각 방향 칸 안 흔들림. 0이면 등간격")] public float ShardAngleJitter = 0.8f;

		[Header("Sound limit")]
		[Min(1), Tooltip("같은 줍기 소리는 이 프레임 수에 한 번 (mc29)")] public int SameSoundFrameInterval = 5;

		[Header("Exp pickup pitch")]
		[Tooltip("경험치 줍기 소리 음높이. 가로는 이번 레벨 바 진행 0~1, 세로는 반음. 레벨업하면 0 으로 돌아감. 진행 1 은 그 자리에서 레벨업하므로 끝값은 실제 최고음보다 위로 (기본 10 이면 0, 2, 4, 7, 9 가 0.2 간격)")]
		public AnimationCurve ExpPitchSemitones = AnimationCurve.Linear(0f, 0f, 1f, 10f);
		[Tooltip("음높이를 끊을 음계 (옥타브 안 반음, 오름차순). 비우면 곡선 그대로 매끄럽게")]
		public List<int> ExpPitchScale = new() { 0, 2, 4, 7, 9 };
		[Tooltip("레벨마다 경험치 줍기 소리에 더하는 dB (음수면 작아짐). 0 이면 끔")]
		public float ExpVolumeDbPerLevel = -0.3f;
		[Tooltip("레벨이 올라도 이 dB 아래로는 줄이지 않음")]
		public float ExpVolumeMinDb = -6f;

		[Header("Kill chain pitch")]
		[Min(0f), Tooltip("앞 처치에서 이 초 안에 또 처치하면 처치음 (MonsterPop) 을 음계 한 칸 올림. 0 이면 끔")]
		public float KillChainWindowSeconds = 0.5f;
		[Min(0), Tooltip("연쇄로 오를 수 있는 최대 칸")]
		public int KillChainMaxStep = 4;
		[Tooltip("연쇄 칸마다 쓸 음계 (옥타브 안 반음, 오름차순)")]
		public List<int> KillChainScale = new() { 0, 2, 4, 7, 9 };
		[Min(0f), Tooltip("처치 연쇄 한 칸마다 처치 이펙트 크기 증가 배율")]
		public float KillChainVisualScalePerStep = 0.12f;

		[Header("Pickup pull (mc28)")]
		[Tooltip("줍기 범위에 닿은 전리품이 끌려오는 곡선. 가로는 시간 비율, 세로 0 은 처음 자리, 1 은 플레이어, 음수는 바깥으로 튐. 기본 최저 -0.34")]
		public AnimationCurve PickupPullCurve = new(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.35f, -0.34f, 0f, 0f), new Keyframe(1f, 1f, 3f, 0f));
		[Min(0.01f), Tooltip("줍기 범위에서 플레이어까지 끌려오는 시간 초. 자석으로 끌리는 것은 LootObject 속도")] public float PickupPullSeconds = 0.2f;

		[Header("Moments")]
		public FeelMoment Hit = new() { Shake = 0.05f, Shards = 8, ShardSpeed = 9f, ShardLife = 0.3f, ShardSize = 0.32f, FlashSize = 2.8f, FlashLife = 0.13f, RingSize = 2.4f, RingLife = 0.2f };
		public FeelMoment CriticalHit = new() { Shake = 0.14f, Hitstop = 0.024f, HitstopScale = 0.15f, Shards = 14, ShardSpeed = 12f, ShardLife = 0.36f, ShardSize = 0.42f, FlashSize = 4.2f, FlashLife = 0.16f, RingSize = 3.6f, RingLife = 0.26f, Color = new Color(1f, 0.84f, 0.25f, 1f) };
		public FeelMoment Kill = new() { Shake = 0.05f, Hitstop = 0.03f, HitstopScale = 0.2f, Shards = 6, ShardSpeed = 5f, ShardLife = 0.32f, ShardSize = 0.16f, RingSize = 1.6f, RingLife = 0.22f, Color = new Color(1f, 0.95f, 0.75f, 1f) };
		public FeelMoment EliteAura = new() { Shards = 1, ShardSpeed = 1.2f, ShardLife = 0.5f, ShardSize = 0.16f, RingSize = 3f, RingLife = 0.7f, Color = new Color(1f, 0.72f, 0.3f, 1f) };
		public FeelMoment EliteKill = new() { Shake = 0.45f, Hitstop = 0.1f, HitstopScale = 0.05f, Shards = 40, ShardSpeed = 9f, ShardLife = 0.6f, ShardSize = 0.26f, FlashSize = 5.5f, FlashLife = 0.2f, RingSize = 7f, RingLife = 0.45f, Color = new Color(1f, 0.72f, 0.3f, 1f) };
		public FeelMoment ExpPickup = new() { Shards = 2, ShardSpeed = 2.5f, ShardLife = 0.2f, ShardSize = 0.09f, Color = new Color(1f, 0.85f, 0.35f, 1f) };
		public FeelMoment LevelUp = new() { Shake = 0.25f, Shards = 36, ShardSpeed = 7f, ShardLife = 0.8f, ShardSize = 0.22f, RingSize = 8f, RingLife = 0.7f, Color = new Color(0.65f, 0.9f, 1f, 1f) };
		public FeelMoment SwarmStart = new() { Shake = 0.3f, RingSize = 22f, RingLife = 0.6f, Color = new Color(1f, 0.4f, 0.35f, 1f) };
		public FeelMoment BossSpawn = new() { Shake = 0.8f, Hitstop = 0.14f, HitstopScale = 0.05f, Shards = 60, ShardSpeed = 11f, ShardLife = 0.8f, ShardSize = 0.3f, FlashSize = 8f, FlashLife = 0.28f, RingSize = 14f, RingLife = 0.7f, Color = new Color(1f, 0.35f, 0.3f, 1f) };
		public FeelMoment BossKill = new() { Shake = 1.1f, Hitstop = 0.28f, HitstopScale = 0.04f, Shards = 120, ShardSpeed = 14f, ShardLife = 1.2f, ShardSize = 0.34f, FlashSize = 11f, FlashLife = 0.35f, RingSize = 20f, RingLife = 0.9f, Color = new Color(1f, 0.9f, 0.55f, 1f) };
		public FeelMoment PlayerDeath = new() { Shake = 0.7f, Shards = 50, ShardSpeed = 8f, ShardLife = 0.9f, ShardSize = 0.26f, RingSize = 8f, RingLife = 0.6f, Color = new Color(1f, 0.3f, 0.3f, 1f) };
		public FeelMoment FreezePick = new() { Shake = 0.1f, Shards = 24, ShardSpeed = 6f, ShardLife = 0.5f, ShardSize = 0.2f, RingSize = 12f, RingLife = 0.5f, Color = new Color(0.45f, 0.75f, 1f, 1f) };
		public FeelMoment ClearPick = new() { Shake = 0.2f, Shards = 40, ShardSpeed = 9f, ShardLife = 0.5f, ShardSize = 0.22f, RingSize = 16f, RingLife = 0.45f, Color = new Color(1f, 0.9f, 0.4f, 1f) };
		public FeelMoment ChestOpen = new() { Shake = 0.3f, Shards = 48, ShardSpeed = 9f, ShardLife = 0.9f, ShardSize = 0.24f, RingSize = 9f, RingLife = 0.7f, Color = new Color(1f, 0.85f, 0.35f, 1f) };

		[Header("Sword")]
		public SwordPattern Sword = new();
		public FeelMoment ResonanceAwakening = new() { Shake = 0.6f, Shards = 80, ShardSpeed = 12f, ShardLife = 0.9f, ShardSize = 0.3f, RingSize = 16f, RingLife = 0.8f, Color = new Color(0.6f, 0.8f, 1f, 1f) };
		public FeelMoment ResonanceBurst = new() { Shake = 0.2f, Shards = 16, ShardSpeed = 8f, ShardLife = 0.4f, ShardSize = 0.2f, RingSize = 9f, RingLife = 0.35f, Color = new Color(0.6f, 0.8f, 1f, 1f) };

		[Header("Clear")]
		[Min(0f), Tooltip("클리어 뒤 결과창까지 지연 (모든 목표, 실제 시간 초)")] public float BossClearResultDelay = 1f;
		[Tooltip("클리어 연출 중 바닥에 남은 경험치 보석과 냥을 한꺼번에 빨아들임")] public bool VacuumDropsOnClear = true;
		[Min(0f), Tooltip("클리어 뒤 빨아들이기 시작까지 실제 시간 초")] public float ClearVacuumDelay = .5f;
		[Min(0f), Tooltip("사망 뒤 결과창까지 실제 시간 초")] public float DefeatResultDelay = 1f;

		[Header("Run flow (판의 시작과 끝 연출)")]
		[Tooltip("클리어 순간부터 결과창까지 재생. 비우면 연출 없이 기다림. 결과창이 뜰 때 남은 것은 걷음")] public CombatFx VictoryFx;
		[Tooltip("사망 순간부터 결과창까지 재생. 비우면 연출 없이 기다림")] public CombatFx DefeatFx;
		[Tooltip("던전 입장 전환이 걷힌 뒤 재생. 제목은 던전 이름, 아랫줄은 목표. 비우면 기존 스테이지 팝업")] public CombatFx DungeonIntroFx;
		[Tooltip("던전 입장과 재도전 때 화면 전환. 비우면 UIFxSettings 의 portalWipe")] public UIWipe DungeonEnterWipe;
		[Tooltip("승리 띠에 쓸 글. 아랫줄은 던전 이름")] public string VictoryTitle = "승리";
		[Tooltip("패배 띠에 쓸 글. 아랫줄은 던전 이름")] public string DefeatTitle = "패배";

		[Header("Level up pop")]
		[Min(1f)] public float LevelUpPopScale = 1.35f;
		[Min(0.01f)] public float LevelUpPopTime = 0.28f;

		[Header("Weapon hit colors")]
		public Color DefaultHitColor = new(1f, 0.95f, 0.8f, 1f);
		public List<WeaponHitColor> WeaponHitColors = new();

		[Header("Exp gems")]
		[Min(1), Tooltip("바닥 보석 상한. 넘으면 새 보석 대신 기존 보석에 값을 더한다")] public int ExpGemCap = 200;
		public List<ExpGemTier> ExpGemTiers = new()
		{
			new ExpGemTier { MinValue = 0, Scale = 1f, Color = new Color(0.45f, 0.75f, 1f, 1f), Emission = 3f },
			new ExpGemTier { MinValue = 15, Scale = 1.35f, Color = new Color(0.45f, 1f, 0.55f, 1f), Emission = 4f },
			new ExpGemTier { MinValue = 60, Scale = 1.8f, Color = new Color(1f, 0.35f, 0.4f, 1f), Emission = 6f },
		};

		[Header("Exp orb look")]
		[Min(0.01f), Tooltip("등급 1 오브 기준 크기. 이전 구 0.15의 75%")] public float ExpOrbSize = 0.1125f;
		[Range(0.1f, 1.5f), Tooltip("큐브 한 변 비율. 구 지름과 같은 인상이 되게 줄인 값")] public float ExpOrbCubeRatio = 0.85f;
		[Min(0f), Tooltip("등급 발광값에 곱함. HDR 발광과 Bloom의 밝은 테두리 조절")] public float ExpOrbEmissionScale = 1.1f;
		[Tooltip("회전 기울기. Y는 회전 시작 각에 더해짐")] public Vector3 ExpOrbTilt = new(35f, 0f, 20f);
		[Min(0f), Tooltip("초당 회전 각도")] public float ExpOrbSpinSpeed = 90f;
		[Range(0f, 0.5f), Tooltip("맥동 크기 변화 비율")] public float ExpOrbPulseAmplitude = 0.08f;
		[Min(0f), Tooltip("맥동 초당 횟수")] public float ExpOrbPulseSpeed = 1.2f;
		[Min(0f), Tooltip("떠오름 높이. 바닥 위로만 오르내림")] public float ExpOrbBobAmplitude = 0.04f;
		[Min(0f), Tooltip("떠오름 초당 횟수")] public float ExpOrbBobSpeed = 0.8f;

		[Header("Map look")]
		[Tooltip("생존 맵에서 풀과 지면 재질 바꾸기 (사용자 2026-11-12 조명 C안)")] public bool UseMapLook = true;
		[Tooltip("바꿀 원본 풀 재질 (Unlit)")] public Material GrassSourceMaterial;
		[Tooltip("대신 쓸 빛 받는 풀 재질")] public Material GrassLitMaterial;
		[Tooltip("색을 밝힐 원본 지면 재질")] public Material GroundSourceMaterial;
		[Min(0f), Tooltip("지면 색 배율")] public float GroundColorScale = 1.25f;

		[Header("World bend")]
		[Tooltip("던전 땅이 멀수록 아래로 말려 둥근 지평선 (마을과 같은 전역 값). 끄면 평평")] public bool UseWorldBend = true;
		[Min(0f), Tooltip("세기 (1/m). 거리 제곱에 곱함. 마을은 0.0004")] public float WorldBend = 0.0003f;
		[Min(0f), Tooltip("카메라에서 이 거리 안은 휘지 않음 (m)")] public float WorldBendFree = 18f;
		[Tooltip("지면과 풀을 이 셰이더 (WM/Occludable Lit) 로 바꿔 휘게 함. 비우면 휘지 않음")] public Shader BendShader;

		[Header("Run sky")]
		[Tooltip("판 동안 하늘을 월드 시계 대신 아래 시간대로 그림. 월드 시계는 계속 흐름")] public bool UseRunSky;
		[Range(0f, 24f), Tooltip("판 시작 때 하늘 시각")] public float RunSkyStartHour = 10f;
		[Range(0f, 24f), Tooltip("판 제한 시간이 끝날 때 하늘 시각")] public float RunSkyEndHour = 16.5f;

		[Header("Low health")]
		[Tooltip("체력이 낮을 때 가장자리 맥동. 꺼도 피격 직후 가장자리 번쩍임은 그대로")] public bool LowHealthWarning = true;
		[Range(0f, 1f), Tooltip("이 체력 비율 아래에서 화면 가장자리 붉게")] public float LowHealthThreshold = 0.3f;
		[Range(0f, 1f), Tooltip("경계 바로 아래의 최소 세기")] public float LowHealthMinWeight = 0.35f;
		public Color LowHealthColor = new(0.75f, 0.05f, 0.08f, 1f);
		[Range(0f, 1f), Tooltip("가장자리 최대 불투명도")] public float LowHealthMaxAlpha = 0.55f;
		[Range(0f, 1f), Tooltip("이 반경 (모서리 기준 비율) 안쪽은 투명")] public float LowHealthInnerRadius = 0.45f;
		[Min(0.1f), Tooltip("가장자리로 갈수록 짙어지는 곡선")] public float LowHealthEdgePower = 1.6f;
		[Min(0f), Tooltip("맥동 초당 횟수")] public float LowHealthPulseSpeed = 1.1f;
		[Range(0f, 1f), Tooltip("맥동 때 줄어드는 비율")] public float LowHealthPulseDepth = 0.35f;
		[Min(0f), Tooltip("세기 변화 초당 최대량")] public float LowHealthFadeSpeed = 2.5f;
		[Tooltip("화면 위 캔버스 순서. 전투 UI 보다 아래")] public int LowHealthSortingOrder = -5;

		[Header("화면 밖 표시")]
		[Tooltip("화면 밖 정예, 보스, 특수 아이템 방향 표식 모양 (SurvivalOffscreenMarkers.uss)")] public UnityEngine.UIElements.StyleSheet OffscreenStyleSheet;
		[Min(1), Tooltip("동시에 보이는 표식 상한. 보스, 가까운 정예, 가까운 특수 아이템 순")] public int OffscreenMaxMarkers = 8;
		[Min(0f), Tooltip("표식 중심과 화면 가장자리 사이 여백 (UI px, 안전 영역 안쪽 기준)")] public float OffscreenEdgeMargin = 36f;
		[Range(0f, 0.4f), Tooltip("아래 HUD (체력 막대, 스킬 칸, 냥) 띠 높이. 화면 높이 비율. 표식은 이 띠 위에서 멈춤")] public float OffscreenBottomReserve = 0.14f;
		[Tooltip("대상이 가장자리에서 이 px 이상 안쪽이면 화면 안으로 보고 숨김. 음수면 화면 밖으로 조금 나가야 표시")] public float OffscreenOnScreenInset = 0f;
		[Min(0f), Tooltip("이 거리 이하면 가장 크고 진함")] public float OffscreenNearDistance = 10f;
		[Min(0f), Tooltip("이 거리 이상이면 가장 작고 흐림")] public float OffscreenFarDistance = 32f;
		[Min(0.01f)] public float OffscreenNearScale = 2f;
		[Min(0.01f)] public float OffscreenFarScale = 1.5f;
		[Range(0f, 1f)] public float OffscreenNearOpacity = 1f;
		[Range(0f, 1f)] public float OffscreenFarOpacity = 0.55f;
		[Min(0.01f), Tooltip("보스 표식 크기 배율")] public float OffscreenBossScale = 1.25f;
		[Range(0f, 1f), Tooltip("화면 밖 보스 표식 맥동 시작 근접도 (0 멂, 1 가까움)")] public float OffscreenBossPulseNearThreshold = 0.35f;
		[Range(0f, 0.5f), Tooltip("화면 밖 보스 표식 근접 맥동 크기 비율")] public float OffscreenBossPulseAmplitude = 0.14f;
		[Min(0f), Tooltip("화면 밖 보스 표식 근접 맥동 빠르기 (초당 라디안)")] public float OffscreenBossPulseSpeed = 6f;
		[Min(1), Tooltip("표식이 새로 잡힌 뒤 튀기 시작할 때까지 기다리는 프레임 수")] public int OffscreenPopDelayFrames = 2;
		[Tooltip("보물 상자, 적 정지, 화면 청소 같은 줍는 특수 아이템도 표시")] public bool OffscreenShowItems = true;
		[Min(0.01f), Tooltip("특수 아이템 표식 크기 배율")] public float OffscreenItemScale = 0.9f;

		[Header("작은 지도")]
		[Tooltip("작은 지도 모양과 자리, 점 색 (SurvivalMinimap.uss)")] public UnityEngine.UIElements.StyleSheet MinimapStyleSheet;
		[Tooltip("작은 지도 표시")] public bool UseMinimap = true;
		[Min(1f), Tooltip("내 위치에서 지도 가장자리까지 거리. 이 안의 몬스터와 아이템만 보임")] public float MinimapRadius = 24f;
		[Min(1f), Tooltip("큰 지도 (T 를 누르는 동안, 폰은 작은 지도 터치) 의 내 위치에서 가장자리까지 거리. 작은 지도 반경보다 크게")] public float MinimapLargeRadius = 60f;
		[Min(0f), Tooltip("점 다시 그리는 간격 (실제 시간 초). 0 이면 매 프레임")] public float MinimapRefreshInterval = 0.05f;
		[Range(1, 16000), Tooltip("일반 몬스터 점 상한. 넘으면 몬스터 목록 앞쪽부터 그림. 정예, 보스, 아이템은 상한 밖")] public int MinimapMaxDots = 600;
		[Min(0.5f), Tooltip("일반 몬스터 점 크기 (UI px)")] public float MinimapMonsterDotSize = 3f;
		[Min(0.5f), Tooltip("정예 점 크기 (UI px)")] public float MinimapEliteDotSize = 6f;
		[Min(0.5f), Tooltip("보스 점 크기 (UI px)")] public float MinimapBossDotSize = 9f;
		[Range(0f, 0.5f), Tooltip("미니맵 보스 점 맥동 크기 비율")] public float MinimapBossPulseAmplitude = 0.22f;
		[Min(0f), Tooltip("미니맵 보스 점 맥동 빠르기 (초당 라디안)")] public float MinimapBossPulseSpeed = 5f;
		[Min(0.5f), Tooltip("특수 아이템 마름모 크기 (UI px)")] public float MinimapItemDotSize = 7f;
		[Min(0.5f), Tooltip("보물 상자 마름모 크기 (UI px)")] public float MinimapChestDotSize = 9f;

		[Header("Upgrade")]
		public UpgradeTuning Upgrade = new();
		public FeelMoment PlayerRevive = new() { Shake = 0.5f, Shards = 60, ShardSpeed = 9f, ShardLife = 0.8f, ShardSize = 0.26f, RingSize = 10f, RingLife = 0.7f, Color = new Color(1f, 0.9f, 0.55f, 1f) };

		[Header("Kill fever (연쇄 처치 피버)")]
		[Min(1), Tooltip("피버 발동에 필요한 연속 처치 수")] public int FeverKillThreshold = 25;
		[Min(0.1f), Tooltip("연속 처치 유지 창 (초)")] public float FeverWindowSeconds = 4.5f;
		[Min(0.5f), Tooltip("피버 지속 시간 (초)")] public float FeverDurationSeconds = 8f;
		[Min(0f), Tooltip("피버 종료 후 재충전 대기 (초)")] public float FeverCooldownSeconds = 12f;
		[Min(0), Tooltip("피버 중 공격 속도 증가 (+)")] public int FeverAttackSpeedBonus = 25;
		[Min(0), Tooltip("피버 중 치명타 확률 증가 (+)")] public int FeverCritChanceBonus = 20;
		public FeelMoment FeverStart = new() { Shake = 0.35f, Hitstop = 0.04f, HitstopScale = 0.15f, Shards = 48, ShardSpeed = 10f, ShardLife = 0.65f, ShardSize = 0.28f, FlashSize = 6.5f, FlashLife = 0.24f, RingSize = 14f, RingLife = 0.55f, Color = new Color(1f, 0.85f, 0.25f, 1f) };
	}

	// 연쇄 처치 피버 상태 기계 (순수 도메인 판정, EditMode 검증 대상)
	public sealed class KillFeverState
	{
		private float lastKillTime = float.NegativeInfinity;

		public int CurrentKills { get; private set; }
		public bool IsActive { get; private set; }
		public float RemainingSeconds { get; private set; }
		public float CooldownRemaining { get; private set; }
		public int ActivationCount { get; private set; }

		public void Reset()
		{
			lastKillTime = float.NegativeInfinity;
			CurrentKills = 0;
			IsActive = false;
			RemainingSeconds = 0f;
			CooldownRemaining = 0f;
			ActivationCount = 0;
		}

		// 처치 1건 반영. 이번 처치로 피버가 막 켜졌으면 true
		public bool RegisterKill(float now, int threshold, float windowSeconds, float durationSeconds)
		{
			if (IsActive || CooldownRemaining > 0f || threshold <= 0 || durationSeconds <= 0f)
				return false;
			if (now - lastKillTime > windowSeconds)
				CurrentKills = 0;
			lastKillTime = now;
			CurrentKills++;
			if (CurrentKills < threshold)
				return false;
			CurrentKills = 0;
			IsActive = true;
			RemainingSeconds = durationSeconds;
			ActivationCount++;
			return true;
		}

		// 경과 시간 반영. 이번 틱에 피버가 막 끝났으면 true
		public bool Tick(float deltaTime, float cooldownSeconds)
		{
			if (deltaTime <= 0f)
				return false;
			if (IsActive)
			{
				RemainingSeconds -= deltaTime;
				if (RemainingSeconds <= 0f)
				{
					IsActive = false;
					RemainingSeconds = 0f;
					CooldownRemaining = Mathf.Max(0f, cooldownSeconds);
					return true;
				}
				return false;
			}
			if (CooldownRemaining > 0f)
				CooldownRemaining = Mathf.Max(0f, CooldownRemaining - deltaTime);
			return false;
		}
	}
}
