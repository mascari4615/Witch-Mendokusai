using System;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class RuntimeWiringIntegrationTests
	{
		private const string TEST_PREFS_KEY = "WM_TEST_LOADOUT_PRESETS_TEMP";
		private const string TEST_ACH_KEY = "WM_TEST_ACHIEVEMENTS_TEMP";
		private const string TEST_POPUP_KEY = "WM_TEST_POPUP_MODE_TEMP";
		private const string TEST_DPS_KEY = "WM_TEST_LIVE_DPS_TEMP";

		[TearDown]
		public void TearDown()
		{
			PlayerPrefs.DeleteKey(TEST_PREFS_KEY);
			PlayerPrefs.DeleteKey(TEST_ACH_KEY);
			PlayerPrefs.DeleteKey(TEST_POPUP_KEY);
			PlayerPrefs.DeleteKey(TEST_DPS_KEY);
		}

		[Test]
		public void RunLoadoutPresetStorage_PersistsAndRestoresViaPlayerPrefs()
		{
			RunLoadoutPresetBook book = new();
			book.SaveSlot(1, new LoadoutPresetSlot("보스 공략", 1, 2, new[] { 101, 202 }, new[] { 7 }));

			RunLoadoutPresetStorage.SaveBook(book, TEST_PREFS_KEY);
			RunLoadoutPresetBook loaded = RunLoadoutPresetStorage.LoadBook(TEST_PREFS_KEY);

			Assert.IsTrue(loaded.TryLoadSlot(1, out LoadoutPresetSlot slot));
			Assert.AreEqual("보스 공략", slot.Name);
			Assert.AreEqual(1, slot.DollId);
			Assert.AreEqual(2, slot.ThreatLevel);
			CollectionAssert.AreEqual(new[] { 101, 202 }, slot.EquipmentIds);
			CollectionAssert.AreEqual(new[] { 7 }, slot.ConstraintIds);
		}

		[Test]
		public void DungeonContext_ExposesOvertimeScalingAfterInitialTime()
		{
			DungeonStat stat = new();
			DungeonContext ctx = new(TimeSpan.FromSeconds(1), new System.Collections.Generic.List<DungeonConstraint>(), stat, 60d);

			Assert.IsFalse(ctx.IsOvertime);
			Assert.AreEqual(1f, ctx.OvertimeScaling.HealthMultiplier, 0.0001f);

			for (int i = 0; i < 620; i++)
				ctx.UpdateTime();

			Assert.IsTrue(ctx.IsOvertime);
			Assert.Greater(ctx.OvertimeSeconds, 60d);
			Assert.Greater(ctx.OvertimeScaling.HealthMultiplier, 1.2f);
			Assert.Greater(ctx.OvertimeScaling.SpawnRateMultiplier, 1.1f);
			Assert.Greater(ctx.OvertimeScaling.RewardNyangMultiplier, 1.15f);
		}

		[Test]
		public void SteamAchievementStorage_UnlocksOnceAndPersists()
		{
			System.Collections.Generic.List<SteamAchievementId> first = SteamAchievementStorage.UnlockBatch(
				new[] { SteamAchievementId.FirstClear, SteamAchievementId.OvertimeFiveMin },
				TEST_ACH_KEY);
			Assert.AreEqual(2, first.Count);

			System.Collections.Generic.List<SteamAchievementId> second = SteamAchievementStorage.UnlockBatch(
				new[] { SteamAchievementId.FirstClear, SteamAchievementId.HighSingleHit },
				TEST_ACH_KEY);
			Assert.AreEqual(1, second.Count);
			Assert.AreEqual(SteamAchievementId.HighSingleHit, second[0]);
			Assert.AreEqual(3, SteamAchievementStorage.LoadUnlocked(TEST_ACH_KEY).Count);
			Assert.IsFalse(string.IsNullOrEmpty(SteamAchievementRules.TitleOf(SteamAchievementId.FirstClear)));

			System.Collections.Generic.List<DungeonHistoryEntry> history = new()
			{
				new DungeonHistoryEntry("숲", true, 310, 200, 88000, 4200),
			};
			StringAssert.Contains("88,000", UIDungeonResult.FormatHistorySummary(history));
		}

		[Test]
		public void CombatPopupTextSettings_FiltersByModeAndPersists()
		{
			Assert.AreEqual(CombatPopupMode.KeyOnly, CombatPopupTextSettings.Current(TEST_POPUP_KEY));
			Assert.IsTrue(CombatPopupTextSettings.ShouldShow(CombatPopupImportance.Key, TEST_POPUP_KEY));
			Assert.IsFalse(CombatPopupTextSettings.ShouldShow(CombatPopupImportance.Detail, TEST_POPUP_KEY));

			CombatPopupTextSettings.Set(CombatPopupMode.All, TEST_POPUP_KEY);
			Assert.IsTrue(CombatPopupTextSettings.ShouldShow(CombatPopupImportance.Detail, TEST_POPUP_KEY));

			CombatPopupTextSettings.Set(CombatPopupMode.Off, TEST_POPUP_KEY);
			Assert.IsFalse(CombatPopupTextSettings.ShouldShow(CombatPopupImportance.Key, TEST_POPUP_KEY));
		}

		[Test]
		public void LiveDpsMeterSettings_DefaultsOffAndPersistsToggle()
		{
			Assert.IsFalse(LiveDpsMeterSettings.IsEnabled(TEST_DPS_KEY));
			LiveDpsMeterSettings.SetEnabled(true, TEST_DPS_KEY);
			Assert.IsTrue(LiveDpsMeterSettings.IsEnabled(TEST_DPS_KEY));
			LiveDpsMeterSettings.SetEnabled(false, TEST_DPS_KEY);
			Assert.IsFalse(LiveDpsMeterSettings.IsEnabled(TEST_DPS_KEY));
		}

		[Test]
		public void SurvivalExpansionConfig_LoadsFromResourcesWithValidDefaults()
		{
			SurvivalExpansionConfig cfg = Resources.Load<SurvivalExpansionConfig>(nameof(SurvivalExpansionConfig));
			Assert.IsNotNull(cfg);
			Assert.Greater(cfg.OverdriveHitsRequired, 0);
			Assert.Greater(cfg.OverdriveDamageMultiplier, 1f);
			Assert.Greater(cfg.OvertimeMaxSpawnRate, 1f);
			Assert.Greater(cfg.ChallengeBellDurationSeconds, 0f);
		}

		[Test]
		public void CombatCooldownsAndCompactDamageFormatWork()
		{
			ElementalReactionRules.ResetCooldowns();
			Assert.IsTrue(ElementalReactionRules.TryConsumeCooldown(42, 10f));
			Assert.IsFalse(ElementalReactionRules.TryConsumeCooldown(42, 11f));
			Assert.IsTrue(ElementalReactionRules.TryConsumeCooldown(42, 11.6f));

			EnemyWeaknessRules.ResetCooldowns();
			Assert.IsTrue(EnemyWeaknessRules.TryConsumeCooldown(99, 5f));
			Assert.IsFalse(EnemyWeaknessRules.TryConsumeCooldown(99, 5.5f));
			Assert.IsTrue(EnemyWeaknessRules.TryConsumeCooldown(99, 6.1f));

			Assert.AreEqual("1.2M", UIDungeonResult.FormatCompactDamage(1200000L));
			Assert.AreEqual("88,000", UIDungeonResult.FormatCompactDamage(88000L));
		}

		[Test]
		public void FeelIntensityAndRelicStatDeltaWork()
		{
			const string testFeelKey = "WM_TEST_FEEL_INTENSITY_KEY";
			PlayerPrefs.DeleteKey(testFeelKey);
			Assert.AreEqual(1f, FeelIntensitySettings.Scale(testFeelKey), 0.001f);
			FeelIntensitySettings.SetStepIndex(0, testFeelKey);
			Assert.AreEqual(0f, FeelIntensitySettings.Scale(testFeelKey), 0.001f);
			FeelIntensitySettings.SetStepIndex(2, testFeelKey);
			Assert.AreEqual(0.5f, FeelIntensitySettings.Scale(testFeelKey), 0.001f);
			PlayerPrefs.DeleteKey(testFeelKey);

			RunRelicSpec spec = RunRelicInventory.SpecOf(RunRelicId.ThunderDash);
			string delta = UIBossRelicChoice.FormatStatDelta(spec);
			Assert.IsFalse(string.IsNullOrEmpty(delta));
		}

		[Test]
		public void TooltipDialogueAndFlashWaitCacheWork()
		{
			Assert.AreEqual(string.Empty, ItemTooltipBuilder.FormatDetailSummary(null));

			Assert.AreEqual(0f, DialogueReadingTime.For("hello", float.NaN, 1f, 5f), 0.001f);
			Assert.AreEqual(0f, DialogueReadingTime.For("hello", -2f, 1f, 5f), 0.001f);
			Assert.AreEqual(1.5f, DialogueReadingTime.For("hi", 10f, 1.5f, 5f), 0.001f);
			Assert.AreEqual(5f, DialogueReadingTime.For(new string('a', 200), 10f, 1.5f, 5f), 0.001f);

			DialogueTranscript transcript = new(2);
			transcript.RecordChoice("A");
			transcript.RecordChoice("B");
			transcript.RecordChoice("C");
			Assert.AreEqual(2, transcript.Count);
			Assert.AreEqual("C", transcript.Last.Text);

			WaitForSeconds w1 = DamageFlashFeedback.SharedWait(0.1f);
			WaitForSeconds w2 = DamageFlashFeedback.SharedWait(0.1f);
			Assert.AreSame(w1, w2);
		}

		[Test]
		public void WaitCacheFloatingTextColorAndTimeManagerPruneWork()
		{
			WaitCache.ClearForTest();
			WaitForSeconds a = WaitCache.Get(0.25f);
			WaitForSeconds b = WaitCache.Get(0.25f);
			Assert.AreSame(a, b);
			Assert.IsNotNull(WaitCache.Get(float.NaN));
			Assert.IsNotNull(WaitCache.Get(-1f));

			Color upColor = UIFloatingText.ResolveTextColor(TextType.Normal, "ATK Up");
			Color downColor = UIFloatingText.ResolveTextColor(TextType.Normal, "DEF Down");
			Assert.AreNotEqual(upColor, downColor);
			Assert.AreEqual(Color.yellow, UIFloatingText.ResolveTextColor(TextType.Warning, "warn"));

			GameObject host = new("TestTimeManagerHost");
			GameObject pauser = new("TestPauser");
			try
			{
				TimeManager tm = host.AddComponent<TimeManager>();
				tm.Pause(pauser);
				Assert.IsTrue(tm.IsPaused);
				UnityEngine.Object.DestroyImmediate(pauser);
				Assert.AreEqual(1, tm.PruneDestroyedPausers());
				Assert.IsFalse(tm.IsPaused);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(host);
				Time.timeScale = 1f;
			}
		}

		[Test]
		public void WaitCacheRealtimeAndDeckMiniCardsWork()
		{
			WaitCache.ClearForTest();
			WaitForSecondsRealtime r1 = WaitCache.GetRealtime(0.5f);
			WaitForSecondsRealtime r2 = WaitCache.GetRealtime(0.5f);
			Assert.AreSame(r1, r2);
			Assert.IsNotNull(WaitCache.GetRealtime(float.NaN));
			Assert.IsNotNull(WaitCache.GetRealtime(-2f));

			System.Collections.Generic.List<CardData> emptyPicked = DeckMiniCards.Pick(null, null, null, 5);
			Assert.AreEqual(0, emptyPicked.Count);

			SkillTree tree = new(1001);
			Assert.AreEqual(0, tree.InlineCards.Count);
		}

		[Test]
		public void RunLoadoutAndNpcUtilNullSafetyWork()
		{
			Assert.AreEqual(0, RunLoadout.PickCount(null, null, null));
			Assert.AreEqual(0, NPCUtil.GetDungeons(null).Count);
			Assert.AreEqual(0, NPCUtil.GetMinigameEntries(null).Count);
		}

		[Test]
		public void SkillTreeLayoutAndDialogueSummaryWork()
		{
			SkillTree emptyTree = new(2001);
			System.Collections.Generic.Dictionary<string, SkillTreeCell> cells = SkillTreeLayout.Compute(emptyTree, 3);
			Assert.AreEqual(0, SkillTreeLayout.RowCount(cells));

			DialogueGraphValidationResult result = new();
			Assert.AreEqual("정상", result.FormatSummary());
			result.Add(new DialogueGraphIssue(DialogueGraphIssueKind.NoStartNode, WitchMendokusai.NodeGraph.NodeGraphIssueSeverity.Error, "no start"));
			result.Add(new DialogueGraphIssue(DialogueGraphIssueKind.UnreachableNode, WitchMendokusai.NodeGraph.NodeGraphIssueSeverity.Warning, "unreachable"));
			Assert.AreEqual("오류 1건, 경고 1건", result.FormatSummary());
		}

		[Test]
		public void BossHpTrailPhaseLabelAndTelegraphUrgencyCueWork()
		{
			Assert.AreEqual(0.8f, UIBossHpBar.ComputeDamageTrailFill(0.8f, 0.5f, 0.1f, 1f, 0.1f), 0.001f);
			Assert.AreEqual(0.7f, UIBossHpBar.ComputeDamageTrailFill(0.8f, 0.5f, 0f, 1f, 0.1f), 0.001f);
			Assert.AreEqual(0.5f, UIBossHpBar.ComputeDamageTrailFill(0.55f, 0.5f, 0f, 1f, 0.2f), 0.001f);
			Assert.AreEqual(0.9f, UIBossHpBar.ComputeDamageTrailFill(0.6f, 0.9f, 0.2f, 1f, 0.1f), 0.001f);

			Assert.AreEqual("슬라임 킹", UIBossHpBar.FormatBossNameWithPhase("슬라임 킹", 1));
			Assert.AreEqual("슬라임 킹  [PHASE 2]", UIBossHpBar.FormatBossNameWithPhase("슬라임 킹", 2));
			Assert.AreEqual("[PHASE 3]", UIBossHpBar.FormatBossNameWithPhase(string.Empty, 3));

			Assert.IsTrue(GroundTelegraph.ShouldTriggerUrgencyCue(0.72f, 0.8f, 0.78f, 0.9f));
			Assert.IsFalse(GroundTelegraph.ShouldTriggerUrgencyCue(0.8f, 0.9f, 0.78f, 0.9f));
			Assert.IsFalse(GroundTelegraph.ShouldTriggerUrgencyCue(0.72f, 0.8f, 0.78f, 0.3f));
			Assert.IsFalse(GroundTelegraph.ShouldTriggerUrgencyCue(0.72f, 1f, 1f, 0.9f));
		}

		[Test]
		public void CriticalTextSingleLineAndBulletPowerScalingWork()
		{
			Assert.AreEqual("250", FloatingTextView.FormatCriticalText(string.Empty, "250"));
			Assert.AreEqual("250", FloatingTextView.FormatCriticalText("\n", "250"));
			Assert.IsFalse(FloatingTextView.FormatCriticalText("CRIT\n", "250").Contains("\n"));
			Assert.Less(FloatingTextView.ComputeIconOffsetX(60f, 30f, 28f, 0.14f), -40f);
			Assert.Greater(FloatingTextView.ComputeCritIconOffsetX(60f, 32f, 44f, 0.04f), 40f);

			float baseScale = BulletGlow.ComputeBulletPowerScale(1f, 1);
			float midScale = BulletGlow.ComputeBulletPowerScale(1.25f, 8);
			float highScale = BulletGlow.ComputeBulletPowerScale(2.5f, 20);
			Assert.AreEqual(1f, baseScale, 0.001f);
			Assert.Greater(midScale, baseScale);
			Assert.Greater(highScale, midScale);
			Assert.LessOrEqual(highScale, 2f);

			Assert.AreEqual("NEW", DeckChoiceTooltipData.FormatUpgradeBadge(true, 0));
			Assert.AreEqual("강화 5회", DeckChoiceTooltipData.FormatUpgradeBadge(false, 5));
			WitchMendokusai.Presentation.TooltipView tipRoot = new();
			DeckChoiceTooltipData tipData = new(null, "반짇고리", "앞쪽을 가위로 싹둑 벤다.", false, 3, new[]
			{
				new DeckChoiceTooltipData.UpgradeEntry(null, "강화 A", 2),
				new DeckChoiceTooltipData.UpgradeEntry(null, "강화 B", 1)
			});
			new DeckChoiceTooltipBuilder().Build(tipRoot, tipData, WitchMendokusai.Presentation.TooltipMode.Detailed);
			Assert.GreaterOrEqual(tipRoot.childCount, 3);

			Rect graphRect = new(-300f, -200f, 600f, 400f);
			float fitZoom = GraphPanZoomCanvas.ComputeFitZoom(graphRect, new Vector2(50f, 50f), new Vector2(1200f, 800f), 0f, 0f, 0.9f, 0.4f, 2f);
			Assert.Greater(fitZoom, 0.4f);
			Assert.LessOrEqual(fitZoom, 2f);
			Vector2 zoomedCenter = GraphPanZoomCanvas.ComputeCursorZoomCenter(Vector2.zero, new Vector2(700f, 400f), new Vector2(600f, 400f), 1f, 2f);
			Assert.AreEqual(50f, zoomedCenter.x, 0.01f);
			Vector2 followShift = GraphPanZoomCanvas.ComputeFollowShift(new Vector2(500f, 0f), Vector2.zero, new Vector2(800f, 600f), 1f, 0.1f);
			Assert.Greater(followShift.x, 0f);

			DollMastery mastery = new(new[] { 1, 1 });
			mastery.AddShard(0, 1);
			mastery.AddShard(1, 1);
			DollMasteryRun.SetActiveForTest(mastery);
			try
			{
				Assert.IsTrue(DollMasteryRun.IsTrackEligible(0));
				Assert.IsTrue(DollMasteryRun.IsTrackEligible(1));
				Assert.IsTrue(DollMasteryRun.TryConfirm(1));
				Assert.IsFalse(DollMasteryRun.IsTrackEligible(0));
				Assert.IsTrue(DollMasteryRun.IsTrackEligible(1));
				Assert.IsFalse(DollMasteryRun.TryConfirm(0));
				Assert.IsFalse(DollMasteryRun.TryConfirm(1));
			}
			finally
			{
				DollMasteryRun.SetActiveForTest(null);
			}

			Assert.AreEqual(UIInputDeviceMode.Keyboard, InputManager.ResolveNextUIInputMode(UIInputDeviceMode.Mouse, true, false, false));
			Assert.AreEqual(UIInputDeviceMode.Mouse, InputManager.ResolveNextUIInputMode(UIInputDeviceMode.Keyboard, false, false, true));
			Assert.AreEqual(UIInputDeviceMode.Gamepad, InputManager.ResolveNextUIInputMode(UIInputDeviceMode.Keyboard, true, true, true));
			Assert.AreEqual(UIInputDeviceMode.Keyboard, InputManager.ResolveNextUIInputMode(UIInputDeviceMode.Keyboard, false, false, false));
		}
	}
}
