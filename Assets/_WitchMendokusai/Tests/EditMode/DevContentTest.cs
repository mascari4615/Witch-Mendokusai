using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using WitchMendokusai.EditorTools;

namespace WitchMendokusai.Tests
{
	// 실제 PlayerPrefs 와 명령줄은 건드리지 않음. 판정 규칙 (Resolve, ResolveFeature, HasFlag, ParseFeatures) 과 시험용 override 만 봄
	public class DevContentTest
	{
		private bool savedMasterChoice;
		private bool[] savedFeatureChoices;

		// 저장값을 바꾸는 시험이 있어 사용자의 실제 저장값을 기억했다가 되돌림
		[SetUp]
		public void RememberStoredChoices()
		{
			savedMasterChoice = DevContent.StoredChoice;
			savedFeatureChoices = new bool[DevContent.AllFeatures.Count];
			for (int index = 0; index < savedFeatureChoices.Length; index++)
				savedFeatureChoices[index] = DevContent.GetStoredFeature(DevContent.AllFeatures[index]);
		}

		[TearDown]
		public void ResetOverride()
		{
			DevContent.OverrideForTest(null, null);
			for (int index = 0; index < savedFeatureChoices.Length; index++)
				DevContent.SetStoredFeature(DevContent.AllFeatures[index], savedFeatureChoices[index]);
			DevContent.StoredChoice = savedMasterChoice;
		}

		// 설정에서 바꾸면 다시 실행하지 않아도 바로 적용되고, 판정이 달라질 때만 Changed 가 한 번 울림
		[Test]
		public void StoredChoicesApplyImmediatelyAndRaiseChangedOnlyWhenTheResultChanges()
		{
			if (DevContent.IsForcedByFlag || DevContent.IsFeatureForcedByFlag(DevFeature.HotbarKeys))
				Assert.Ignore("실행 옵션으로 켜진 실행은 저장값으로 못 바꿈");
			DevContent.OverrideForTest(null, null);
			DevContent.ClearStoredFeatures();
			DevContent.StoredChoice = false;
			int raised = 0;
			Action onChanged = () => raised++;
			DevContent.Changed += onChanged;
			try
			{
				DevContent.SetStoredFeature(DevFeature.HotbarKeys, true);
				Assert.AreEqual(0, raised, "마스터가 꺼져 있으면 기능을 켜 둬도 판정은 그대로");
				Assert.IsFalse(DevContent.IsEnabled(DevFeature.HotbarKeys));

				DevContent.StoredChoice = true;
				Assert.AreEqual(1, raised);
				Assert.IsTrue(DevContent.IsMasterOn);
				Assert.IsTrue(DevContent.IsEnabled(DevFeature.HotbarKeys), "마스터를 켜는 순간 저장해 둔 기능이 바로 켜짐");
				Assert.IsTrue(KeybindRegistry.IsEnabledInThisBuild(InputEventType.HotbarSlot1), "키 거름도 다시 실행 없이 따라감");

				DevContent.StoredChoice = true;
				DevContent.SetStoredFeature(DevFeature.HotbarKeys, true);
				Assert.AreEqual(1, raised, "같은 값을 다시 저장하면 안 울림");

				DevContent.SetStoredFeature(DevFeature.HotbarKeys, false);
				Assert.AreEqual(2, raised);
				Assert.IsFalse(DevContent.IsEnabled(DevFeature.HotbarKeys));
				Assert.IsFalse(KeybindRegistry.IsEnabledInThisBuild(InputEventType.HotbarSlot1));

				DevContent.SetStoredFeature(DevFeature.HotbarKeys, true);
				DevContent.StoredChoice = false;
				Assert.AreEqual(4, raised, "마스터를 끄면 켜 둔 기능도 바로 꺼짐");
				Assert.IsFalse(DevContent.IsEnabled(DevFeature.HotbarKeys));
			}
			finally
			{
				DevContent.Changed -= onChanged;
			}
		}

		[Test]
		public void OverrideForTestRaisesChanged()
		{
			int raised = 0;
			Action onChanged = () => raised++;
			DevContent.Changed += onChanged;
			try
			{
				DevContent.OverrideForTest(true, new[] { DevFeature.DevStages });
				Assert.AreEqual(1, raised);
			}
			finally
			{
				DevContent.Changed -= onChanged;
			}
		}

		// 마스터와 기능은 override 만 따라감. 에디터에서 실제 판정은 저장값에 달려 있어 덮어써야 두 쪽을 모두 시험함
		[Test]
		public void OverrideDecidesEnabledFeatures()
		{
			DevContent.OverrideForTest(true, new[] { DevFeature.DevStages });
			Assert.IsTrue(DevContent.IsMasterOn);
			Assert.IsTrue(DevContent.IsEnabled(DevFeature.DevStages));
			Assert.IsFalse(DevContent.IsEnabled(DevFeature.DevWindow));
		}

