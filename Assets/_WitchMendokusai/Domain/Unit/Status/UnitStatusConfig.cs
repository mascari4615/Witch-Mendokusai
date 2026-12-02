using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 상태이상 몸 효과의 움직임 꼴
	public enum UnitStatusEffectMotion
	{
		None = 0,
		Rise = 1,
		Orbit = 2,
	}

	[Serializable]
	public class UnitStatusStyle
	{
		public UnitStatusType Type;

		[Header("Rule")]
		[Min(0f), Tooltip("기본 지속 초. 거는 쪽이 따로 주지 않을 때")] public float Seconds = 3f;
		[Range(0f, 1f), Tooltip("보스가 받는 지속 시간 비율. 0이면 보스 면역")] public float BossRatio = 1f;
		[Min(0f), Tooltip("틱 피해 간격 초. 0이면 피해 없음")] public float TickSeconds;
		[Min(0f), Tooltip("틱 피해 한 번, 최대 체력의 퍼센트")] public float TickMaxHealthPercent;
		[Min(0), Tooltip("틱 피해 한 번의 최소값")] public int TickMinDamage;
		[Range(0f, 1f), Tooltip("이동 속도를 줄이는 비율. 둔화만 씀")] public float SlowRatio;
		[Min(1), Tooltip("쌓임 상한. 1이면 쌓이지 않음. 다시 걸릴 때마다 하나씩 쌓이고 틱 피해가 쌓임 수만큼 곱해짐")] public int MaxStacks = 1;
		[Min(0f), Tooltip("걸린 동안 받는 피해 증가 퍼센트 (표식). 상태이상 틱에는 적용 안 함")] public float DamageTakenPercent;
		[Min(0), Tooltip("틱마다 옆 몬스터로 튀는 수 (감전). 0이면 안 튐")] public int ChainCount;
		[Min(0f), Tooltip("튀는 거리, 월드 단위")] public float ChainRadius = 4.5f;
		[Min(0f), Tooltip("튀는 피해, 틱 피해의 퍼센트")] public float ChainDamagePercent = 50f;
		[Tooltip("걸린 동안 이동 방향을 플레이어 반대로 덮어씀 (공포)")] public bool FleeFromPlayer;
		[Tooltip("걸린 동안 스킬 사용 봉쇄. 쿨타임은 흐름 (침묵)")] public bool BlockSkills;
		[Tooltip("걸린 동안 그림 움직임 정지")] public bool StopAnimation;
		[Range(0f, 1f), Tooltip("걸린 동안 피격 흔들림 세기 배율")] public float HitShakeScale = 1f;
		[Min(0f), Tooltip("걸린 동안 피격 흔들림 빠르기 배율")] public float HitShakeFrequencyScale = 1f;

		[Header("Icon")]
		[Tooltip("흰 실루엣 + 검은 테 그림. 머리 위 칸 안과 틱 숫자 옆에 같이 씀. 흰 부분만 색으로 물들임")] public Sprite Icon;
		[Tooltip("상태색. 실루엣, 남은 시간 테두리, 틱 숫자 옆 아이콘")] public Color IconColor = Color.white;

		[Header("Body")]
		[Tooltip("몸 물들임 색. 알파가 세기")] public Color Tint = new(1f, 1f, 1f, 0f);
		[Min(0f), Tooltip("물들임 깜빡임, 초당 횟수. 0이면 고정")] public float TintPulseRate;
		[Range(0f, 1f), Tooltip("깜빡임 깊이")] public float TintPulseDepth;
		[Tooltip("그림 가장자리 테두리 색. 알파 0이면 없음")] public Color Rim = new(1f, 1f, 1f, 0f);
		[Range(0f, 1f), Tooltip("움직일 때 뒤에 남는 잔상 투명도. 0이면 없음")] public float GhostAlpha;
		[Min(0.01f), Tooltip("잔상 지연 초")] public float GhostLagSeconds = 0.12f;

		[Header("Small effect")]
		public UnitStatusEffectMotion EffectMotion = UnitStatusEffectMotion.None;
		public Sprite EffectSprite;
		public Color EffectColor = Color.white;
		[Min(0), Tooltip("동시에 보이는 개수")] public int EffectCount;
		[Min(0f), Tooltip("한 개 크기")] public float EffectSize = 0.2f;
		[Min(0f), Tooltip("초당 한 바퀴 수")] public float EffectRate = 1f;
		[Min(0f), Tooltip("떠오름은 퍼지는 폭, 공전은 반지름. 몸 크기 비율")] public float EffectSpread = 0.5f;

		[Header("Head orbit 3D")]
		[Min(0), Tooltip("머리 위를 도는 3D 별 수 (월드 공간 메시). 0이면 없음. 기절의 별 고리")] public int OrbitStars;
		[Min(0f), Tooltip("궤도 반지름, 몸 폭 비율")] public float OrbitRadius = 0.45f;
		[Min(0f), Tooltip("궤도 중심 높이, 그림 위 끝에서 월드 단위")] public float OrbitHeight = 0.1f;
		[Min(0f), Tooltip("별 한 개 크기, 월드 단위")] public float OrbitStarSize = 0.2f;
		[Tooltip("궤도 회전, 초당 바퀴")] public float OrbitSpinRate = 0.8f;
		[Tooltip("별 자체 회전 (카메라를 본 면 안에서), 초당 바퀴")] public float OrbitStarSpinRate = 0.6f;
		[Range(0.1f, 1f), Tooltip("화면에서 보이는 궤도의 세로 대 가로 비율. 1이면 원, 작을수록 납작한 타원. 카메라 각도와 무관")] public float OrbitFlatten = 0.4f;
		[Min(0f), Tooltip("궤도 위아래 흔들림 폭, 월드 단위")] public float OrbitBob = 0.03f;
		[Min(0f), Tooltip("위아래 흔들림, 초당 왕복 수")] public float OrbitBobRate = 2f;
		[Min(0f), Tooltip("고리 굵기, 반지름 비율. 0이면 고리 없이 별만")] public float OrbitRingWidth = 0.08f;
		public Color OrbitStarColor = new(1f, 0.85f, 0.25f, 1f);
		public Color OrbitRingColor = new(1f, 0.95f, 0.6f, 1f);

		[Header("Tick number")]
		[Tooltip("틱 피해 숫자 색. 크리티컬처럼 일반 피해와 구분")] public Color TickTextColor = Color.white;
		[Min(0.1f), Tooltip("틱 피해 숫자 크기, 일반 숫자 크기 비율")] public float TickTextScale = 0.85f;
		[Min(0f), Tooltip("틱 피해 숫자가 떠오르는 높이 배율")] public float TickTextRiseScale = 1f;
		[Min(0f), Tooltip("좌우로 흔들리는 폭, 화면 단위")] public float TickTextSway;
		[Min(0f), Tooltip("좌우 흔들림, 초당 왕복 수")] public float TickTextSwayRate;
		[Range(0f, 1f), Tooltip("밝기 깜빡임 깊이")] public float TickTextFlicker;
		[Min(0f), Tooltip("밝기 깜빡임, 초당 횟수")] public float TickTextFlickerRate;
	}

	// 상태이상 규칙과 표시. 같은 종류는 한 줄
	[CreateAssetMenu(fileName = nameof(UnitStatusConfig), menuName = "WM/Variable/" + nameof(UnitStatusConfig))]
	public class UnitStatusConfig : ScriptableObject
	{
		[Tooltip("위 줄이 몸 물들임 우선")] public List<UnitStatusStyle> Styles = new();

		[Header("Detonation")]
		[Tooltip("상태 폭발 우선순위. 위 줄부터 하나만 소모. 무기가 터뜨릴 수 있는 상태 중 걸려 있는 첫 것")] public List<UnitStatusType> DetonationPriority = new() { UnitStatusType.Burn, UnitStatusType.Freeze, UnitStatusType.Poison, UnitStatusType.Stun };
		[Min(1f), Tooltip("상태 폭발 피해 배율")] public float DetonationMultiplier = 5f;
		[Min(1f), Tooltip("치명타와 겹칠 때 더 곱하는 배율. 치명타 피해는 이미 계산돼 있어 1이면 폭발 배율만 곱해져 겹친 효과가 나옴")] public float DetonationCriticalMultiplier = 1f;

		[Header("Contagion")]
		[Tooltip("처치 시 전염하는 상태. 그 상태의 틱 피해로 죽었을 때만")] public List<UnitStatusType> ContagionStatuses = new() { UnitStatusType.Poison };
		[Min(0f), Tooltip("전염 반경, 월드 단위")] public float ContagionRadius = 2.5f;
		[Min(0), Tooltip("한 번에 퍼지는 최대 수")] public int ContagionMaxTargets = 3;
		[Min(0), Tooltip("연쇄 세대 상한. 무기가 직접 건 상태가 0세대. 이 세대에 닿은 유닛은 더 안 퍼뜨림")] public int ContagionMaxGenerations = 3;
		[Min(1), Tooltip("한 유닛이 전염을 받는 횟수 상한. 무기가 직접 걸면 0으로 돌아감")] public int ContagionMaxReceives = 3;

		[Header("Hit invincibility")]
		[Min(0f), Tooltip("보스 피격 무적 초. 맞은 뒤 이 시간 동안 같은 보스가 다시 안 맞음. Monster 데이터가 따로 정하면 그 값")] public float BossHitInvincibleSeconds = 0.1f;
		[Min(0f), Tooltip("일반 몬스터 피격 무적 초. 0이면 없음")] public float NormalHitInvincibleSeconds;

		[Header("View")]
		[Min(0), Tooltip("아이콘과 몸 효과를 동시에 보이는 유닛 수 상한. 넘으면 물들임만")] public int MaxViews = 256;
		[Tooltip("아이콘, 효과 그림 재질. 카메라를 보는 재질")] public Material OverlayMaterial;
		[Min(1), Tooltip("머리 위 한 줄에 보이는 칸 수 상한. 넘는 상태이상은 효과만 있고 칸은 없음")] public int IconSlots = 6;
		[Min(0.01f), Tooltip("칸 한 변 길이. 1080p 에서 약 26px 이 되는 값")] public float IconSize = 0.43f;
		[Min(0f), Tooltip("그림 위 끝과 아이콘 사이 간격")] public float IconGap = 0.08f;
		[Min(0f), Tooltip("아이콘 사이 간격, 아이콘 크기 비율")] public float IconSpacing = 1.1f;
		[Min(0f), Tooltip("아이콘이 처음 뜰 때 튀는 시간 초")] public float IconPopSeconds = 0.18f;
		[Min(0f), Tooltip("튈 때 커지는 비율")] public float IconPopScale = 0.35f;
		[Min(0.0001f), Tooltip("표시 정렬 거리 차이. 몸 그림 정렬점 (발밑) 기준 카메라 쪽으로")] public float SortBias = 0.03f;
		[Min(0f), Tooltip("테두리 두께, 그림 화소")] public float RimWidth = 2.5f;
		[Min(1), Tooltip("한 프레임에 새로 만드는 표시 묶음 수. 첫 얼음 때 끊김 방지")] public int ViewsCreatedPerFrame = 12;

		[Header("Icon cell (RoR2식 칸)")]
		[Tooltip("어두운 칸 그림. 색은 CellColor")] public Sprite CellBack;
		public Color CellColor = new(0.1f, 0.08f, 0.13f, 0.94f);
		[Tooltip("남은 시간 테두리 그림 묶음. 번호 0이 가장 짧음, 마지막이 가득. 한 칸 한 장, 왼쪽 위부터 행 순서. 시계 방향으로 줄어듦")] public Texture2D RingSheet;
		[Min(1)] public int RingColumns = 8;
		[Min(1)] public int RingFrames = 48;
		[Tooltip("숫자 0부터 9까지 가로 한 줄. 쌓임 수 (오른쪽 아래). 9 넘으면 9")] public Texture2D DigitSheet;
		[Range(0.2f, 1f), Tooltip("실루엣 크기, 칸 한 변 비율")] public float SilhouetteScale = 0.78f;
		[Range(0.2f, 1f), Tooltip("쌓임 숫자 한 변, 칸 한 변 비율")] public float StackDigitScale = 0.62f;
		[Min(0f), Tooltip("칸 안 겹치는 그림끼리 앞뒤를 가르는 정렬 거리. SortBias 보다 훨씬 작게")] public float LayerBias = 0.0015f;

		[Header("Small effect shape")]
		[Min(0f), Tooltip("별이 머리를 돌 때 아이콘을 더 올리는 높이, 아이콘 크기 비율")] public float OrbitIconLift = 0.6f;
		[Range(0f, 1f), Tooltip("공전 원의 세로 납작함. 1이면 화면에서 원")] public float OrbitSquash = 0.3f;
		[Range(0f, 1f), Tooltip("공전 중 앞뒤 크기 변화")] public float OrbitSizeWobble = 0.2f;
		[Range(0f, 1f), Tooltip("떠오름 시작 높이, 몸 높이 비율")] public float RiseStart = 0.2f;
		[Min(0f), Tooltip("떠오름 이동 높이, 몸 높이 비율")] public float RiseHeight = 0.85f;
		[Range(0f, 1f), Tooltip("떠오르며 작아지는 비율")] public float RiseShrink = 0.45f;

		[Header("Head orbit 3D shape")]
		[Tooltip("머리 위 3D 별과 고리 재질. 불투명, 색은 _Color")] public Material OrbitMaterial;
		[Min(3), Tooltip("별 뾰족한 끝 수")] public int OrbitStarPoints = 5;
		[Range(0.1f, 0.9f), Tooltip("별 안쪽 꼭짓점 반지름 비율")] public float OrbitStarInnerRatio = 0.45f;
		[Min(0f), Tooltip("별 두께, 크기 비율. 가운데가 볼록")] public float OrbitStarDepth = 0.4f;
		[Min(8), Tooltip("고리 둘레 조각 수")] public int OrbitRingSegments = 40;
		[Min(0f), Tooltip("머리 위 3D 궤도가 있을 때 아이콘 칸을 궤도 위로 더 올리는 간격, 월드 단위")] public float OrbitIconGap = 0.06f;

		[Header("Tick number icon")]
		[Min(0f), Tooltip("틱 피해 숫자 옆 아이콘 크기, 글자 크기 비율. 1080p 에서 약 18px")] public float TickTextIconSize = 0.95f;
		[Min(0f), Tooltip("숫자와 아이콘 사이 간격, 글자 크기 비율")] public float TickTextIconGap = 0.15f;

		[Header("Body 3D (플레이어 3D 모델. 2D 그림 값과 짝)")]
		[Range(0f, 0.02f), Tooltip("상태이상 테두리 두께. 테두리 속성이 있는 재질 (WM/Toon Surface) 의 _OutlineWidth 단위. 2D 의 RimWidth 에 해당")] public float RimOutlineWidth3D = 0.006f;
		[Min(0f), Tooltip("테두리 색 밝기 배율. 테두리 면이 (몸 색 x 테두리 색) 으로 칠해져서 1 보다 크게 하면 몸보다 도드라짐")] public float RimOutlineBrightness3D = 2f;
		[Range(0f, 1f), Tooltip("테두리 속성이 없는 재질 (URP Unlit) 은 몸 색을 테두리 색 쪽으로 이만큼 섞음. 0 이면 테두리만 있는 상태이상이 안 보임")] public float RimTintBlend3D = 0.35f;
		[Range(0.1f, 1f), Tooltip("3D 몸 경계 가로 길이 중 몸통 비율. 별 고리 반지름과 작은 효과 퍼짐의 몸 폭 기준. 팔을 벌린 경계에 곱함")] public float BodyWidthRatio3D = 0.6f;
		[Min(1), Tooltip("둔화 잔상: 지연 시간마다 남기는 3D 몸 복사본 수. 2D 잔상 (한 장이 늦게 따라옴) 을 복사본 줄로 대신함")] public int TrailSnapshotsPerLag3D = 2;
		[Min(0.1f), Tooltip("둔화 잔상: 복사본이 사라질 때까지, 지연 시간의 몇 배")] public float TrailLifeInLags3D = 1.5f;
		[Min(1), Tooltip("둔화 잔상 복사본 조각 수 상한. 몸 하나에 메시 조각이 여럿")] public int TrailMaxParts3D = 64;

		[Header("Hit shake")]
		[Min(0f), Tooltip("피격 때 그림이 좌우로 흔들리는 폭")] public float HitShakeAmplitude = 0.08f;
		[Min(0f), Tooltip("연속 피격 때 쌓이는 폭 상한")] public float HitShakeMaxAmplitude = 0.14f;
		[Min(0.01f), Tooltip("흔들림 시간 초")] public float HitShakeSeconds = 0.12f;
		[Min(0f), Tooltip("초당 왕복 수")] public float HitShakeFrequency = 22f;

		public UnitStatusStyle Style(UnitStatusType type)
		{
			for (int i = 0; i < Styles.Count; i++)
				if (Styles[i].Type == type)
					return Styles[i];
			throw new InvalidOperationException($"{name} 에 {type} 줄 없음");
		}
	}
}
