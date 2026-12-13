using System.Collections.Generic;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	public class SurvivalFeel : MonoBehaviour
	{
		public static SurvivalFeel Instance { get; private set; }

		private ResourceManager resourceManager;
		private CameraManager cameraManager;
		private TimeManager timeManager;
		private GameEventManager gameEventManager;
		private PlayerProvider playerProvider;

		private ParticleSystem shards;
		private ParticleSystem rings;
		private ParticleSystem flashes;
		private ParticleSystem impactRings;
		private ParticleSystem unscaledShards;
		private ParticleSystem unscaledRings;
		private Material impactFlashMaterial;
		private readonly List<MonsterObject> elites = new();

		private float shakeEnergy;
		private float nextSmallShakeTime;
		private float nextKillHitstopTime;
		private float nextCritHitstopTime;
		private float nextAuraTime;
		private float nextEliteRingTime;
		private readonly KillFeverState feverState = new();
		private UnitStat feverTargetStat;
		private int appliedFeverAttackSpeed;
		private int appliedFeverCritChance;

		public bool IsFeverActive => feverState.IsActive;
		private float burstWindowEnd;
		private int burstCount;
		private float muzzleWindowEnd;
		private int muzzleCount;
		private UnityEngine.UI.Image hitFlashImage;
		private PlayerHitFeel playerHitFeel;
		private readonly Dictionary<string, int> lastSoundFrames = new();
		private int killChainStep;
		private float lastKillChainTime = float.NegativeInfinity;

		private SurvivalFeelConfig Config => resourceManager.SurvivalFeel;

		[Inject]
		public void Construct(ResourceManager resourceManager, CameraManager cameraManager, TimeManager timeManager, GameEventManager gameEventManager, PlayerProvider playerProvider, InputManager inputManager)
		{
			this.resourceManager = resourceManager;
			this.cameraManager = cameraManager;
			this.timeManager = timeManager;
			this.gameEventManager = gameEventManager;
			this.playerProvider = playerProvider;
			Instance = this;
			BuildSystems();
			SurvivalLowHealthVignette edge = gameObject.AddComponent<SurvivalLowHealthVignette>();
			edge.Init(resourceManager, playerProvider);
			playerHitFeel = gameObject.AddComponent<PlayerHitFeel>();
			playerHitFeel.Init(resourceManager, timeManager, edge);
			gameObject.AddComponent<SurvivalOffscreenMarkers>().Init(resourceManager, playerProvider, this);
			gameObject.AddComponent<SurvivalMinimap>().Init(resourceManager, playerProvider, this, inputManager);
			gameEventManager.RegisterCallback(GameEventType.OnLevelUp, OnLevelUp);
		}

		private void OnDestroy()
		{
			RemoveFeverBuff();
			if (impactFlashMaterial != null)
			{
				Destroy(impactFlashMaterial);
				impactFlashMaterial = null;
			}
			if (Instance == this)
				Instance = null;
			gameEventManager?.UnregisterCallback(GameEventType.OnLevelUp, OnLevelUp);
		}

		private static readonly int SHAPE_ID = Shader.PropertyToID("_Shape");
		private static readonly int INTENSITY_ID = Shader.PropertyToID("_Intensity");

		private void BuildSystems()
		{
			shards = BuildSystem("Shards", Config.ShardMaterial, false, ParticleSystemRenderMode.Stretch);
			rings = BuildSystem("Rings", Config.RingMaterial, false, ParticleSystemRenderMode.HorizontalBillboard);
			// 타격 섬광은 서브컬쳐풍 4각 별섬광+사선 슬래시 모드(_Shape = 3) 전용 재질 인스턴스 사용
			Material flashMat = Config.FlashMaterial;
			if (flashMat != null && flashMat.HasProperty(SHAPE_ID))
			{
				impactFlashMaterial = new Material(flashMat) { name = "AnimeImpactFlash_Runtime" };
				impactFlashMaterial.SetFloat(SHAPE_ID, 3f);
				if (impactFlashMaterial.HasProperty(INTENSITY_ID))
					impactFlashMaterial.SetFloat(INTENSITY_ID, 1.9f);
				flashMat = impactFlashMaterial;
			}
			flashes = BuildSystem("Flashes", flashMat, false, ParticleSystemRenderMode.Billboard);
			impactRings = BuildSystem("ImpactRings", Config.RingMaterial, false, ParticleSystemRenderMode.Billboard, true);
			unscaledShards = BuildSystem("UnscaledShards", Config.ShardMaterial, true, ParticleSystemRenderMode.Stretch);
			unscaledRings = BuildSystem("UnscaledRings", Config.RingMaterial, true, ParticleSystemRenderMode.HorizontalBillboard);
		}

		private ParticleSystem BuildSystem(string systemName, Material material, bool unscaled, ParticleSystemRenderMode renderMode, bool ringShape = false)
		{
			GameObject host = new(systemName);
			host.SetActive(false);
			host.transform.SetParent(transform, false);
			ParticleSystem system = host.AddComponent<ParticleSystem>();
			ParticleSystem.MainModule main = system.main;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.useUnscaledTime = unscaled;
			main.playOnAwake = false;
			main.loop = false;
			main.maxParticles = Config.MaxParticles;
			main.gravityModifier = 0f;
			ParticleSystem.EmissionModule emission = system.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = system.shape;
			shape.enabled = false;

			bool ring = renderMode == ParticleSystemRenderMode.HorizontalBillboard || ringShape;
			ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
			size.enabled = true;
			size.size = new ParticleSystem.MinMaxCurve(1f, ring
				? AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f)
				: AnimationCurve.Linear(0f, 1f, 1f, 0f));
			ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
			color.enabled = true;
			Gradient fade = new();
			fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
				new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(ring ? 0.6f : 1f, 0.5f), new GradientAlphaKey(0f, 1f) });
			color.color = fade;
			if (ring == false)
			{
				// 속도 상한 감쇠는 조각을 출발점 근처에 묶어 한 점처럼 보임. 상한 없이 감쇠만
				ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
				limit.enabled = true;
				limit.dampen = 0f;
				limit.drag = Config.ShardDrag;
				limit.multiplyDragByParticleSize = false;
				limit.multiplyDragByParticleVelocity = false;
			}

			ParticleSystemRenderer systemRenderer = host.GetComponent<ParticleSystemRenderer>();
			systemRenderer.sharedMaterial = material;
			systemRenderer.renderMode = renderMode;
			systemRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			systemRenderer.receiveShadows = false;
			if (ring == false && renderMode == ParticleSystemRenderMode.Stretch)
			{
				systemRenderer.velocityScale = 0.085f;
				systemRenderer.lengthScale = 2.1f;
			}
			host.SetActive(true);
			system.Play();
			return system;
		}

		private void Update()
		{
			shakeEnergy = Mathf.Max(0f, shakeEnergy - Config.ShakeDecay * Time.unscaledDeltaTime);
			UpdateFever();
			UpdateEliteAura();
			ExpObject.TickMotion(Config, Time.time);
		}

		private void UpdateFever()
		{
			bool inRun = DungeonManager.Instance != null && DungeonManager.Instance.IsDungeon;
			if (inRun == false)
			{
				if (feverState.IsActive || appliedFeverAttackSpeed != 0 || appliedFeverCritChance != 0)
				{
					RemoveFeverBuff();
					feverState.Reset();
				}
				return;
			}
			if (feverState.Tick(Time.deltaTime, Config.FeverCooldownSeconds))
				RemoveFeverBuff();
		}

		private void ApplyFeverBuff()
		{
			if (playerProvider == null || playerProvider.Current == null)
				return;
			RemoveFeverBuff();
			SurvivalFeelConfig config = Config;
			feverTargetStat = playerProvider.Current.UnitStat;
			appliedFeverAttackSpeed = config.FeverAttackSpeedBonus;
			appliedFeverCritChance = config.FeverCritChanceBonus;
			feverTargetStat[UnitStatType.ATTACK_SPEED_BONUS] += appliedFeverAttackSpeed;
			feverTargetStat[UnitStatType.CRITICAL_CHANCE] += appliedFeverCritChance;
		}

		private void RemoveFeverBuff()
		{
			if (feverTargetStat == null)
				return;
			feverTargetStat[UnitStatType.ATTACK_SPEED_BONUS] -= appliedFeverAttackSpeed;
			feverTargetStat[UnitStatType.CRITICAL_CHANCE] -= appliedFeverCritChance;
			feverTargetStat = null;
			appliedFeverAttackSpeed = 0;
			appliedFeverCritChance = 0;
		}

		private void UpdateEliteAura()
		{
			if (elites.Count == 0 || Time.time < nextAuraTime)
				return;
			SurvivalFeelConfig config = Config;
			nextAuraTime = Time.time + config.EliteAuraInterval;
			bool ring = Time.time >= nextEliteRingTime;
			if (ring)
				nextEliteRingTime = Time.time + config.EliteRingInterval;
			for (int i = elites.Count - 1; i >= 0; i--)
			{
				MonsterObject elite = elites[i];
				if (elite == null || elite.gameObject.activeInHierarchy == false)
				{
					elites.RemoveAt(i);
					continue;
				}
				EmitShards(shards, elite.transform.position, config.EliteAura, config.EliteAura.Color);
				if (ring)
					EmitRing(rings, elite.transform.position, config.EliteAura, config.EliteAura.Color);
			}
		}

		public IReadOnlyList<MonsterObject> Elites => elites;
		public void RegisterElite(MonsterObject elite) => elites.Add(elite);
		public void UnregisterElite(MonsterObject elite) => elites.Remove(elite);

		public void OnMonsterHit(Vector3 position, DamageInfo damageInfo)
		{
			SurvivalFeelConfig config = Config;
			bool isCritical = damageInfo.type == DamageType.Critical;
			DungeonDamageTracker.RecordHit(damageInfo.equipmentDataId, damageInfo.damage, isCritical);
			WeaponComboOverdriveRules.TryTriggerExplosion(position, damageInfo);
			FeelMoment moment = isCritical ? config.CriticalHit : config.Hit;
			RequestSmallShake(moment.Shake);
			if (isCritical && moment.Hitstop > 0f && Time.unscaledTime >= nextCritHitstopTime)
			{
				nextCritHitstopTime = Time.unscaledTime + config.CritHitstopInterval;
				timeManager.HitStop(moment.Hitstop, moment.HitstopScale);
			}
			if (TakeBurst() == false)
				return;
			Color hitColor = isCritical ? moment.Color : HitColor(damageInfo.equipmentDataId);
			Vector3 impactPos = position + Vector3.up * config.ImpactHeight;
			EmitShards(shards, position, moment, hitColor);
			EmitFlash(impactPos, moment, hitColor);
			if (isCritical)
				EmitFlash(impactPos, moment, Color.Lerp(hitColor, Color.white, 0.45f), 0.72f);
			EmitImpactRing(impactPos, moment, hitColor);
		}

		// 플레이어 탄이 나간 순간의 총구 섬광. 기본공격은 절제하고 강화 단계(powerScale)에 따라 점진 확대
		public void OnPlayerShot(Vector3 position, Vector3 direction, float powerScale = 1f)
		{
			BulletLook look = Config.PlayerBullet;
			if (Time.unscaledTime >= muzzleWindowEnd)
			{
				muzzleWindowEnd = Time.unscaledTime + 1f;
				muzzleCount = 0;
			}
			if (++muzzleCount > look.MuzzlePerSecond)
				return;
			float shotScale = Mathf.Clamp(powerScale, 0.7f, 2f);
			EmitFlash(position, look.Muzzle, look.Muzzle.Color, shotScale);
			int shardCount = Mathf.RoundToInt(look.Muzzle.Shards * Mathf.Lerp(1f, 1.8f, Mathf.Clamp01(shotScale - 1f)));
			if (shardCount <= 0)
				return;
			ParticleSystem.EmitParams emitParams = new() { startLifetime = look.Muzzle.ShardLife, startColor = look.Muzzle.Color, applyShapeToPosition = false };
			for (int i = 0; i < shardCount; i++)
			{
				// 진행 방향 앞쪽 부채꼴로 튀는 조각
				Vector3 spray = (direction + Random.insideUnitSphere * 0.45f).normalized;
				emitParams.position = position;
				emitParams.velocity = spray * (look.Muzzle.ShardSpeed * Random.Range(0.6f, 1f));
				emitParams.startSize = look.Muzzle.ShardSize * shotScale * Random.Range(0.7f, 1.15f);
				shards.Emit(emitParams, 1);
			}
		}

		public static float KillChainVisualScale(int step, float scalePerStep)
			=> 1f + Mathf.Max(0, step) * Mathf.Max(0f, scalePerStep);

		public void OnMonsterKilled(Vector3 position)
		{
			SurvivalFeelConfig config = Config;
			if (feverState.RegisterKill(Time.time, config.FeverKillThreshold, config.FeverWindowSeconds, config.FeverDurationSeconds))
			{
				ApplyFeverBuff();
				Vector3 feverPos = playerProvider != null && playerProvider.CurrentObject != null ? playerProvider.CurrentObject.transform.position : position;
				PlayMoment(config.FeverStart, feverPos, false);
				WeaponComboOverdriveRules.PlayFeverBurstFeedback(feverPos);
			}
			RequestSmallShake(config.Kill.Shake);
			if (config.Kill.Hitstop > 0f && Time.unscaledTime >= nextKillHitstopTime)
			{
				nextKillHitstopTime = Time.unscaledTime + config.KillHitstopInterval;
				timeManager.HitStop(config.Kill.Hitstop, config.Kill.HitstopScale);
			}
			if (TakeBurst() == false)
				return;
			float chainScale = KillChainVisualScale(killChainStep, config.KillChainVisualScalePerStep);
			Vector3 impactPos = position + Vector3.up * config.ImpactHeight;
			EmitShards(shards, position, config.Kill, config.Kill.Color, chainScale);
			EmitRing(rings, position, config.Kill, config.Kill.Color, chainScale);
			EmitFlash(impactPos, config.Kill, config.Kill.Color, chainScale);
			EmitImpactRing(impactPos, config.Kill, config.Kill.Color, chainScale);
		}

		public void OnEliteKilled(Vector3 position)
		{
			PlayMoment(Config.EliteKill, position, false);
			GamepadRumbleProfile.Play(RumblePreset.Execute);
			if (TakeSound("elite_kill"))
				CombatSfx.Play(CombatSfxEvent.ClearBlast, position, 1.25f, 0.65f);
		}
		public void OnSwarmStarted(Vector3 position) => PlayMoment(Config.SwarmStart, position, false);
		public void OnBossSpawned(Vector3 position) => PlayMoment(Config.BossSpawn, position, false);
		public void OnBossPhaseChanged(Vector3 position)
		{
			SurvivalFeelConfig config = Config;
			PlayMoment(config.BossSpawn, position, false);
			if (config.BossSpawn.Hitstop <= 0f && timeManager != null)
				timeManager.HitStop(0.08f, 0.04f);
			if (rings != null)
				EmitRing(rings, position, config.BossSpawn, config.BossSpawn.Color, 1.35f);
		}
		public void OnBossKilled(Vector3 position)
		{
			SurvivalFeelConfig config = Config;
			PlayMoment(config.BossKill, position, false);
			GamepadRumbleProfile.Play(RumblePreset.BossKill);
			if (rings != null)
				EmitRing(rings, position, config.BossKill, config.BossKill.Color, 1.45f);
		}
		public void OnPlayerDied(Vector3 position) => PlayMoment(Config.PlayerDeath, position, true);
		public void OnPlayerRevived(Vector3 position) => PlayMoment(Config.PlayerRevive, position, true);

		public void OnResonanceAwakening(Vector3 position) => PlayMoment(Config.ResonanceAwakening, position, true);
		public void OnResonanceBurst(Vector3 position) => PlayMoment(Config.ResonanceBurst, position, false);
		public void OnFreezePicked(Vector3 position) => PlayMoment(Config.FreezePick, position, false);
		public void OnClearPicked(Vector3 position) => PlayMoment(Config.ClearPick, position, false);
		public void OnChestOpened(Vector3 position) => PlayMoment(Config.ChestOpen, position, true);
		// 연출 값이 다른 자료에 있는 순간 (숙련 막대가 찬 순간). 판 시간 기준
		public void OnCustomMoment(FeelMoment moment, Vector3 position) => PlayMoment(moment, position, false);

		public void OnExpPicked(Vector3 position)
		{
			if (TakeBurst())
				EmitShards(shards, position, Config.ExpPickup, Config.ExpPickup.Color);
		}

		// 같은 소리는 SameSoundFrameInterval 프레임에 한 번. 줍기 소리가 한 프레임에 겹쳐 커지는 것 방지
		public bool TakeSound(string soundKey)
		{
			int frame = Time.frameCount;
			if (lastSoundFrames.TryGetValue(soundKey, out int lastFrame) && frame - lastFrame < Config.SameSoundFrameInterval)
				return false;
			lastSoundFrames[soundKey] = frame;
			return true;
		}

		// 처치음 (MonsterPop) 음높이 배수. 연달아 처치할수록 음계를 따라 오름 (사운드 조사 S11). 실시간 기준이라 정지 연출에 안 끊김
		// 들여다보기만 하고 칸은 안 올림. 소리가 실제로 났을 때 CommitKillChain 으로 올려야 간격 제한에 걸러진 처치가 음계를 건너뛰지 않음
		public float PeekKillChainPitch()
			=> KillChainPitch.Multiplier(NextKillChainStep(), Config.KillChainScale);

		public void CommitKillChain()
		{
			killChainStep = NextKillChainStep();
			lastKillChainTime = Time.unscaledTime;
		}

		private int NextKillChainStep()
			=> KillChainPitch.NextStep(killChainStep, lastKillChainTime, Time.unscaledTime, Config.KillChainWindowSeconds, Config.KillChainMaxStep);

		public void OnWeaponBurst(Vector3 position, FeelMoment moment)
		{
			RequestSmallShake(moment.Shake);
			if (TakeBurst() == false)
				return;
			EmitShards(shards, position, moment, moment.Color);
			EmitRing(rings, position, moment, moment.Color);
		}

		// 무적 시간이 아닌 피격만 옴 (PlayerObject 가 거름). 화면 전체 빨강은 애니메이션 색 알파에 곱셈, 나머지 화면 연출은 PlayerHitFeel
		public void OnPlayerHit(PlayerObject player, int damage, bool statusTick)
		{
			if (hitFlashImage == null)
				hitFlashImage = FindHitFlashImage();
			hitFlashImage.canvasRenderer.SetAlpha(Config.PlayerHitFlashStrength);
			if (statusTick == false)
				playerHitFeel.Play(player, damage);
		}

		private UnityEngine.UI.Image FindHitFlashImage()
		{
			foreach (Animator animator in FindObjectsByType<Animator>())
				if (animator.runtimeAnimatorController == Config.PlayerHitFlashController)
					return animator.GetComponentInChildren<UnityEngine.UI.Image>(true);
			throw new System.InvalidOperationException("피격 화면 효과 없음");
		}

		private void OnLevelUp()
		{
			if (DungeonManagerBridge.IsDungeon == false)
				return;
			SurvivalFeelConfig config = Config;
			PlayerObject player = playerProvider.CurrentObject;
			PlayMoment(config.LevelUp, player.transform.position, true);
			player.Health.PunchScale(config.LevelUpPopScale, config.LevelUpPopTime);
		}

		private void PlayMoment(FeelMoment moment, Vector3 position, bool unscaled)
		{
			RequestShake(moment.Shake);
			if (moment.Hitstop > 0f)
				timeManager.HitStop(moment.Hitstop, moment.HitstopScale);
			EmitShards(unscaled ? unscaledShards : shards, position, moment, moment.Color);
			EmitRing(unscaled ? unscaledRings : rings, position, moment, moment.Color);
			if (unscaled == false)
			{
				Vector3 impactPos = position + Vector3.up * Config.ImpactHeight;
				EmitFlash(impactPos, moment, moment.Color);
				EmitImpactRing(impactPos, moment, moment.Color);
			}
		}

		private void RequestSmallShake(float amplitude)
		{
			if (amplitude <= 0f || Time.unscaledTime < nextSmallShakeTime)
				return;
			nextSmallShakeTime = Time.unscaledTime + Config.SmallShakeInterval;
			RequestShake(amplitude);
		}

		private void RequestShake(float amplitude)
		{
			float scale = FeelIntensitySettings.Scale();
			if (scale <= 0f)
				return;
			float scaled = amplitude * scale;
			float allowed = Mathf.Min(scaled, Config.ShakeCap - shakeEnergy);
			if (allowed <= 0f)
				return;
			shakeEnergy += allowed;
			cameraManager.GenerateCameraImpulse(allowed);
		}

		private bool TakeBurst()
		{
			if (Time.unscaledTime >= burstWindowEnd)
			{
				burstWindowEnd = Time.unscaledTime + 1f;
				burstCount = 0;
			}
			burstCount++;
			return burstCount <= Config.BurstsPerSecond;
		}

		private Color HitColor(int equipmentId)
		{
			SurvivalFeelConfig config = Config;
			for (int i = 0; i < config.WeaponHitColors.Count; i++)
				if (config.WeaponHitColors[i].EquipmentId == equipmentId)
					return config.WeaponHitColors[i].Color;
			return config.DefaultHitColor;
		}

		private void EmitShards(ParticleSystem system, Vector3 position, FeelMoment moment, Color color, float sizeScale = 1f)
		{
			if (moment.Shards <= 0)
				return;
			ParticleSystem.EmitParams emitParams = new()
			{
				startLifetime = moment.ShardLife,
				startColor = color,
				applyShapeToPosition = false,
			};
			SurvivalFeelConfig config = Config;
			Vector3 origin = position + Vector3.up * config.ImpactHeight;
			float burstTurn = Random.value;
			for (int i = 0; i < moment.Shards; i++)
			{
				Vector3 direction = ShardSpread.Direction(i, moment.Shards, burstTurn, Random.value * config.ShardAngleJitter, Random.value * config.ShardLift);
				emitParams.position = origin + direction * (config.ShardOriginSpread * Random.value);
				emitParams.velocity = direction * (moment.ShardSpeed * Random.Range(0.5f, 1f));
				emitParams.startSize = moment.ShardSize * sizeScale * Random.Range(0.6f, 1.2f);
				system.Emit(emitParams, 1);
			}
		}

		private void EmitFlash(Vector3 position, FeelMoment moment, Color color, float sizeScale = 1f)
		{
			float scale = FeelIntensitySettings.Scale();
			if (moment.FlashSize <= 0f || scale <= 0f)
				return;
			color.a *= scale;
			ParticleSystem.EmitParams emitParams = new()
			{
				position = position,
				velocity = Vector3.zero,
				startSize = moment.FlashSize * sizeScale * Mathf.Lerp(0.5f, 1f, scale),
				startLifetime = moment.FlashLife,
				rotation = Random.Range(0f, 360f),
				startColor = color,
				applyShapeToPosition = false,
			};
			flashes.Emit(emitParams, 1);
		}

		private void EmitImpactRing(Vector3 position, FeelMoment moment, Color color, float sizeScale = 1f)
		{
			if (moment.RingSize <= 0f)
				return;
			ParticleSystem.EmitParams emitParams = new()
			{
				position = position,
				velocity = Vector3.zero,
				startSize = moment.RingSize * sizeScale,
				startLifetime = moment.RingLife,
				rotation = Random.Range(0f, 360f),
				startColor = color,
				applyShapeToPosition = false,
			};
			impactRings.Emit(emitParams, 1);
		}

		private void EmitRing(ParticleSystem system, Vector3 position, FeelMoment moment, Color color, float sizeScale = 1f)
		{
			if (moment.RingSize <= 0f)
				return;
			ParticleSystem.EmitParams emitParams = new()
			{
				position = position + Vector3.up * 0.08f,
				velocity = Vector3.zero,
				startSize = moment.RingSize * sizeScale,
				startLifetime = moment.RingLife,
				startColor = color,
				applyShapeToPosition = false,
			};
			system.Emit(emitParams, 1);
		}
	}
}
