using System;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 실제 PlayerPrefs 와 명령줄은 건드리지 않음. 판정 규칙 (Resolve, HasFlag) 과 시험용 override 만 봄
	public class DevContentTest
	{
		[TearDown]
		public void ResetOverride() => DevContent.OverrideIsShownForTest(null);

		// 숨김 (false) 과 보임 (true) 둘 다 override 만 따라감. 에디터에서 실제 판정은 저장값에 달려 있어 덮어써야 두 쪽을 모두 시험함
		[TestCase(false)]
		[TestCase(true)]
		public void OverrideDecidesInTests(bool isShown)
		{
			DevContent.OverrideIsShownForTest(isShown);
			Assert.AreEqual(isShown, DevContent.IsShown);
		}

		// 플래그 강제 켬 또는 저장된 선택. 둘 다 없을 때만 꺼짐
		[TestCase(true, true, true)]
		[TestCase(true, false, true)]
		[TestCase(false, true, true)]
		[TestCase(false, false, false)]
		public void ResolveIsFlagOrStored(bool forcedByFlag, bool storedChoice, bool expected)
			=> Assert.AreEqual(expected, DevContent.Resolve(forcedByFlag, storedChoice));

		[Test]
		public void HasFlagTrueWhenCommandLineHasFlag()
			=> Assert.IsTrue(DevContent.HasFlag(new[] { "WitchMendokusai.exe", DevContent.COMMAND_LINE_FLAG }, null));

		[Test]
		public void HasFlagFalseWhenNoArgumentAndNoEnvironment()
			=> Assert.IsFalse(DevContent.HasFlag(Array.Empty<string>(), null));

		[Test]
		public void HasFlagFalseWhenOtherArgumentsOnly()
			=> Assert.IsFalse(DevContent.HasFlag(new[] { "WitchMendokusai.exe", "-screen-width", "1280" }, null));

		[TestCase("1", true)]
		[TestCase("true", true)]
		[TestCase("TRUE", true)]
		[TestCase("0", false)]
		[TestCase("false", false)]
		[TestCase("", false)]
		[TestCase(null, false)]
		public void HasFlagReadsEnvironmentValue(string environmentValue, bool expected)
			=> Assert.AreEqual(expected, DevContent.HasFlag(Array.Empty<string>(), environmentValue));
	}
}
