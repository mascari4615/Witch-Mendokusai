using System.Collections;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;
using VContainer;
using static WitchMendokusai.WMHelper;

namespace WitchMendokusai
{
	public class MonsterObject : UnitObject
	{
		[Header("_" + nameof(MonsterObject))]
		[SerializeField] private Transform hpBar;
		[SerializeField, Min(1)] private int healthPerExperienceTier = 10;
		[SerializeField, Min(1)] private int maxExperienceMultiplier = 5;

		public new Monster UnitData => base.UnitData as Monster;
		public bool IsElite => eliteProfile != null;
		// 숨어서 안 맞고 안 보이는 중 (MonsterHideaway)
		public bool IsHidden { get; private set; }

		public override float HitInvincibleSeconds
		{
			get
			{
				UnitStatusConfig config = ResourceManager.Instance.UnitStatus;
				if (config == null || UnitData == null)
					return 0f;
				return HitInvincibilityRules.Seconds(UnitData.HitInvincibleSeconds, UnitData.Type == MonsterType.Boss, config.BossHitInvincibleSeconds, config.NormalHitInvincibleSeconds);
			}
		}
		// 화면 밖으로 나간 게임 시각. 화면 안이면 음수. MonsterSpawner 가 자동 소멸 판정에 씀
		public float OffscreenSinceTime { get; set; } = -1f;
		// 공격이 세운 물체 (부술 기둥). 멀거나 화면 밖이어도 몬스터 생성기가 반납하거나 옮기지 않음. 나올 때마다 풀림
		public bool IsAnchored { get; set; }

		// TASK-WM-107 Slice 4 — playerProvider 는 base UnitObject.playerProvider (protected) 재사용 (CS0108 hide 해소).
		private SOManager soManager;
		private DataManager dataManager;
		private GameLogic gameLogic;
		private EliteProfile eliteProfile;
		// 나올 때 정해진 체력 배율 (중간 분류). 처음 켜질 때 Start 의 Init 이 체력을 다시 깔므로 기억해 두고 다시 적용
		private float spawnHealthMultiplier = 1f;
		// 나올 때 정해진 몸 크기 배율 (중간 분류). 정예 크기 배율과 곱해짐
		private float spawnScaleMultiplier = 1f;
		private bool eliteGuaranteedChest;
		// 나올 때 몬스터 자산의 특징에 더해 붙는 특징 (예산 방식의 정예 층). 켜지기 전에 정하고 꺼지면 비움
		public IReadOnlyList<MonsterAffix> ExtraAffixes { get; private set; }

		public void SetSpawnHealthMultiplier(float multiplier)
		{
			spawnHealthMultiplier = multiplier;
			if (multiplier > 1f)
				ScaleHealth(multiplier);
		}

		public void SetSpawnScaleMultiplier(float multiplier)
		{
			spawnScaleMultiplier = multiplier;
			ApplyBodyScale();
		}

		// 몸 크기 = 나올 때 배율 x 정예 배율. 어느 쪽이 바뀌어도 같은 식으로 다시 정함
		private void ApplyBodyScale() => Health.SetScaleMultiplier(spawnScaleMultiplier * (eliteProfile != null ? eliteProfile.ScaleMultiplier : 1f));

		public void SetExtraAffixes(IReadOnlyList<MonsterAffix> extraAffixes) => ExtraAffixes = extraAffixes;

		private DungeonThreatEffect threat = DungeonThreatEffect.Identity;
		private HpBarView hpBarView;
		private Animator spriteAnimator;
		private MonsterBodyFx bodyFx;
		private MonsterMeshBody meshBody;
		// 숨기 전에 체력 바가 켜져 있었음
		private bool hidHpBar;
		private readonly List<SpriteRenderer> hidShadows = new();
		private static readonly HashSet<GameObject> hiddenMonsters = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStaticHiddenMonsters() => hiddenMonsters.Clear();

		// 자동 조준이 거를 것. 숨은 몸이 없으면 바로 끝
		public static bool IsHiddenMonster(GameObject candidate) => hiddenMonsters.Count > 0 && hiddenMonsters.Contains(candidate);

		[Header("Visible shape")]
		[SerializeField, Range(0.1f, 1f), Tooltip("플레이어 탄이 맞는 몸 크기. 보이는 몸을 감싼 상자에 대한 비율. 상자 끝은 뿔이나 불꽃 끝이라 비어 있음")] private float visibleShapeFill = 0.9f;
		private BodyShape visibleShape;
		private int visibleShapeFrame = -1;
		private Collider bodyCollider;