		[Test]
		public void OverrideWithMasterOnAndNoFeaturesEnablesNothing()
		{
			DevContent.OverrideForTest(true, Array.Empty<DevFeature>());
			foreach (DevFeature feature in DevContent.AllFeatures)
				Assert.IsFalse(DevContent.IsEnabled(feature), $"{feature} 가 마스터만으로 켜짐");
		}

		// 마스터 판정. 플래그 강제 켬 또는 저장된 선택. 둘 다 없을 때만 꺼짐
		[TestCase(true, true, true)]
		[TestCase(true, false, true)]
		[TestCase(false, true, true)]
		[TestCase(false, false, false)]
		public void ResolveIsFlagOrStored(bool forcedByFlag, bool storedChoice, bool expected)
			=> Assert.AreEqual(expected, DevContent.Resolve(forcedByFlag, storedChoice));

		// 기능 판정 표 (마스터, 저장값, 실행 옵션 지정). 마스터가 꺼지면 저장값은 무시, 실행 옵션은 마스터와 무관하게 켬
		[TestCase(false, false, false, false)]
		[TestCase(false, true, false, false)]
		[TestCase(true, false, false, false)]
		[TestCase(true, true, false, true)]
		[TestCase(false, false, true, true)]
		[TestCase(false, true, true, true)]
		[TestCase(true, false, true, true)]
		[TestCase(true, true, true, true)]
		public void ResolveFeatureTable(bool isMasterOn, bool storedFeature, bool forcedFeature, bool expected)
			=> Assert.AreEqual(expected, DevContent.ResolveFeature(isMasterOn, storedFeature, forcedFeature));

		[Test]
		public void HasFlagTrueWhenCommandLineHasFlag()
			=> Assert.IsTrue(DevContent.HasFlag(new[] { "WitchMendokusai.exe", DevContent.COMMAND_LINE_FLAG }, null));

		[Test]
		public void HasFlagFalseWhenNoArgumentAndNoEnvironment()
			=> Assert.IsFalse(DevContent.HasFlag(Array.Empty<string>(), null));

		[Test]
		public void HasFlagFalseWhenOtherArgumentsOnly()
			=> Assert.IsFalse(DevContent.HasFlag(new[] { "WitchMendokusai.exe", "-screen-width", "1280" }, null));

		// 기능 지정은 마스터를 암묵적으로 켜지 않음
		[Test]
		public void HasFlagFalseWhenOnlyFeaturesArgument()
			=> Assert.IsFalse(DevContent.HasFlag(new[] { "WitchMendokusai.exe", DevContent.COMMAND_LINE_FEATURES_PREFIX + "DevWindow" }, null));

		[TestCase("1", true)]
		[TestCase("true", true)]
		[TestCase("TRUE", true)]
		[TestCase("0", false)]
		[TestCase("false", false)]
		[TestCase("", false)]
		[TestCase(null, false)]
		public void HasFlagReadsEnvironmentValue(string environmentValue, bool expected)
			=> Assert.AreEqual(expected, DevContent.HasFlag(Array.Empty<string>(), environmentValue));

		[Test]
		public void ParseFeaturesReadsCommandLineList()
		{
			string[] args = { "WitchMendokusai.exe", DevContent.COMMAND_LINE_FEATURES_PREFIX + "DevWindow,HotbarKeys" };
			HashSet<DevFeature> features = DevContent.ParseFeatures(args, null, out List<string> unknownNames);
			CollectionAssert.AreEquivalent(new[] { DevFeature.DevWindow, DevFeature.HotbarKeys }, features);
			Assert.IsEmpty(unknownNames);
		}

		[Test]
		public void ParseFeaturesIgnoresCaseAndSpacesAndEmptyItems()
		{
			string[] args = { DevContent.COMMAND_LINE_FEATURES_PREFIX.ToUpperInvariant() + " devwindow , BUILDKEYS ,," };
			HashSet<DevFeature> features = DevContent.ParseFeatures(args, null, out List<string> unknownNames);
			CollectionAssert.AreEquivalent(new[] { DevFeature.DevWindow, DevFeature.BuildKeys }, features);
			Assert.IsEmpty(unknownNames);
		}

		[Test]
		public void ParseFeaturesReadsEnvironmentList()
		{
			HashSet<DevFeature> features = DevContent.ParseFeatures(Array.Empty<string>(), "DevStages,ViewKeys", out List<string> unknownNames);
			CollectionAssert.AreEquivalent(new[] { DevFeature.DevStages, DevFeature.ViewKeys }, features);
			Assert.IsEmpty(unknownNames);
		}

		[Test]
		public void ParseFeaturesUnionsCommandLineAndEnvironment()
		{
			string[] args = { DevContent.COMMAND_LINE_FEATURES_PREFIX + "DevWindow" };
			HashSet<DevFeature> features = DevContent.ParseFeatures(args, "ScrollDrop,DevWindow", out List<string> unknownNames);
			CollectionAssert.AreEquivalent(new[] { DevFeature.DevWindow, DevFeature.ScrollDrop }, features);
			Assert.IsEmpty(unknownNames);
		}

