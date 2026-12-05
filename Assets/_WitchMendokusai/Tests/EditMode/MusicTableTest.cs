using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public class MusicTableTest
	{
		private const string MUSIC_PREFIX = "event:/BGM/";

		private static MusicTable LoadTable()
		{
			MusicTable table = Resources.Load<MusicTable>(nameof(MusicTable));
			Assert.IsNotNull(table, nameof(MusicTable));
			return table;
		}

		[Test]
		public void EveryStateHasEntry()
		{
			MusicTable table = LoadTable();
			foreach (MusicState state in Enum.GetValues(typeof(MusicState)))
				Assert.IsTrue(table.TryGetEntry(state, out MusicTable.Entry _), state.ToString());
		}

		[Test]
		public void EveryMusicPathExistsInFmodProject()
		{
			HashSet<string> paths = FmodProjectPaths.Load();
			foreach (MusicTable.Entry entry in LoadTable().Entries)
			{
				foreach (string poolPath in entry.PoolEventPaths)
				{
					StringAssert.StartsWith(MUSIC_PREFIX, poolPath, entry.State.ToString());
					Assert.IsTrue(paths.Contains(poolPath), entry.State + ": " + poolPath);
				}
			}
		}

		[Test]
		public void PoolStartsWithBasePathThenExtrasSkippingEmpty()
		{
			MusicTable.Entry entry = CreateEntry("event:/BGM/A", "event:/BGM/B", string.Empty, "event:/BGM/C");
			CollectionAssert.AreEqual(new[] { "event:/BGM/A", "event:/BGM/B", "event:/BGM/C" }, entry.PoolEventPaths);
		}

		[Test]
		public void PoolIsEmptyWhenEveryPathIsEmpty()
		{
			MusicTable.Entry entry = CreateEntry(string.Empty, string.Empty);
			Assert.AreEqual(0, entry.PoolEventPaths.Count);
		}

		[Test]
		public void PoolUsesExtrasWhenBasePathIsEmpty()
		{
			MusicTable.Entry entry = CreateEntry(string.Empty, "event:/BGM/B");
			CollectionAssert.AreEqual(new[] { "event:/BGM/B" }, entry.PoolEventPaths);
		}

		[Test]
		public void PickFromEmptyPoolIsSilence()
			=> Assert.AreEqual(string.Empty, MusicFlow.PickTrack(new List<string>(), "event:/BGM/A", 0.5f));

		[TestCase(null, 0f)]
		[TestCase("event:/BGM/A", 0f)]
		[TestCase("event:/BGM/A", 0.99f)]
		public void PickFromSingleTrackPoolIsThatTrack(string previousPath, float randomValue)
			=> Assert.AreEqual("event:/BGM/A", MusicFlow.PickTrack(new List<string> { "event:/BGM/A" }, previousPath, randomValue));

		[TestCase(0f, "event:/BGM/B")]
		[TestCase(0.49f, "event:/BGM/B")]
		[TestCase(0.5f, "event:/BGM/C")]
		[TestCase(0.99999994f, "event:/BGM/C")]
		[TestCase(1f, "event:/BGM/C")]
		public void PickAvoidsPreviousTrack(float randomValue, string expected)
		{
			List<string> pool = new() { "event:/BGM/A", "event:/BGM/B", "event:/BGM/C" };
			Assert.AreEqual(expected, MusicFlow.PickTrack(pool, "event:/BGM/A", randomValue));
		}

		[TestCase(0f, "event:/BGM/A")]
		[TestCase(0.99999994f, "event:/BGM/C")]
		public void PickCoversWholePoolWhenPreviousIsNotInIt(float randomValue, string expected)
		{
			List<string> pool = new() { "event:/BGM/A", "event:/BGM/B", "event:/BGM/C" };
			Assert.AreEqual(expected, MusicFlow.PickTrack(pool, "event:/BGM/Z", randomValue));
		}

		[Test]
		public void PickFromTwoTrackPoolAlternates()
		{
			List<string> pool = new() { "event:/BGM/A", "event:/BGM/B" };
			Assert.AreEqual("event:/BGM/B", MusicFlow.PickTrack(pool, "event:/BGM/A", 0f));
			Assert.AreEqual("event:/BGM/A", MusicFlow.PickTrack(pool, "event:/BGM/B", 0.99f));
		}

		[Test]
		public void CurrentTrackInNewPoolContinues()
		{
			List<string> pool = new() { "event:/BGM/A", "event:/BGM/B" };
			Assert.IsTrue(MusicFlow.IsInPool(pool, "event:/BGM/B"));
			Assert.IsFalse(MusicFlow.IsInPool(pool, "event:/BGM/Z"));
			Assert.IsFalse(MusicFlow.IsInPool(pool, null));
			Assert.IsFalse(MusicFlow.IsInPool(new List<string>(), "event:/BGM/A"));
		}

		// Entry 의 직렬화 필드를 시험에서 채우는 길. 에셋 없이 풀 합치기만 확인
		private static MusicTable.Entry CreateEntry(string eventPath, params string[] extraEventPaths)
		{
			MusicTable.Entry entry = new();
			System.Type entryType = typeof(MusicTable.Entry);
			const System.Reflection.BindingFlags FLAGS = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
			entryType.GetField("eventPath", FLAGS).SetValue(entry, eventPath);
			entryType.GetField("extraEventPaths", FLAGS).SetValue(entry, new List<string>(extraEventPaths));
			return entry;
		}

		[TestCase("Intro", MusicState.Title)]
		[TestCase("Lobby", MusicState.Lobby)]
		[TestCase("World", MusicState.World)]
		public void MainScenesPickMusic(string sceneName, MusicState expected)
		{
			Assert.IsTrue(LoadTable().TryGetSceneState(sceneName, out MusicState state), sceneName);
			Assert.AreEqual(expected, state);
		}

		[Test]
		public void LoadingSceneKeepsCurrentMusic()
			=> Assert.IsFalse(LoadTable().TryGetSceneState("Loading", out MusicState _));

		[TestCase(false, MusicState.World, MusicState.World, true)]
		[TestCase(true, MusicState.World, MusicState.World, false)]
		[TestCase(true, MusicState.Dungeon, MusicState.Boss, true)]
		[TestCase(true, MusicState.Victory, MusicState.Dungeon, false)]
		[TestCase(true, MusicState.Defeat, MusicState.Boss, false)]
		[TestCase(true, MusicState.Victory, MusicState.World, true)]
		[TestCase(true, MusicState.Defeat, MusicState.Victory, true)]
		public void SwitchOnlyOnNewState(bool hasCurrent, MusicState current, MusicState requested, bool expected)
			=> Assert.AreEqual(expected, MusicFlow.ShouldSwitch(hasCurrent, current, requested));

		[TestCase(true, true, true, true)]
		[TestCase(true, true, false, false)]
		[TestCase(false, true, true, false)]
		[TestCase(true, false, true, false)]
		public void RestartOnlyLoopingMusicThatStopped(bool loop, bool hasEventPath, bool stopped, bool expected)
			=> Assert.AreEqual(expected, MusicFlow.ShouldRestart(loop, hasEventPath, stopped));

		[TestCase("event:/BGM/A", "event:/BGM/A", true)]
		[TestCase("event:/BGM/A", "event:/BGM/B", false)]
		[TestCase(null, "event:/BGM/A", false)]
		[TestCase("", "", false)]
		public void SameTrackContinues(string currentPath, string nextPath, bool expected)
			=> Assert.AreEqual(expected, MusicFlow.IsSameTrack(currentPath, nextPath));
	}
}