		/// <summary> 지금 보이는 몸의 모양. 플레이어 조준과 탄이 씀. 프레임마다 한 번만 잼 </summary>
		public BodyShape VisibleShape
		{
			get
			{
				if (visibleShapeFrame != Time.frameCount)
				{
					visibleShapeFrame = Time.frameCount;
					visibleShape = MeasureVisibleShape();
				}
				return visibleShape;
			}
		}

		/// <summary> 플레이어 탄이 from 에서 to 로 가며 보이는 몸이나 충돌체에 닿았는지 </summary>
		public bool IsTouchedByShot(Vector3 from, Vector3 to, float radius)
			=> VisibleShape.IsTouched(from, to, radius) || ColliderShape().IsTouched(from, to, radius);

		private BodyShape ColliderShape()
		{
			if (bodyCollider == null)
				bodyCollider = GetComponent<Collider>();
			return new BodyShape(bodyCollider.bounds.center, bodyCollider.bounds.extents);
		}

		private BodyShape MeasureVisibleShape()
		{
			bool isMeshShown = meshBody != null && meshBody.Dummy != null;
			Renderer[] bodies = isMeshShown ? meshBody.BodyRenderers : StatusBodies;
			Bounds bounds = default;
			bool hasBounds = false;
			foreach (Renderer body in bodies)
			{
				if (body == null || body.enabled == false || body.gameObject.activeInHierarchy == false || body is ParticleSystemRenderer or TrailRenderer)
					continue;
				if (hasBounds)
					bounds.Encapsulate(body.bounds);
				else
					bounds = body.bounds;
				hasBounds = true;
			}
			return hasBounds ? new BodyShape(bounds.center, bounds.extents * visibleShapeFill) : ColliderShape();
		}

		private HpBarView HpBarView
		{
			get
			{
				if (hpBarView == null)
					hpBarView = hpBar.GetComponent<HpBarView>();
				return hpBarView;
			}
		}

		[Inject]
		public void Construct(PlayerProvider playerProvider, SOManager soManager, DataManager dataManager, TimeManager timeManager, UnitStatCalculator unitStatCalculator,
			ObjectPoolManager objectPoolManager, GameLogic gameLogic)
		{
			this.soManager = soManager;
			this.dataManager = dataManager;
			this.gameLogic = gameLogic;
			SetBaseDeps(timeManager, unitStatCalculator, objectPoolManager, playerProvider);
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			OffscreenSinceTime = -1f;
			IsAnchored = false;
			if (UnitData.Type == MonsterType.Boss)
				GroundGenerator.RegisterAnchor(UnitMovement);
			SpriteRenderer.sharedMaterial = UnitData.Material;
			SpriteRenderer.color = UnitData.Tint;
			ApplySpriteVariant();
			// 3D 몸. 자료가 비거나 설정이 2D 면 2D 몸 그대로 (붙어 있던 3D 몸은 끔)
			ApplyMeshBody();
			ApplyBodyFx();
			MonsterAffixDriver.Attach(this);
			MonsterViewSettings.Changed += ApplyMeshBody;
			ObjectBufferManager.AddObject(ObjectType.Monster, gameObject);
			hpBar.localScale = Vector3.one;
			HpBarView.SetRatio(1f);
			hpBar.gameObject.SetActive(false);

			Health.OnTakeDamage += HandleDamageEffects;
			Health.OnDied += HandleDeathEffects;

			if (UnitData.Type == MonsterType.Boss && DungeonManagerBridge.IsDungeon)
			{
				SurvivalFeel.Instance.OnBossSpawned(transform.position);
				EventBusBridge.Publish(new BossSpawnedEvent { Monster = UnitData });
			}
		}

		protected override void Start()
		{
			base.Start();
			if (spawnHealthMultiplier > 1f)
				ScaleHealth(spawnHealthMultiplier);
			if (eliteProfile != null)
				ApplyEliteHealth();
		}

