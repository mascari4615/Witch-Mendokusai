using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 효과음 표 두 개가 모든 사건을 덮고, 적힌 경로가 FMOD 프로젝트에 실제로 있는지
	public class SfxTableTest
	{
		[Test]
		public void CombatTableCoversEveryEventWithRealPath()
		{
			CombatSfxTable table = Resources.Load<CombatSfxTable>(nameof(CombatSfxTable));
			Assert.IsNotNull(table, nameof(CombatSfxTable));
			HashSet<string> paths = FmodProjectPaths.Load();
			foreach (CombatSfxEvent sfxEvent in Enum.GetValues(typeof(CombatSfxEvent)))
			{
				Assert.IsTrue(table.TryGetEntry(sfxEvent, out CombatSfxTable.Entry entry), sfxEvent.ToString());
				// 경로가 빈 칸은 소리 없음 (낚시처럼 아직 이벤트가 없는 사건)
				if (string.IsNullOrEmpty(entry.EventPath))
					continue;
				Assert.IsTrue(paths.Contains(entry.EventPath), sfxEvent + ": " + entry.EventPath);
			}
		}

		// 동시 발음 상한은 위치 재생에서만 셈. 위치 없이 켜 두면 상한이 조용히 안 먹음
		[Test]
		public void VoiceLimitOnlyOnPositionalEntries()
		{
			CombatSfxTable table = Resources.Load<CombatSfxTable>(nameof(CombatSfxTable));
			Assert.IsNotNull(table, nameof(CombatSfxTable));
			foreach (CombatSfxEvent sfxEvent in Enum.GetValues(typeof(CombatSfxEvent)))
			{
				Assert.IsTrue(table.TryGetEntry(sfxEvent, out CombatSfxTable.Entry entry), sfxEvent.ToString());
				if (entry.MaxVoices > 0)
					Assert.IsTrue(entry.PlayAtPosition, sfxEvent.ToString());
			}
		}

		[Test]
		public void UiTableCoversEveryEventWithRealPath()
		{
			UiSfxTable table = Resources.Load<UiSfxTable>(nameof(UiSfxTable));
			Assert.IsNotNull(table, nameof(UiSfxTable));
			HashSet<string> paths = FmodProjectPaths.Load();
			foreach (UiSfxEvent sfxEvent in Enum.GetValues(typeof(UiSfxEvent)))
			{
				Assert.IsTrue(table.TryGetEntry(sfxEvent, out UiSfxTable.Entry entry), sfxEvent.ToString());
				Assert.IsTrue(paths.Contains(entry.EventPath), sfxEvent + ": " + entry.EventPath);
			}
		}

		[Test]
		public void PolyphonyVolume_KeepsSingleVoiceAndAttenuatesOverlap()
		{
			Assert.AreEqual(1f, SfxVoiceGate.ComputePolyphonyVolume(1f, 0, 0.35f), 0.0001f);
			Assert.AreEqual(1f, SfxVoiceGate.ComputePolyphonyVolume(1f, 4, 0f), 0.0001f);
			float oneOverlap = SfxVoiceGate.ComputePolyphonyVolume(1f, 1, 0.35f);
			float fourOverlaps = SfxVoiceGate.ComputePolyphonyVolume(1f, 4, 0.35f);
			Assert.Less(oneOverlap, 1f);
			Assert.Less(fourOverlaps, oneOverlap);
			Assert.Greater(fourOverlaps, 0.5f);
		}

		[Test]
		public void RapidCombatPositionalEntries_HaveVoiceLimitsAndAttenuation()
		{
			CombatSfxTable table = Resources.Load<CombatSfxTable>(nameof(CombatSfxTable));
			Assert.IsNotNull(table, nameof(CombatSfxTable));
			Assert.Greater(table.PolyphonyAttenuation, 0f);
			CombatSfxEvent[] rapidEvents =
			{
				CombatSfxEvent.TelegraphCharge,
				CombatSfxEvent.TelegraphFire,
				CombatSfxEvent.MonsterPop,
				CombatSfxEvent.WeaponThrow,
				CombatSfxEvent.WeaponSwing,
				CombatSfxEvent.WeaponZap,
				CombatSfxEvent.WeaponSplash,
				CombatSfxEvent.WeaponHitLight,
				CombatSfxEvent.MonsterHit,
				CombatSfxEvent.MonsterDie,
				CombatSfxEvent.CriticalHit,
			};
			for (int i = 0; i < rapidEvents.Length; i++)
			{
				Assert.IsTrue(table.TryGetEntry(rapidEvents[i], out CombatSfxTable.Entry entry), rapidEvents[i].ToString());
				Assert.Greater(entry.MaxVoices, 0, rapidEvents[i].ToString());
			}
		}

		[Test]
		public void DamageAudioFeedback_BaseHitVolume_DucksOnCriticalOnly()
		{
			Assert.AreEqual(1f, DamageAudioFeedback.ComputeBaseHitVolume(DamageType.Normal, 0.65f), 0.0001f);
			Assert.AreEqual(0.65f, DamageAudioFeedback.ComputeBaseHitVolume(DamageType.Critical, 0.65f), 0.0001f);
			Assert.AreEqual(0f, DamageAudioFeedback.ComputeBaseHitVolume(DamageType.Critical, -0.5f), 0.0001f);
		}

		[Test]
		public void UiSfx_ComputePitch_AppliesBoundedJitter()
		{
			Assert.AreEqual(1f, UiSfx.ComputePitch(0f, 1f), 0.0001f);
			Assert.AreEqual(1.03f, UiSfx.ComputePitch(0.03f, 1f), 0.0001f);
			Assert.AreEqual(0.97f, UiSfx.ComputePitch(0.03f, -1f), 0.0001f);
			Assert.AreEqual(1.03f, UiSfx.ComputePitch(0.03f, 5f), 0.0001f);
		}
	}
}