		// 모르는 이름과 숫자는 기능으로 안 읽고 따로 모음 (부팅 로그가 한 줄로 안내)
		[Test]
		public void ParseFeaturesCollectsUnknownNames()
		{
			HashSet<DevFeature> features = DevContent.ParseFeatures(Array.Empty<string>(), "DevWindow,Nope,1", out List<string> unknownNames);
			CollectionAssert.AreEquivalent(new[] { DevFeature.DevWindow }, features);
			CollectionAssert.AreEqual(new[] { "Nope", "1" }, unknownNames);
		}

		[Test]
		public void ParseFeaturesEmptyWhenNothingGiven()
		{
			HashSet<DevFeature> features = DevContent.ParseFeatures(new[] { "WitchMendokusai.exe", DevContent.COMMAND_LINE_FLAG, "-wmDevFeatures" }, string.Empty, out List<string> unknownNames);
			Assert.IsEmpty(features);
			Assert.IsEmpty(unknownNames);
		}

		// 개발 키는 속한 기능이 켜졌을 때만 받음. 릴리스 키는 늘 받음
		[Test]
		public void DevKeysFollowTheirFeature()
		{
			DevContent.OverrideForTest(true, Array.Empty<DevFeature>());
			Assert.IsFalse(KeybindRegistry.IsEnabledInThisBuild(InputEventType.HotbarSlot1));
			Assert.IsTrue(KeybindRegistry.IsEnabledInThisBuild(InputEventType.Jump));
			Assert.IsTrue(KeybindRegistry.IsEnabledInThisBuild(InputEventType.Sprint));

			DevContent.OverrideForTest(true, new[] { DevFeature.HotbarKeys });
			Assert.IsTrue(KeybindRegistry.IsEnabledInThisBuild(InputEventType.HotbarSlot1));
			Assert.IsFalse(KeybindRegistry.IsEnabledInThisBuild(InputEventType.BuildModeToggle));
		}

		// 앉기 C 는 개발 기능 없이 릴리스에서도 켜짐 (사용자 2026-12-02 "앉기만 풀고 나머지는 토글 유지")
		[Test]
		public void CrouchIsAReleaseKey()
		{
			Assert.IsTrue(KeybindRegistry.IsEnabledInRelease(InputEventType.Crouch));
			Assert.IsFalse(KeybindRegistry.IsEnabledInRelease(InputEventType.HotbarSlot1));

			DevContent.OverrideForTest(false, Array.Empty<DevFeature>());
			Assert.IsTrue(KeybindRegistry.IsEnabledInThisBuild(InputEventType.Crouch));
		}

		// 키를 가리키는 기능 (이름이 Keys 로 끝나는 것) 마다 키가 하나 이상 있어야 함
		[Test]
		public void EveryKeysFeatureHasAKey()
		{
			HashSet<DevFeature> used = new();
			foreach (InputEventType eventType in KeybindRegistry.AllEventTypes)
			{
				if (KeybindRegistry.TryGetAttribute(eventType, out InputEventAttribute attribute) && attribute.HasDevFeature)
					used.Add(attribute.DevFeature);
			}
			foreach (DevFeature feature in DevContent.AllFeatures)
			{
				if (feature.ToString().EndsWith("Keys", StringComparison.Ordinal))
					Assert.IsTrue(used.Contains(feature), $"{feature} 를 가리키는 키가 없음");
			}
			Assert.IsTrue(used.Contains(DevFeature.DevWindow), "개발자 창 키가 DevWindow 를 가리키지 않음");
		}

		[Test]
		public void EveryFeatureHasDisplayNameAndDescription()
		{
			foreach (DevFeature feature in DevContent.AllFeatures)
			{
				Assert.IsNotEmpty(DevFeatureInfo.GetDisplayName(feature), $"{feature} 표시 이름");
				Assert.IsNotEmpty(DevFeatureInfo.GetDescription(feature), $"{feature} 설명");
			}
		}

		// 에디터 메뉴가 모든 기능에 토글과 체크 표시 한 쌍을 가짐
		[Test]
		public void EveryFeatureHasEditorMenuPair()
		{
			BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
			foreach (DevFeature feature in DevContent.AllFeatures)
			{
				foreach (string prefix in new[] { "Toggle", "Validate" })
				{
					MethodInfo method = typeof(DevFeatureMenu).GetMethod(prefix + feature, flags);
					Assert.IsNotNull(method, $"{feature} 메뉴 {prefix} 메서드 없음");
					Assert.AreEqual(1, method.GetCustomAttributes(typeof(MenuItem), false).Length, $"{feature} {prefix} 의 MenuItem");
				}
			}
		}

		[Test]
		public void FeaturePrefsKeysAreUnique()
		{
			HashSet<string> keys = new() { DevContent.PREFS_KEY };
			foreach (DevFeature feature in DevContent.AllFeatures)
				Assert.IsTrue(keys.Add(DevContent.GetFeaturePrefsKey(feature)), $"{feature} 저장 키 중복");
		}
	}
}