		// 나올 때와 몬스터 표현 설정이 바뀔 때 (나와 있는 몬스터가 그 자리에서 몸을 바꿔 끼움)
		private void ApplyMeshBody()
		{
			meshBody = MonsterMeshBody.Apply(meshBody, MonsterViewSettings.ResolveBody(UnitData.BodyPrefab3D), SpriteRenderer);
			// 체력 바가 가림을 잴 몸. 2D 로 돌아간 3D 몸은 꺼진 채 남아 있고 더미가 비어 있음
			bool isMeshShown = meshBody != null && meshBody.Dummy != null;
			HpBarView.SetBody(isMeshShown ? meshBody.BodyRenderers : StatusBodies);
		}

		// 생김새 변종: 자료의 Sprites 에 그림이 있으면 나올 때마다 하나를 고름.
		// 프레임 애니메이션이 그림을 덮어쓰므로 변종이 있으면 애니메이터를 끄고, 움직임은 재질 셰이더의 젤 출렁임이 맡음
		private void ApplySpriteVariant()
		{
			bool hasVariants = UnitData.Sprites != null && UnitData.Sprites.Count > 0;
			if (spriteAnimator == null)
				spriteAnimator = SpriteRenderer.GetComponentInParent<Animator>(true);
			if (spriteAnimator != null)
				spriteAnimator.enabled = hasVariants == false;
			if (hasVariants == false)
				return;
			SpriteRenderer.sprite = UnitData.Sprites[Random.Range(0, UnitData.Sprites.Count)];
		}

		/// <summary> 지금 조종 중인 플레이어의 트랜스폼. 없으면 null. 몸 연출 (촉수가 플레이어를 향해 뻗기) 이 읽음 </summary>
		public Transform PlayerTransform => playerProvider != null && playerProvider.HasObject ? playerProvider.CurrentObject.transform : null;

		// 풀 첫 사용은 Start 의 재-Init 포함, 적용 자리는 Init 안
		public void SetThreat(DungeonThreatEffect threatEffect) => threat = threatEffect;

		public override void Init(Unit unitData)
		{
			base.Init(unitData);
			ApplyThreat();
			ApplyGrudge();
		}

		// 조종 중인 인형이 미워하는 인형이면 사나워짐
		private void ApplyGrudge()
		{
			PlayerObject player = playerProvider.CurrentObject;
			if (player != null && UnitData.Grudge.Hates(player.UnitData))
				UnitData.Grudge.Apply(UnitStat);
		}

		// 방어력. 상태이상 틱 (몸 안 피해) 과 강제 피해 (화면 청소의 즉사) 는 안 줄임
		public override void ReceiveDamage(DamageInfo damageInfo)
		{
			// 강제 피해 (화면 청소) 만 들어감. 상태이상 틱은 강제여도 막음
			if (IsHidden && (damageInfo.ignoreInvincible == false || damageInfo.type == DamageType.StatusTick))
				return;
			if (damageInfo.type != DamageType.StatusTick && damageInfo.ignoreInvincible == false)
				damageInfo.damage = ArmorRules.Reduce(damageInfo.damage, UnitStat[UnitStatType.ARMOR]);
			base.ReceiveDamage(damageInfo);
		}

		// 몸 효과. 프리팹을 여러 종이 나눠 써서 켜질 때마다 자산대로
		private void ApplyBodyFx()
		{
			if (UnitData.BodyFx == null)
			{
				if (bodyFx != null)
					bodyFx.Hide();
				return;
			}
			if (bodyFx == null)
				bodyFx = gameObject.AddComponent<MonsterBodyFx>();
			bodyFx.Show(UnitData.BodyFx);
		}

		// 몸 효과와 체력 바까지 감춤. 그림은 떠오르고 떨어지는 동안 보여야 해서 부르는 쪽이 정함
		public void SetHidden(bool isHidden)
		{
			if (IsHidden == isHidden)
				return;
			IsHidden = isHidden;
			if (isHidden)
			{
				hiddenMonsters.Add(gameObject);
				hidHpBar = hpBar.gameObject.activeSelf;
				hpBar.gameObject.SetActive(false);
				if (bodyFx != null)
					bodyFx.Hide();
				HideShadows();
				return;
			}
			hiddenMonsters.Remove(gameObject);
			hpBar.gameObject.SetActive(hidHpBar);
			ApplyBodyFx();
			ShowShadows();
		}

		// 몸 그림 말고 따라다니는 그림 (바닥 그림자)
		private void HideShadows()
		{
			foreach (SpriteRenderer part in GetComponentsInChildren<SpriteRenderer>())
			{
				if (part == SpriteRenderer || part.enabled == false)
					continue;
				part.enabled = false;
				hidShadows.Add(part);
			}
		}

