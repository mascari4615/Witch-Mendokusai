using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 생존 던전 연출 공백 셋: 처치 X 표시 그림, 정예 체력 바 채움, 처치 조각 산포
	public class SurvivalFeelGapsTest
	{
		private static readonly string[] DIED_X_PREFABS =
		{
			"Assets/_WitchMendokusai/Domain/Doll/_Common/Player.prefab",
			"Assets/_WitchMendokusai/Domain/Doll/_Common/ArenaDoll.prefab",
		};

		private static readonly string[] HP_BAR_PREFABS =
		{
			"Assets/_WitchMendokusai/Domain/Doll/_Common/HPBar.prefab",
			"Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/MonsterBase.prefab",
			"Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/WildBeast_Test.prefab",
		};

		[TestCaseSource(nameof(DIED_X_PREFABS))]
		public void DiedX_renderers_have_sprite(string prefabPath)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			Assert.IsNotNull(prefab, prefabPath);
			int checkedCount = 0;
			foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
			{
				if (child.name != "DiedX")
					continue;
				foreach (SpriteRenderer spriteRenderer in child.GetComponents<SpriteRenderer>())
				{
					Assert.IsNotNull(spriteRenderer.sprite, $"{prefabPath} {child.name}");
					checkedCount++;
				}
			}
			Assert.Greater(checkedCount, 0, prefabPath);
		}

		[TestCaseSource(nameof(HP_BAR_PREFABS))]
		public void Hp_bar_view_is_wired(string prefabPath)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			Assert.IsNotNull(prefab, prefabPath);
			HpBarView[] views = prefab.GetComponentsInChildren<HpBarView>(true);
			Assert.AreEqual(1, views.Length, prefabPath);
			SerializedObject serialized = new(views[0]);
			Assert.IsNotNull(serialized.FindProperty("fill").objectReferenceValue, prefabPath);
			SpriteRenderer fillRenderer = (SpriteRenderer)serialized.FindProperty("fillRenderer").objectReferenceValue;
			Assert.IsNotNull(fillRenderer, prefabPath);
			Assert.IsNotNull(fillRenderer.sprite, prefabPath);
		}

		[Test]
		public void Monster_hp_bar_field_points_at_view()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HP_BAR_PREFABS[1]);
			SerializedObject serialized = new(prefab.GetComponent<MonsterObject>());
			Transform hpBar = (Transform)serialized.FindProperty("hpBar").objectReferenceValue;
			Assert.IsNotNull(hpBar.GetComponent<HpBarView>());
		}

		[TestCase(1f, 0f)]
		[TestCase(0.5f, -0.25f)]
		[TestCase(0f, -0.5f)]
		[TestCase(-1f, -0.5f)]
		[TestCase(2f, 0f)]
		public void Fill_offset_keeps_left_edge(float ratio, float expected)
			=> Assert.AreEqual(expected, HpBarLayout.FillOffset(ratio, 1f), 0.0001f);

		[Test]
		public void Fill_left_edge_stays_fixed_for_any_ratio()
		{
			const float FULL_WIDTH = 0.384f;
			float fullLeft = -FULL_WIDTH * 0.5f;
			for (float ratio = 0f; ratio <= 1f; ratio += 0.05f)
			{
				float left = HpBarLayout.FillOffset(ratio, FULL_WIDTH) - FULL_WIDTH * ratio * 0.5f;
				Assert.AreEqual(fullLeft, left, 0.0001f);
			}
		}

		// 몬스터 바 판은 Y 180도라 right 가 월드 -x, 카메라 right 는 월드 +x (2026-11-07 Play 실측)
		[Test]
		public void Flipped_bar_anchors_screen_left()
		{
			Assert.AreEqual(-1f, HpBarLayout.ScreenLeftSign(Vector3.left, Vector3.right));
			Assert.AreEqual(1f, HpBarLayout.ScreenLeftSign(Vector3.right, Vector3.right));
			Assert.AreEqual(-1f, HpBarLayout.ScreenLeftSign(new Vector3(-0.99f, 0f, -0.13f), Vector3.right));
		}

		[Test]
		public void Nan_ratio_is_empty() => Assert.AreEqual(0f, HpBarLayout.Clamp(float.NaN));

		[Test]
		public void Elite_bar_is_wider_and_thicker()
		{
			SurvivalEventTable table = AssetDatabase.LoadAssetAtPath<SurvivalEventTable>("Assets/_WitchMendokusai/Domain/Dungeon/Survival/SET_SlimeForest10.asset");
			Assert.Greater(table.Elite.HpBarScale, 1f);
			Assert.Greater(table.Elite.HpBarThickness, 1f);
		}

		[TestCase(6)]
		[TestCase(40)]
		[TestCase(120)]
		public void Shards_fill_every_angle_sector(int count)
		{
			HashSet<int> sectors = new();
			for (int i = 0; i < count; i++)
			{
				Vector3 direction = ShardSpread.Direction(i, count, 0.37f, 0.5f, 0.2f);
				float turn = Mathf.Repeat(Mathf.Atan2(direction.z, direction.x) / (Mathf.PI * 2f) - 0.37f, 1f);
				sectors.Add(Mathf.Min(count - 1, Mathf.FloorToInt(turn * count)));
			}
			Assert.AreEqual(count, sectors.Count);
		}

		[Test]
		public void Critical_hit_moment_exceeds_normal_hit_impact()
		{
			SurvivalFeelConfig config = AssetDatabase.LoadAssetAtPath<SurvivalFeelConfig>("Assets/_WitchMendokusai/Domain/Dungeon/Survival/SurvivalFeelConfig.asset");
			Assert.IsNotNull(config);
			Assert.Greater(config.CriticalHit.Shake, config.Hit.Shake);
			Assert.Greater(config.CriticalHit.Shards, config.Hit.Shards);
			Assert.Greater(config.CriticalHit.FlashSize, config.Hit.FlashSize);
			Assert.Greater(config.CriticalHit.RingSize, config.Hit.RingSize);
		}

		[Test]
		public void Elite_and_boss_moments_have_camera_facing_flash()
		{
			SurvivalFeelConfig config = AssetDatabase.LoadAssetAtPath<SurvivalFeelConfig>("Assets/_WitchMendokusai/Domain/Dungeon/Survival/SurvivalFeelConfig.asset");
			Assert.IsNotNull(config);
			Assert.Greater(config.EliteKill.FlashSize, 0f);
			Assert.Greater(config.BossSpawn.FlashSize, 0f);
			Assert.Greater(config.BossKill.FlashSize, 0f);
		}

		[Test]
		public void Kill_chain_visual_scale_grows_with_step()
		{
			Assert.AreEqual(1f, SurvivalFeel.KillChainVisualScale(0, 0.12f), 0.0001f);
			Assert.AreEqual(1f, SurvivalFeel.KillChainVisualScale(-2, 0.12f), 0.0001f);
			Assert.AreEqual(1f, SurvivalFeel.KillChainVisualScale(3, 0f), 0.0001f);
			Assert.AreEqual(1.48f, SurvivalFeel.KillChainVisualScale(4, 0.12f), 0.0001f);
		}

		[Test]
		public void Ground_telegraph_urgency_ramps_only_past_threshold()
		{
			Assert.AreEqual(0f, GroundTelegraph.ComputeUrgencyFactor(0.5f, 0.78f), 0.0001f);
			Assert.AreEqual(0f, GroundTelegraph.ComputeUrgencyFactor(0.78f, 0.78f), 0.0001f);
			Assert.AreEqual(0.5f, GroundTelegraph.ComputeUrgencyFactor(0.89f, 0.78f), 0.0001f);
			Assert.AreEqual(1f, GroundTelegraph.ComputeUrgencyFactor(1f, 0.78f), 0.0001f);
			Assert.AreEqual(0f, GroundTelegraph.ComputeUrgencyFactor(0.95f, 1f), 0.0001f);
		}

		[Test]
		public void Offscreen_boss_pulse_activates_when_approaching()
		{
			Assert.AreEqual(1f, SurvivalOffscreenMarkers.ComputeBossPulseScale(0.2f, 1f, 0.35f, 0.14f, 6f), 0.0001f);
			float peakTime = Mathf.PI * 0.5f / 6f;
			float nearPeak = SurvivalOffscreenMarkers.ComputeBossPulseScale(1f, peakTime, 0.35f, 0.14f, 6f);
			Assert.AreEqual(1.14f, nearPeak, 0.0001f);
		}

		[Test]
		public void Offscreen_boss_pulse_config_values_are_positive()
		{
			SurvivalFeelConfig config = AssetDatabase.LoadAssetAtPath<SurvivalFeelConfig>("Assets/_WitchMendokusai/Domain/Dungeon/Survival/SurvivalFeelConfig.asset");
			Assert.IsNotNull(config);
			Assert.Greater(config.OffscreenBossPulseAmplitude, 0f);
			Assert.Greater(config.OffscreenBossPulseSpeed, 0f);
			Assert.Less(config.OffscreenBossPulseNearThreshold, 1f);
		}

		[Test]
		public void Damage_text_skin_distinguishes_critical_and_heal()
		{
			WitchMendokusai.Presentation.DamageTextSkin skin = AssetDatabase.LoadAssetAtPath<WitchMendokusai.Presentation.DamageTextSkin>("Assets/_WitchMendokusai/Presentation/Skins/DTS_0_Classic.asset");
			Assert.IsNotNull(skin);
			Assert.Greater(skin.CriticalScale, 1f);
			Assert.Greater(skin.CriticalImpactScale, skin.ImpactScale);
			Assert.AreNotEqual(skin.NormalColor, skin.HealColor);
		}

		[Test]
		public void Floating_text_pop_scale_and_rise_ease_out()
		{
			Assert.AreEqual(0f, FloatingTextView.ComputeRiseProgress(0f), 0.0001f);
			Assert.Greater(FloatingTextView.ComputeRiseProgress(0.5f), 0.5f);
			Assert.AreEqual(1f, FloatingTextView.ComputeRiseProgress(1f), 0.0001f);

			float critStart = FloatingTextView.ComputePopScale(true, 0f, 1.24f, 1.52f);
			float normalStart = FloatingTextView.ComputePopScale(false, 0f, 1.24f, 1.52f);
			Assert.Greater(critStart, normalStart);
			Assert.AreEqual(1f, FloatingTextView.ComputePopScale(true, 0.5f, 1.24f, 1.52f), 0.0001f);
		}

		[Test]
		public void Minimap_boss_dot_pulses_around_base_size()
		{
			Assert.AreEqual(9f, SurvivalMinimap.ComputeBossDotSize(9f, 1f, 0f, 5f), 0.0001f);
			float peakTime = Mathf.PI * 0.5f / 5f;
			Assert.AreEqual(9f * 1.22f, SurvivalMinimap.ComputeBossDotSize(9f, peakTime, 0.22f, 5f), 0.0001f);
			SurvivalFeelConfig config = AssetDatabase.LoadAssetAtPath<SurvivalFeelConfig>("Assets/_WitchMendokusai/Domain/Dungeon/Survival/SurvivalFeelConfig.asset");
			Assert.IsNotNull(config);
			Assert.Greater(config.MinimapBossPulseAmplitude, 0f);
			Assert.Greater(config.MinimapBossPulseSpeed, 0f);
		}

		[Test]
		public void Low_health_vignette_intensifies_as_hp_drops()
		{
			Assert.AreEqual(0f, SurvivalLowHealthVignette.ComputeLowHealthTarget(0.5f, 0.3f, 0.35f, 0.35f, 1.1f, 0f), 0.0001f);
			float mild = SurvivalLowHealthVignette.ComputeLowHealthTarget(0.25f, 0.3f, 0.35f, 0f, 1.1f, 0f);
			float critical = SurvivalLowHealthVignette.ComputeLowHealthTarget(0.05f, 0.3f, 0.35f, 0f, 1.1f, 0f);
			Assert.Greater(mild, 0.35f);
			Assert.Greater(critical, mild);
		}

		[Test]
		public void Monster_body_fx_safe_inverse_scale_guards_zero_parent()
		{
			Vector3 safe = MonsterBodyFx.ComputeSafeInverseScale(Vector3.zero, 2f);
			Assert.AreEqual(Vector3.zero, safe);
			Vector3 normal = MonsterBodyFx.ComputeSafeInverseScale(new Vector3(2f, 4f, -2f), 2f);
			Assert.AreEqual(1f, normal.x, 0.0001f);
			Assert.AreEqual(0.5f, normal.y, 0.0001f);
			Assert.AreEqual(-1f, normal.z, 0.0001f);
		}

		[Test]
		public void Enrage_affix_and_boss_parts_math_are_bounded()
		{
			Assert.AreEqual(0, EnrageAffix.ComputeEnragedSpeed(0, 1.6f));
			Assert.AreEqual(16, EnrageAffix.ComputeEnragedSpeed(10, 1.6f));
			Assert.AreEqual(10, EnrageAffix.ComputeEnragedSpeed(10, 0.5f));
			Assert.AreEqual(0, BossParts.SharedDamage(100, 0f));
			Assert.AreEqual(1, BossParts.SharedDamage(1, 0.1f));
			Assert.AreEqual(25, BossParts.SharedDamage(100, 0.25f));
		}

		[Test]
		public void Fishing_rig_resolve_aim_handles_zero_distance()
		{
			Vector3 forward = VillageFishingRig.ResolveAim(Vector3.zero, Vector3.zero, Vector3.right);
			Assert.AreEqual(Vector3.right, forward);
			Vector3 worldFallback = VillageFishingRig.ResolveAim(Vector3.zero, Vector3.zero, Vector3.up);
			Assert.AreEqual(Vector3.forward, worldFallback);
			Vector3 normal = VillageFishingRig.ResolveAim(Vector3.zero, new Vector3(0f, 5f, 3f), Vector3.right);
			Assert.AreEqual(Vector3.forward, normal);
		}

		[Test]
		public void Unit_status_max_stack_reached_triggers_once_at_cap()
		{
			Assert.IsFalse(UnitStatus.IsMaxStackReached(0, 1, 1));
			Assert.IsFalse(UnitStatus.IsMaxStackReached(1, 2, 5));
			Assert.IsTrue(UnitStatus.IsMaxStackReached(4, 5, 5));
			Assert.IsFalse(UnitStatus.IsMaxStackReached(5, 5, 5));
		}

		[Test]
		public void Kill_fever_state_activates_expires_and_respects_cooldown()
		{
			KillFeverState fever = new();
			Assert.IsFalse(fever.RegisterKill(0f, 3, 2f, 5f));
			Assert.IsFalse(fever.RegisterKill(0.5f, 3, 2f, 5f));
			Assert.IsTrue(fever.RegisterKill(1.0f, 3, 2f, 5f));
			Assert.IsTrue(fever.IsActive);
			Assert.AreEqual(1, fever.ActivationCount);

			Assert.IsFalse(fever.Tick(3f, 4f));
			Assert.IsTrue(fever.IsActive);
			Assert.IsTrue(fever.Tick(2.5f, 4f));
			Assert.IsFalse(fever.IsActive);
			Assert.Greater(fever.CooldownRemaining, 0f);

			Assert.IsFalse(fever.RegisterKill(7f, 1, 2f, 5f));
			fever.Tick(4.1f, 4f);
			Assert.IsTrue(fever.RegisterKill(12f, 1, 2f, 5f));
		}

		[Test]
		public void Kill_fever_config_asset_has_valid_tuning()
		{
			SurvivalFeelConfig config = AssetDatabase.LoadAssetAtPath<SurvivalFeelConfig>("Assets/_WitchMendokusai/Domain/Dungeon/Survival/SurvivalFeelConfig.asset");
			Assert.IsNotNull(config);
			Assert.Greater(config.FeverKillThreshold, 0);
			Assert.Greater(config.FeverDurationSeconds, 0f);
			Assert.Greater(config.FeverAttackSpeedBonus, 0);
			Assert.Greater(config.FeverCritChanceBonus, 0);
		}

		[Test]
		public void Just_dash_window_and_elite_finisher_rules_work()
		{
			Assert.IsTrue(PlayerObject.IsInJustDashWindow(1.1f, 1.18f));
			Assert.IsFalse(PlayerObject.IsInJustDashWindow(1.2f, 1.18f));

			Assert.IsTrue(Dash.CanExecuteElite(true, false, 15, 100, 0.15f));
			Assert.IsFalse(Dash.CanExecuteElite(true, false, 16, 100, 0.15f));
			Assert.IsFalse(Dash.CanExecuteElite(true, true, 10, 100, 0.15f));
			Assert.IsFalse(Dash.CanExecuteElite(false, false, 10, 100, 0.15f));
			Assert.IsFalse(Dash.CanExecuteElite(true, false, 0, 100, 0.15f));
		}

		[Test]
		public void Shard_direction_is_unit_and_mostly_horizontal()
		{
			for (int i = 0; i < 12; i++)
			{
				Vector3 direction = ShardSpread.Direction(i, 12, 0f, 1f, 0.35f);
				Assert.AreEqual(1f, direction.magnitude, 0.0001f);
				Vector2 horizontal = new(direction.x, direction.z);
				Assert.Greater(horizontal.magnitude, 0.9f);
			}
		}

		[Test]
		public void Shard_speed_is_not_clamped_near_zero()
		{
			SurvivalFeelConfig config = AssetDatabase.LoadAssetAtPath<SurvivalFeelConfig>("Assets/_WitchMendokusai/Domain/Dungeon/Survival/SurvivalFeelConfig.asset");
			Assert.Greater(config.ShardDrag, 0f);
			FeelMoment kill = config.Kill;
			float meanSpeed = kill.ShardSpeed * 0.75f;
			float travel = meanSpeed / config.ShardDrag * (1f - Mathf.Exp(-config.ShardDrag * kill.ShardLife));
			Assert.Greater(travel, 0.6f, "처치 조각 평균 이동 거리");
		}
	}
}
