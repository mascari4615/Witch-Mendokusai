using System.Collections;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;
using VContainer;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	// ★ 여기 있던 `[RequireComponent(typeof(PlayerKnockbackCameraGlue))]` 를 뗐다 (2026-08-06).
	//
	//   왜: `PlayerObject` 는 이제 **조종당하는 아바타 전용이 아니다** — 투기장 인형(WM-165)도
	//   이 껍데기를 쓴다(로스터 스폰이 요구). 그런데 카메라 임펄스는 *조종자 한 명*을 위한 연출이라,
	//   요구사항으로 박아두면 이 껍데기를 쓰는 **모든** 유닛이 전역 카메라를 흔든다.
	//
	//   실제로 그랬다: 투기장 인형마다 글루가 붙어 피격 때마다 관전 카메라가 흔들렸고
	//   (`minimumAmplitude = 0.18` 이라 넉백 0 인 타격도), 프리팹에서 부품을 지워도
	//   **Unity 가 이 attribute 때문에 임포트 때 도로 붙여서** 지울 수가 없었다.
	//   「파일엔 없는데 검사엔 있다」로 한참 헤맨 원인이 이것이다.
	//
	//   안전한 이유: 이 타입을 `GetComponent` 하는 코드가 **하나도 없고**(참조는 이 주석과 테스트뿐),
	//   진짜 플레이어(`Player.prefab`)엔 부품이 **직렬화되어 박혀 있다** — attribute 를 떼도 안 사라진다.
	//   「플레이어엔 있고 투기장 인형엔 없다」는 의도는 이제 `ArenaDollPrefabTests` 가 양쪽으로 잠근다
	//   (attribute 가 뭉뚱그려 표현하던 걸 기계 검사로 정확히 옮긴 것).
	public partial class PlayerObject : UnitObject
	{
		private Coroutine invincibleRoutine = null;
		[SerializeField] private GameObject diedX;

		[field: SerializeField] public Transform CameraPosition { get; private set; }
		[field: SerializeField] public Transform HeadAnchor { get; private set; }

		[SerializeField] private SpriteRenderer headRenderer;
		[SerializeField] private SpriteRenderer bodyRenderer;

		// 무적 시간 중 스프라이트 깜박임 주기(초). 깜박임 횟수도 이 값에서 파생 — 수치를 두 곳에 박지 않는다.
		// [Min] = 0 입력 시 0-나눗셈 + WaitForSeconds(0) 무한루프 차단. 방어 분기 대신 입력 자체를 막는다.
		[SerializeField, Min(0.001f)] private float invincibleBlinkInterval = 0.1f;

		private GameEventManager gameEventManager;
		private SOManager soManager;
		private ResourceManager resourceManager;

		private readonly PlayerBodyFlash bodyFlash = new();
		private SpriteRenderer[] flashSprites;

		[Inject]
		public void Construct(GameEventManager gameEventManager, SOManager soManager, TimeManager timeManager, UnitStatCalculator unitStatCalculator,
			ObjectPoolManager objectPoolManager, PlayerProvider playerProvider, ResourceManager resourceManager)
		{
			this.gameEventManager = gameEventManager;
			this.soManager = soManager;
			this.resourceManager = resourceManager;
			SetBaseDeps(timeManager, unitStatCalculator, objectPoolManager, playerProvider);
		}

		public void SetDoll(int dollID)
		{
			Init(GetDoll(dollID));
		}

		// 1인칭이면 자기 스프라이트 (머리와 몸통 빌보드) 를 숨김. 3D 표현이면 모델도 숨김
		public void SetSelfVisible(bool visible)
		{
			isSelfVisible = visible;
			if (headRenderer != null)
				headRenderer.enabled = visible;

			if (bodyRenderer != null)
				bodyRenderer.enabled = visible;

			// 표현을 정하기 전에 1인칭 알림이 먼저 올 수 있음. 그때는 ApplyDollAvatar 가 이 값을 이어 받음
			avatar?.SetSelfVisible(visible);
		}

		// 표현 (3D 모델 또는 2D 그림) 은 처음 Init 될 때 고르고, 인형이나 설정이 바뀌면 (HandleAvatarSettingsChanged) 그 자리에서 다시 고름
		private bool isAvatarApplied;
		private bool isSelfVisible = true;
		private PlayerAvatar avatar;

		private void ApplyDollAvatar()
		{
			if (isAvatarApplied)
			{
				// 인형을 바꾸면 3D 몸도 바뀜
				HandleAvatarSettingsChanged();
				return;
			}
			isAvatarApplied = true;
			// 투기장 인형도 이 껍데기를 쓰지만 PlayerRotation 이 없고 표현이 프리팹에 고정. 몸 색 합성만 프리팹의 메시로 묶음
			if (TryGetComponent(out PlayerRotation rotation) == false)
			{
				BindBodyColors();
				return;
			}

			avatar = rotation.Avatar;
			ApplyAvatar();
		}

		// 지금 인형과 설정 (표현과 고른 모델) 대로 입힘. 이미 그 모습이면 아무것도 안 함
		private void ApplyAvatar()
		{
			bool use3D = PlayerAvatarSettings.Use3D;
			PlayerAvatarModels.Entry model = PlayerAvatarModels.Load().Resolve(DevContent.IsEnabled(DevFeature.PlayerModels), PlayerAvatarSettings.ModelId, UnitData is Doll doll ? doll.AvatarModelId : string.Empty);
			if (avatar.IsShowing(use3D, model))
				return;
			avatar.Apply(use3D, model);
			avatar.SetSelfVisible(isSelfVisible);
			GetComponentInChildren<DollAnimator>(true).ShowRepresentation(use3D, avatar.ModelAnimator);
			BindBodyColors();
			if (hasFormTint == false)
				ApplyBodyTint();
			OnAvatarApplied();
		}

		// 표현이나 모델 선택, 개발 모드 (모델 고르기 허용) 가 바뀜. 입기 전이거나 투기장 인형 (avatar 없음) 이면 할 일 없음
		private void HandleAvatarSettingsChanged()
		{
			if (avatar == null)
				return;
			ApplyAvatar();
		}

		/// <summary> 머리 그림을 바꾸고 바꾸기 전 그림을 돌려줌 (등 뒤 시점의 뒷모습) </summary>
		public Sprite SwapHead(Sprite head)
		{
			Sprite previous = headRenderer.sprite;
			headRenderer.sprite = head;
			return previous;
		}

		public override void Init(Unit unitData)
		{
			base.Init(unitData);

			// 갈아 끼운 모델도 아래 몸 물들임에 들어가도록 먼저
			ApplyDollAvatar();
			headRenderer.sprite = UnitData.Sprites[0];
			bodyRenderer.sprite = UnitData.Sprites[1];
			ApplyBodyTint();

			diedX.SetActive(false);

			EventBusBridge.Publish(new PlayerObjectBoundEvent
			{
				UnitStat = UnitStat,
				UnitData = UnitData,
				Transform = transform,
				Object = this,
			});
		}

		// 변신 색이 입혀져 있는지. 모델을 갈아 끼워도 변신 색을 인형 색으로 덮지 않게
		private bool hasFormTint;

		/* 모델을 같이 쓰는 인형은 재질 색 값으로만 구분. 자기 색 텍스처가 있는 모델 (TakesDollTint 꺼짐) 은 원색 그대로.
		   투기장 인형 (avatar 없음) 은 프리팹의 공용 몸이라 늘 받음 */
		private void ApplyBodyTint()
		{
			hasFormTint = false;
			bool takesTint = avatar == null || avatar.TakesDollTint;
			ApplyTint(takesTint && UnitData is Doll doll ? doll.BodyTint : Color.white);
		}

		// 머리 그림. 모자 (HomesteadCostumeDresser) 가 붙는 자리
		public SpriteRenderer HeadSprite => headRenderer;

		// 옷 물들임. 2D 는 보이는 몸 그림, 3D 는 모델 재질 색. 흰색이면 원색
		public void SetOutfitTint(Color tint)
		{
			bodyRenderer.color = new Color(tint.r, tint.g, tint.b, bodyRenderer.color.a);
			bodyColors.SetOutfitTint(tint);
		}

		// 판 중 형태 (변신) 의 몸 색. 다음 판 Init 이 인형 기본 색으로 되돌림
		public void ApplyFormTint(Color tint)
		{
			hasFormTint = true;
			ApplyTint(tint);
		}

		// 모델 재질 색은 몸 색 합성기 (PlayerBodyColors) 가 상태이상, 번쩍임과 같이 합쳐 씀
		private void ApplyTint(Color tint) => bodyColors.SetFormTint(tint);

		// SpriteRenderer 칸은 꺼진 그림 (HeadAnchor). 실제로 보이는 머리와 몸에 상태이상을 표시
		private SpriteRenderer[] visibleBodies;
		public override SpriteRenderer[] StatusBodies => visibleBodies ??= new[] { headRenderer, bodyRenderer };

		// 개발자 창 무적. 낙사처럼 무적 관통을 명시한 피해만 받음
		public bool IsDevInvincible { get; set; }

		// 큰 포화 동안. 보호막보다 먼저 막아 방패를 안 깎고, 상태이상 틱도 막음
		public bool IsBarrageInvincible { get; set; }

		private bool IsForcedInvincible => IsDevInvincible || IsBarrageInvincible;

		// 피해를 대신 맞는 보호막 (방패). 있는 동안 피격 연출과 피격 무적을 시작하지 않고 보호막이 먼저 막음
		private readonly List<IDamageAbsorber> absorbers = new();

		private float justDashUntilTime = float.NegativeInfinity;
		private float justDashSlowDuration;
		private float justDashSlowScale = 1f;
		private float justDashInvincibleSeconds;
		private int justDashCritBonus;
		private float justDashCritBuffSeconds;
		private float justDashCritBuffRemaining;
		private int appliedJustDashCritBonus;

		public void BeginJustDash(float windowSeconds, float slowDuration, float slowScale, float invincibleSeconds, int critBonus, float critBuffSeconds)
		{
			justDashUntilTime = Time.time + windowSeconds;
			justDashSlowDuration = slowDuration;
			justDashSlowScale = slowScale;
			justDashInvincibleSeconds = invincibleSeconds;
			justDashCritBonus = critBonus;
			justDashCritBuffSeconds = critBuffSeconds;
		}

		public static bool IsInJustDashWindow(float now, float windowUntilTime) => now <= windowUntilTime;

		private bool TryTriggerJustDash()
		{
			if (IsInJustDashWindow(Time.time, justDashUntilTime) == false)
				return false;
			justDashUntilTime = float.NegativeInfinity;
			if (justDashInvincibleSeconds > 0f)
				GrantInvincibility(justDashInvincibleSeconds);
			if (justDashSlowDuration > 0f && timeManager != null)
				timeManager.HitStop(justDashSlowDuration, justDashSlowScale);
			if (justDashCritBonus > 0 && justDashCritBuffSeconds > 0f && UnitStat != null)
			{
				RemoveJustDashCritBuff();
				appliedJustDashCritBonus = justDashCritBonus;
				UnitStat[UnitStatType.CRITICAL_CHANCE] += appliedJustDashCritBonus;
				justDashCritBuffRemaining = justDashCritBuffSeconds;
			}
			CombatSfx.Play(CombatSfxEvent.Freeze, transform.position, 1.35f, 0.9f);
			GamepadRumbleProfile.Play(RumblePreset.JustDash);
			CombatPopupTextSettings.TryShow("JUST DASH!", transform.position + Vector3.up * 1.6f, CombatPopupImportance.Key);
			if (SurvivalFeel.Instance != null && resourceManager != null && resourceManager.SurvivalFeel != null)
				SurvivalFeel.Instance.OnCustomMoment(resourceManager.SurvivalFeel.CriticalHit, transform.position);
			return true;
		}

		private void RemoveJustDashCritBuff()
		{
			if (appliedJustDashCritBonus == 0)
				return;
			if (UnitStat != null)
				UnitStat[UnitStatType.CRITICAL_CHANCE] -= appliedJustDashCritBonus;
			appliedJustDashCritBonus = 0;
			justDashCritBuffRemaining = 0f;
		}

		private void TickJustDashBuff()
		{
			if (appliedJustDashCritBonus == 0)
				return;
			justDashCritBuffRemaining -= Time.deltaTime;
			if (justDashCritBuffRemaining <= 0f)
				RemoveJustDashCritBuff();
		}

		public void AddAbsorber(IDamageAbsorber absorber) => absorbers.Add(absorber);
		public void RemoveAbsorber(IDamageAbsorber absorber) => absorbers.Remove(absorber);

		private bool TryAbsorb(DamageInfo damageInfo)
		{
			foreach (IDamageAbsorber absorber in absorbers)
			{
				if (absorber.TryAbsorb(damageInfo))
					return true;
			}
			return false;
		}

		public override void ReceiveDamage(DamageInfo damageInfo)
		{
			// 상태이상 틱. 무적과 부활은 지키고, 보호막과 회피는 안 거침 (보호막이 1 짜리 틱에 다 깎이지 않게)
			if (damageInfo.type == DamageType.StatusTick)
			{
				if (IsForcedInvincible || invincibleRoutine != null || TryRevive(damageInfo))
					return;
				base.ReceiveDamage(damageInfo);
				return;
			}

			if (damageInfo.ignoreInvincible == false && IsForcedInvincible)
				return;

			// 피격 무적 중에는 보호막을 깎지 않음
			if (damageInfo.ignoreInvincible == false && invincibleRoutine == null && TryTriggerJustDash())
				return;
			if (damageInfo.ignoreInvincible == false && invincibleRoutine == null && TryAbsorb(damageInfo))
				return;

			// 일반 피해는 피격 뒤 시작된 무적 시간 동안 막는다.
			// 낙사·검증용 강제 피해처럼 ignoreInvincible을 명시한 호출만 관통한다.
			if (damageInfo.ignoreInvincible == false && (invincibleRoutine != null || RollDodge() || TryRevive(damageInfo)))
				return;

			base.ReceiveDamage(damageInfo);
		}

		private bool RollDodge() => Random.Range(0, DamageCalculation.ROLL_RANGE) < UnitStat[UnitStatType.DODGE];

		// 치명상 직전 처리, 사망 이벤트와 사망 반응이 돌지 않음. 던전 나가기의 강제 피해는 여기 안 옴
		private bool TryRevive(DamageInfo damageInfo)
		{
			if (DungeonManagerBridge.IsDungeon == false || IsAlive == false)
				return false;
			if (UnitStat[UnitStatType.REVIVE_COUNT] <= 0 || damageInfo.damage < UnitStat[UnitStatType.HP_CUR])
				return false;

			UnitStat[UnitStatType.REVIVE_COUNT]--;
			UpgradeTuning tuning = resourceManager.SurvivalFeel.Upgrade;
			int reviveHp = Mathf.CeilToInt(UnitStat[UnitStatType.HP_MAX] * tuning.ReviveHealthRatio);
			// 부활은 회복 감소 제약을 안 받음
			base.ReceiveHeal(Mathf.Max(0, reviveHp - UnitStat[UnitStatType.HP_CUR]));
			GrantInvincibility(tuning.ReviveInvincibility);
			SurvivalFeel.Instance.OnPlayerRevived(transform.position);
			return true;
		}

		// 회복 감소 제약은 플레이어가 받는 회복에만. 남은 소수는 다음 회복에 (작은 회복이 0 으로 사라지지 않게)
		private double healCarry;

		public override void ReceiveHeal(int healAmount)
		{
			int maxHp = UnitStat != null ? UnitStat[UnitStatType.HP_MAX] : 0;
			int beforeHp = UnitStat != null ? UnitStat[UnitStatType.HP_CUR] : 0;
			bool wasLowHp = maxHp > 0 && beforeHp > 0 && beforeHp <= maxHp * 0.25f;
			int scaled = DungeonManagerBridge.ConstraintEffect.ScaleHeal(healAmount, ref healCarry);
			if (scaled > 0)
				base.ReceiveHeal(scaled);
			if (wasLowHp && UnitStat != null && UnitStat[UnitStatType.HP_CUR] > maxHp * 0.25f)
			{
				UiSfx.Play(UiSfxEvent.Confirm);
				CombatPopupTextSettings.TryShow("위기 탈출!", transform.position + Vector3.up * 1.5f, CombatPopupImportance.Detail);
			}
			if (healAmount > scaled)
				DungeonManagerBridge.ReportHealLoss(healAmount - scaled);
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			Health.OnTakeDamage += HandleDamageEffects;
			Health.OnDied += HandleDeathEffects;
			PlayerAvatarSettings.Changed += HandleAvatarSettingsChanged;
			DevContent.Changed += HandleAvatarSettingsChanged;
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			Health.OnTakeDamage -= HandleDamageEffects;
			Health.OnDied -= HandleDeathEffects;
			PlayerAvatarSettings.Changed -= HandleAvatarSettingsChanged;
			DevContent.Changed -= HandleAvatarSettingsChanged;
			// 꺼질 때 코루틴이 멈추므로 몸 색이 번쩍인 채 남지 않게
			ReleaseBodyFlash();
			RemoveJustDashCritBuff();
			justDashUntilTime = float.NegativeInfinity;
			invincibleRoutine = null;
		}

		private void Update() => TickJustDashBuff();

		private void HandleDamageEffects(DamageInfo damageInfo)
		{
			if (DungeonManagerBridge.IsDungeon == false)
				return;

			if (invincibleRoutine != null)
				return;

			CombatSfx.Play(CombatSfxEvent.PlayerHit);
			gameEventManager.Raise(GameEventType.OnPlayerHit);
			// 화면 흔들림, 정지, 가장자리 빨강은 SurvivalFeel 의 PlayerHitFeel. 무적 시간 중 피격은 위에서 걸러져 새 연출 없음
			// 상태이상 틱은 몸 물들임이 이미 보여 화면 연출과 몸 번쩍임 없음
			bool statusTick = damageInfo.type == DamageType.StatusTick;
			SurvivalFeel.Instance.OnPlayerHit(this, damageInfo.damage, statusTick);
			// 틱과 남은 물체에 닿은 피해는 피격 무적을 시작하지 않음. 시작하면 바로 뒤의 큰 공격이 막힘
			if (statusTick || damageInfo.skipsHitInvincibility)
				return;

			if (invincibleRoutine != null)
				StopCoroutine(invincibleRoutine);
			float bonusSeconds = UnitStat[UnitStatType.INVINCIBLE_TIME] / resourceManager.SurvivalFeel.Upgrade.InvincibleTimeStatPerSecond;
			invincibleRoutine = StartCoroutine(InvincibleTime(soManager.InvincibleTime.RuntimeValue + bonusSeconds, true));

			switch (UnitStat[UnitStatType.HP_CUR])
			{
				case > 0:
					// Animator.SetTrigger("AHYA");
					break;
			}
		}

		// blink 를 끄면 깜빡임 없이 무적만. 시간이 느린 연출 중에는 켜진 깜빡임이 몸에 남아 보임 (변신)
		public void GrantInvincibility(float duration, bool blink = true)
		{
			if (duration <= 0f || isActiveAndEnabled == false)
				return;
			if (invincibleRoutine != null)
				StopCoroutine(invincibleRoutine);
			invincibleRoutine = StartCoroutine(InvincibleTime(duration, false, blink));
		}

		protected virtual void HandleDeathEffects()
		{
			// 플레이어 사망 = 게임오버 이벤트 + 슬로모 = 전역 게임상태 → 던전에서만.
			// 아레나에 출전한 인형(Doll)이 죽어도 본진 게임이 끝나면 안 됨(MonsterObject 던전격리 선례 정합).
			// HandleDamageEffects 는 이미 IsDungeon 가드 — death 만 누락이었음(비대칭 해소).
			if (DungeonManagerBridge.IsDungeon)
			{
				CombatSfx.Play(CombatSfxEvent.PlayerDeath);
				SurvivalFeel.Instance.OnPlayerDied(transform.position);
				gameEventManager.Raise(GameEventType.OnPlayerDied);
				EventBusBridge.Publish(new PlayerDefeatedEvent { Monster = Health.LastDamage.damageSource is MonsterObject killer ? killer.UnitData : null });
				timeManager.DoSlowMotion();
			}

			diedX.SetActive(true); // 사망 시각 표시(died X)는 컨텍스트 무관.
		}

		// 피격이면 먼저 몸 전체를 짧게 번쩍, 남은 무적 시간은 약하게 깜빡임. 번쩍임 끄기 설정과 세기 줄이기 (UltFeel_Comfort 번쩍임) 를 따름
		private IEnumerator InvincibleTime(float duration, bool hitFlash, bool blink = true)
		{
			PlayerHitFeelSettings settings = resourceManager.SurvivalFeel.PlayerHit;
			float comfort = resourceManager.SurvivalFeel.Comfort != null ? resourceManager.SurvivalFeel.Comfort.Flash : 1f;
			float flashScale = CombatEffectSettings.Flash ? comfort : 0f;
			flashSprites ??= new[] { headRenderer, bodyRenderer };
			float elapsed = 0f;

			if (hitFlash && settings.BodyFlashSeconds > 0f)
			{
				SetBodyFlash(settings, flashScale);
				float flashSeconds = Mathf.Min(settings.BodyFlashSeconds, duration);
				yield return new WaitForSeconds(flashSeconds);
				elapsed += flashSeconds;
			}

			if (blink == false)
			{
				ReleaseBodyFlash();
				yield return new WaitForSeconds(duration);
				invincibleRoutine = null;
				yield break;
			}

			int blinkCount = (int)((duration - elapsed) / invincibleBlinkInterval);
			bool isLit = false;
			while (blinkCount > 0)
			{
				blinkCount--;
				isLit = isLit == false;
				SetBodyFlash(settings, isLit ? flashScale * settings.InvincibleBlinkStrength : 0f);
				yield return new WaitForSeconds(invincibleBlinkInterval);
			}

			ReleaseBodyFlash();
			invincibleRoutine = null;
		}

		// 3D 모델은 몸 색 합성기 (상태이상 물들임과 같은 속성이라 따로 쓰면 서로 지움), 2D 그림은 PlayerBodyFlash
		private void SetBodyFlash(PlayerHitFeelSettings settings, float weight)
		{
			if (IsAvatar3D)
				bodyColors.SetFlash(settings.BodyFlashColor, weight);
			else
				bodyFlash.Set(MeshParent, flashSprites, settings.BodyFlashColor, weight);
		}

		private void ReleaseBodyFlash()
		{
			bodyFlash.Release();
			bodyColors.ClearFlash();
		}
	}
}