		private void ShowShadows()
		{
			foreach (SpriteRenderer part in hidShadows)
			{
				if (part != null)
					part.enabled = true;
			}
			hidShadows.Clear();
		}

		private void ApplyThreat()
		{
			if (threat.Level == 0)
				return;
			UnitStat[UnitStatType.HP_MAX_STAT] = threat.ScaleEnemyHealth(UnitStat[UnitStatType.HP_MAX_STAT]);
			UnitStat[UnitStatType.HP_MAX] = threat.ScaleEnemyHealth(UnitStat[UnitStatType.HP_MAX]);
			UnitStat[UnitStatType.HP_CUR] = UnitStat[UnitStatType.HP_MAX];
			UnitStat[UnitStatType.MOVEMENT_SPEED] = threat.ScaleEnemySpeed(UnitStat[UnitStatType.MOVEMENT_SPEED]);
		}

		public void MakeElite(EliteProfile profile, bool guaranteedChest)
		{
			eliteProfile = profile;
			eliteGuaranteedChest = guaranteedChest;
			ApplyEliteHealth();
			ApplyBodyScale();
			// 변종 색 위에 정예 색을 곱함. 정예 돌진, 정예 장판도 종류가 보이게
			SpriteRenderer.color = UnitData.KeepsTintAsElite ? UnitData.Tint : UnitData.Tint * profile.Tint;
			MonsterAffixDriver.ReapplyTint(this);
			// 바 판은 지면에 눕혀져 있어 z가 두께
			hpBar.localScale = new Vector3(profile.HpBarScale, 1f, profile.HpBarThickness);
			HpBarView.SetRatio(1f);
			hpBar.gameObject.SetActive(true);
			SurvivalFeel.Instance.RegisterElite(this);
		}

		private void ApplyEliteHealth() => ScaleHealth(eliteProfile.HealthMultiplier);

		// 켠 직후 체력을 배율만큼 키우고 가득 채움 (중간 분류와 정예가 씀)
		// UpdateStat 재호출 대신 직접 배율. 재호출하면 던전 제약 효과가 한 번 더 더해짐
		public void ScaleHealth(float multiplier)
		{
			UnitStat[UnitStatType.HP_MAX_STAT] = Mathf.CeilToInt(UnitStat[UnitStatType.HP_MAX_STAT] * multiplier);
			UnitStat[UnitStatType.HP_MAX] = Mathf.CeilToInt(UnitStat[UnitStatType.HP_MAX] * multiplier);
			UnitStat[UnitStatType.HP_CUR] = UnitStat[UnitStatType.HP_MAX];
		}

		private void ClearElite()
		{
			if (eliteProfile == null)
				return;
			eliteProfile = null;
			eliteGuaranteedChest = false;
			ApplyBodyScale();
			SpriteRenderer.color = UnitData.Tint;
			if (SurvivalFeel.Instance != null)
				SurvivalFeel.Instance.UnregisterElite(this);
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			MonsterViewSettings.Changed -= ApplyMeshBody;
			GroundGenerator.UnregisterAnchor(UnitMovement);
			ObjectBufferManager.RemoveObject(ObjectType.Monster, gameObject);
			StopAllCoroutines();
			IsHidden = false;
			hiddenMonsters.Remove(gameObject);
			ShowShadows();
			hpBar.gameObject.SetActive(false);
			ClearElite();
			ExtraAffixes = null;
			spawnHealthMultiplier = 1f;
			if (spawnScaleMultiplier != 1f)
			{
				spawnScaleMultiplier = 1f;
				ApplyBodyScale();
			}
			threat = DungeonThreatEffect.Identity;

			Health.OnTakeDamage -= HandleDamageEffects;
			Health.OnDied -= HandleDeathEffects;
		}

		private void Update()
		{
			if (hpBar.gameObject.activeSelf == false)
				return;
			// hpBar가 항상 카메라를 바라보도록 설정 (이때, Y축만 회전함. X나 Z축은 회전하지 않음)
			hpBar.LookAt(Camera.main.transform.position, Vector3.up);
			hpBar.rotation = Quaternion.Euler(0, hpBar.rotation.eulerAngles.y, 0);
		}

