using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai.Tests
{
	public class DungeonLightAndResultGridTests
	{
		private const string WORLD_SCENE_PATH = "Assets/_WitchMendokusai/Scenes/World/World.unity";
		private const string LIGHT_PREFAB_GUID = "6953d165cf383e7419677887bd3617e8";
		private const string LIGHT_ROOT_FILE_ID = "6899038483242530734";

		private static readonly Vector2 CARD_AREA = new(890f, 352f);
		private static readonly Vector2 CELL = new(138f, 172f);
		private static readonly Vector2 SPACING = new(12f, 8f);

		[Test]
		public void WorldScene_KeepsSunActiveAndNamed()
		{
			string scene = File.ReadAllText(WORLD_SCENE_PATH);
			string lightRootOff = $"target: {{fileID: {LIGHT_ROOT_FILE_ID}, guid: {LIGHT_PREFAB_GUID}, type: 3}}\\s+propertyPath: m_IsActive\\s+value: 0";
			Assert.IsFalse(Regex.IsMatch(scene, lightRootOff), "Light 프리팹 부모가 꺼지면 던전 직접광이 0개가 된다");
			Assert.IsFalse(scene.Contains("m_Sun: {fileID: 0}"), "Sun Source가 비면 SkyDirector가 태양을 못 고른다");
		}

		[TestCase(-0.3f, 50f)]
		[TestCase(0f, 50f)]
		[TestCase(0.36f, 50f)]
		[TestCase(1f, 90f)]
		public void LightPitch_StaysAboveGround(float altitude, float expected)
		{
			Assert.AreEqual(expected, SkyDirector.ComputeLightPitch(altitude, 50f), 0.001f);
		}

		[TestCase("Assets/_WitchMendokusai/Domain/World/Stage/0000_Home/[Stage] [0] Home.prefab", true)]
		[TestCase("Assets/_WitchMendokusai/Domain/World/Stage/0005_StartTown/[Stage] [5] StartTown.prefab", true)]
		[TestCase("Assets/_WitchMendokusai/Domain/World/Stage/0004_Lab/[Stage] [4] Lab.prefab", false)]
		[TestCase("Assets/_WitchMendokusai/Domain/World/Stage/1000_TempCombat/Stage_TempCombat.prefab", false)]
		public void StageOwnDirectionalLight_DecidesSceneSun(string prefabPath, bool expected)
		{
			StageObject stage = AssetDatabase.LoadAssetAtPath<StageObject>(prefabPath);
			Assert.AreEqual(expected, SkyDirector.HasOwnDirectionalLight(stage));
		}

		[TestCase(0, 1f)]
		[TestCase(12, 1f)]
		public void GridFit_KeepsFullSizeWhenItFits(int count, float expected)
		{
			GridFit fit = GridFit.Compute(count, CARD_AREA, CELL, SPACING);
			Assert.AreEqual(6, fit.Columns);
			Assert.AreEqual(expected, fit.Scale, 0.001f);
		}

		[TestCase(13)]
		[TestCase(15)]
		[TestCase(18)]
		[TestCase(40)]
		[TestCase(120)]
		public void GridFit_NeverOverflowsArea(int count)
		{
			GridFit fit = GridFit.Compute(count, CARD_AREA, CELL, SPACING);
			int rows = Mathf.CeilToInt((float)count / fit.Columns);
			float width = (fit.Columns * CELL.x + (fit.Columns - 1) * SPACING.x) * fit.Scale;
			float height = (rows * CELL.y + (rows - 1) * SPACING.y) * fit.Scale;
			Assert.Less(fit.Scale, 1f);
			Assert.LessOrEqual(width, CARD_AREA.x + 0.01f);
			Assert.LessOrEqual(height, CARD_AREA.y + 0.01f);
		}

		[Test]
		public void RunEquipmentHud_AlwaysShowsSignatureBesideAcquiredSlots()
		{
			EquipmentData signature = ScriptableObject.CreateInstance<EquipmentData>();
			RunEquipmentHud hud = new();
			hud.RefreshEquipments(new[] { signature }, new[] { 1 }, 5);
			VisualElement slots = hud.SlotRow;
			Assert.AreEqual(5, slots.childCount);
			Assert.IsTrue(slots[0].ClassListContains(RunEquipmentHud.USS_SLOT_SIGNATURE));
			Assert.IsTrue(slots[0].ClassListContains(RunEquipmentHud.USS_SLOT_FILLED));
			Assert.IsFalse(slots[1].ClassListContains(RunEquipmentHud.USS_SLOT_FILLED));
			Object.DestroyImmediate(signature);
		}

		[Test]
		public void RunEquipmentHud_PopsOnlyEquipmentGainedDuringRun()
		{
			EquipmentData signature = ScriptableObject.CreateInstance<EquipmentData>();
			EquipmentData gained = ScriptableObject.CreateInstance<EquipmentData>();
			RunEquipmentHud hud = new();
			hud.RefreshEquipments(new[] { signature }, new[] { 1 }, 3);
			Assert.IsFalse(hud.SlotRow[0].ClassListContains(RunEquipmentHud.USS_SLOT_POP));

			hud.SetVisible(false);
			hud.RefreshEquipments(new[] { signature, gained }, new[] { 1, 1 }, 3);
			Assert.IsFalse(hud.SlotRow[1].ClassListContains(RunEquipmentHud.USS_SLOT_POP));
			hud.SetVisible(true);
			Assert.IsTrue(hud.SlotRow[1].ClassListContains(RunEquipmentHud.USS_SLOT_POP));
			Assert.IsFalse(hud.SlotRow[0].ClassListContains(RunEquipmentHud.USS_SLOT_POP));
			Object.DestroyImmediate(signature);
			Object.DestroyImmediate(gained);
		}

		[Test]
		public void BossHpBar_HitPunchScale_PeaksOnHitAndReturnsToOne()
		{
			Assert.AreEqual(1f, UIBossHpBar.ComputeHitPunchScale(0f, 0.045f), 0.0001f);
			Assert.AreEqual(1.045f, UIBossHpBar.ComputeHitPunchScale(1f, 0.045f), 0.0001f);
			Assert.AreEqual(1.045f, UIBossHpBar.ComputeHitPunchScale(2f, 0.045f), 0.0001f);
		}

		[Test]
		public void BossHpBar_VisualColor_BlendsHitFlashAndLowHpPulse()
		{
			Color baseColor = new(0.8f, 0.1f, 0.1f, 1f);
			Color lowColor = new(1f, 0.22f, 0.22f, 1f);
			Color flashColor = new(1f, 0.92f, 0.72f, 1f);

			Color normal = UIBossHpBar.ComputeBarVisualColor(baseColor, lowColor, flashColor, 0.7f, 0.25f, 7f, 0f, 0f);
			Assert.AreEqual(baseColor, normal);

			Color flashed = UIBossHpBar.ComputeBarVisualColor(baseColor, lowColor, flashColor, 0.7f, 0.25f, 7f, 1f, 0f);
			Assert.AreEqual(flashColor, flashed);

			float peakTime = Mathf.PI * 0.5f / 7f;
			Color lowPulsed = UIBossHpBar.ComputeBarVisualColor(baseColor, lowColor, flashColor, 0.15f, 0.25f, 7f, 0f, peakTime);
			Assert.Greater(lowPulsed.r, baseColor.r);
		}

		[Test]
		public void DungeonRuntime_NextEventPulse_ActivatesOnlyWhenSoonAndEnabled()
		{
			float peakTime = Mathf.PI * 0.5f / 6f;
			Assert.AreEqual(1f, UIDungeonRuntime.ComputeNextEventPulseScale(false, true, peakTime, 0.08f, 6f), 0.0001f);
			Assert.AreEqual(1f, UIDungeonRuntime.ComputeNextEventPulseScale(true, false, peakTime, 0.08f, 6f), 0.0001f);
			Assert.AreEqual(1.08f, UIDungeonRuntime.ComputeNextEventPulseScale(true, true, peakTime, 0.08f, 6f), 0.0001f);
		}

		[Test]
		public void RunEquipmentHud_PopsWhenEquipmentLevelsUp()
		{
			EquipmentData signature = ScriptableObject.CreateInstance<EquipmentData>();
			RunEquipmentHud hud = new();
			hud.RefreshEquipments(new[] { signature }, new[] { 1 }, 3);
			Assert.IsFalse(hud.SlotRow[0].ClassListContains(RunEquipmentHud.USS_SLOT_POP));

			hud.SetVisible(false);
			hud.RefreshEquipments(new[] { signature }, new[] { 2 }, 3);
			hud.SetVisible(true);
			Assert.IsTrue(hud.SlotRow[0].ClassListContains(RunEquipmentHud.USS_SLOT_POP));
			Object.DestroyImmediate(signature);
		}

		[Test]
		public void ChoiceCard_TargetLift_AppliesForKeyboardSelectAndMouseHover()
		{
			Assert.AreEqual(0f, UIChoiceCard.ComputeTargetLift(false, false, 18f), 0.0001f);
			Assert.AreEqual(18f, UIChoiceCard.ComputeTargetLift(true, false, 18f), 0.0001f);
			Assert.AreEqual(18f, UIChoiceCard.ComputeTargetLift(false, true, 18f), 0.0001f);
			Assert.AreEqual(18f, UIChoiceCard.ComputeTargetLift(true, true, 18f), 0.0001f);
		}

		[Test]
		public void EvolutionStrip_IsNearReady_HighlightsOneStepRemainingOnly()
		{
			Assert.IsTrue(UIEvolutionStrip.IsNearReady(4, 5, false, false, false));
			Assert.IsFalse(UIEvolutionStrip.IsNearReady(3, 5, false, false, false));
			Assert.IsFalse(UIEvolutionStrip.IsNearReady(5, 5, false, true, false));
			Assert.IsFalse(UIEvolutionStrip.IsNearReady(4, 5, true, false, false));
			Assert.IsFalse(UIEvolutionStrip.IsNearReady(4, 5, false, false, true));
			Assert.IsFalse(UIEvolutionStrip.IsNearReady(0, 1, false, false, false));
		}

		[Test]
		public void SceneLoading_DisplayProgress_RampsSmoothlyAndCapsAtOne()
		{
			Assert.AreEqual(0f, UISceneLoading.ComputeDisplayProgress(0.9f, 0f, 1f), 0.0001f);
			Assert.AreEqual(0.5f, UISceneLoading.ComputeDisplayProgress(0.9f, 0.5f, 1f), 0.0001f);
			Assert.AreEqual(0.5f, UISceneLoading.ComputeDisplayProgress(0.45f, 1f, 1f), 0.0001f);
			Assert.AreEqual(1f, UISceneLoading.ComputeDisplayProgress(0.9f, 1.5f, 1f), 0.0001f);
		}

		[Test]
		public void DamageTracker_SortsTopEquipmentAndComputesDpsAndShare()
		{
			DungeonDamageTracker.Reset();
			DungeonDamageTracker.RecordHit(101, 300, false);
			DungeonDamageTracker.RecordHit(101, 200, true);
			DungeonDamageTracker.RecordHit(202, 500, true);
			DungeonDamageTracker.RecordHit(303, 1000, false);

			Assert.AreEqual(2000, DungeonDamageTracker.TotalDamage);
			Assert.AreEqual(1000, DungeonDamageTracker.MaxSingleHit);
			EquipmentDamageSummary[] top = DungeonDamageTracker.BuildTopSummaries(10.0, 2);
			Assert.AreEqual(2, top.Length);
			Assert.AreEqual(303, top[0].EquipmentId);
			Assert.AreEqual(0.5f, top[0].ShareRatio, 0.001f);
			Assert.AreEqual(100f, top[0].Dps, 0.01f);

			DungeonRecord record = new() { TotalDamage = 2000, MaxSingleHit = 1000, EquipmentDamages = top };
			string report = UIDungeonResult.FormatDamageReport(record, id => id == 303 ? "검" : "도깨비불");
			Assert.IsTrue(report.Contains("검 50%"));
			Assert.IsTrue(report.Contains("1,000"));
			DungeonDamageTracker.Reset();
		}

		[Test]
		public void DungeonRecordRules_HasAnyNewRecord_DetectsImprovements()
		{
			DungeonBestRecords best = new() { LongestSurvivalSeconds = 300, FastestClearSeconds = 600, MostKills = 200, HighestLevel = 15, MostNyang = 500 };
			DungeonRecord worse = new() { PlayTime = System.TimeSpan.FromSeconds(200), KillCount = 100, Level = 10, Nyang = 300, IsCleared = false };
			Assert.IsFalse(DungeonRecordRules.HasAnyNewRecord(best, worse));

			DungeonRecord fasterClear = worse;
			fasterClear.IsCleared = true;
			fasterClear.PlayTime = System.TimeSpan.FromSeconds(540);
			Assert.IsTrue(DungeonRecordRules.HasAnyNewRecord(best, fasterClear));

			DungeonRecord moreKills = worse;
			moreKills.KillCount = 250;
			Assert.IsTrue(DungeonRecordRules.HasAnyNewRecord(best, moreKills));
		}
	}
}
