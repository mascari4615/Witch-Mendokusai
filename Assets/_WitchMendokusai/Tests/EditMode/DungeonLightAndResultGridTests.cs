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
			DungeonDamageTracker.Reset();
		}

		[Test]
		public void DungeonRecordRules_FindNewRecords_NamesOnlyImprovedValues()
		{
			DungeonBestRecords best = new() { LongestSurvivalSeconds = 300, FastestClearSeconds = 600, MostKills = 200, HighestLevel = 15, MostNyang = 500 };
			DungeonRecord worse = new() { PlayTime = System.TimeSpan.FromSeconds(200), KillCount = 100, Level = 10, Nyang = 300, IsCleared = false };
			Assert.AreEqual(DungeonNewRecords.None, DungeonRecordRules.FindNewRecords(best, worse));

			DungeonRecord fasterClear = worse;
			fasterClear.IsCleared = true;
			Assert.AreEqual(DungeonNewRecords.PlayTime, DungeonRecordRules.FindNewRecords(best, fasterClear));

			DungeonRecord longerDefeat = worse;
			longerDefeat.PlayTime = System.TimeSpan.FromSeconds(301);
			Assert.AreEqual(DungeonNewRecords.PlayTime, DungeonRecordRules.FindNewRecords(best, longerDefeat));

			DungeonRecord others = worse;
			others.KillCount = 250;
			others.Level = 16;
			others.Nyang = 501;
			Assert.AreEqual(DungeonNewRecords.Kills | DungeonNewRecords.Level | DungeonNewRecords.Nyang, DungeonRecordRules.FindNewRecords(best, others));
		}
	}
}