		// 치유 (치유 파동 특징) 도 체력 바에 보이게. 바가 꺼져 있으면 켜지 않음
		public override void ReceiveHeal(int healAmount)
		{
			base.ReceiveHeal(healAmount);
			HpBarView.SetRatio((float)UnitStat[UnitStatType.HP_CUR] / UnitStat[UnitStatType.HP_MAX]);
		}

		private void HandleDamageEffects(DamageInfo damageInfo)
		{
			// 던전 UI 추적(LastHitMonsterObject)은 던전에서만 — 아레나 피격이 던전 "마지막 피격 몬스터" 패널을 오염 X.
			if (DungeonManagerBridge.IsDungeon)
			{
				soManager.LastHitMonsterObject.RuntimeValue = this;
				if (IsAlive)
					SurvivalFeel.Instance.OnMonsterHit(transform.position, damageInfo);
			}

			// hpBar 갱신은 컨텍스트 무관(아레나 관전서도 체력 표시 유용).
			HpBarView.SetRatio((float)UnitStat[UnitStatType.HP_CUR] / UnitStat[UnitStatType.HP_MAX]);
			if (IsHidden)
				hidHpBar = true;
			else
				hpBar.gameObject.SetActive(true);
		}

		protected virtual void HandleDeathEffects()
		{
			// 특징의 쓰러질 때 일 (터짐, 분열) 은 몸을 끄기 전에. 구독 순서에 기대지 않음
			MonsterAffixDriver.NotifyDeath(this);
			// 던전 전용 side-effect(loot 드랍·킬 카운트) 는 던전에서만 — 아레나(비-던전)서 사망 시
			// 전리품/경험치 오브가 바닥에 흩뿌려지거나 DungeonStat 이 오염되지 않게 격리(PlayerObject 선례).
			if (DungeonManagerBridge.IsDungeon)
			{
				DropLoot();

				if (UnitData.Type == MonsterType.Boss)
				{
					CombatSfx.Play(CombatSfxEvent.BossKill);
					SurvivalFeel.Instance.OnBossKilled(transform.position);
				}
				else if (eliteProfile != null)
					SurvivalFeel.Instance.OnEliteKilled(transform.position);
				else
					SurvivalFeel.Instance.OnMonsterKilled(transform.position);

				if (eliteProfile != null)
				{
					gameLogic.SpawnEliteReward(eliteProfile, transform.position, eliteGuaranteedChest);
					EventBusBridge.Publish(new EliteKilledEvent { Monster = UnitData, ExpValue = eliteProfile.ExpValue });
				}

				if (UnitData.Type == MonsterType.Boss)
				{
					dataManager.DungeonStat[DungeonStatType.BOSS_KILL]++;
					EventBusBridge.Publish(new BossKilledEvent { Monster = UnitData });
				}
				dataManager.DungeonStat[DungeonStatType.MONSTER_KILL]++;
				EventBusBridge.Publish(new MonsterKilledEvent { Position = transform.position, Monster = UnitData, IsElite = eliteProfile != null });
			}

			StopAllCoroutines();

			// Animator.SetTrigger("COLLAPSE");
			ObjectBufferManager.RemoveObject(ObjectType.Monster, gameObject);

			gameObject.SetActive(false); // 사망 비활성은 컨텍스트 무관(아레나 유닛도 죽으면 사라짐).
		}

		protected virtual void DropLoot()
		{
			gameLogic.SpawnLootItem(UnitData.Loots, transform.position);
			gameLogic.SpawnGameItem(transform.position);
			// 경험치는 위협 단계 체력 배율과 무관
			int rewardMultiplier = Mathf.Clamp(Mathf.CeilToInt((float)threat.UnscaleEnemyHealth(UnitStat[UnitStatType.HP_MAX_STAT]) / healthPerExperienceTier), 1, maxExperienceMultiplier);
			gameLogic.SpawnExpOrb(transform.position, rewardMultiplier);
		}

		protected Vector3 GetRot()
		{
			return new Vector3(0, 0,
				(Mathf.Atan2(playerProvider.Current.transform.position.y - (transform.position.y + 0.8f),
					playerProvider.Current.transform.position.x - transform.position.x) * Mathf.Rad2Deg) - 90);
		}

		protected Vector3 GetDirection()
		{
			return (playerProvider.Current.transform.position - transform.position).normalized;
		}

		protected bool IsPlayerRight()
		{
			return playerProvider.Current.transform.position.x > transform.position.x;
		}
	}
}
