using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public class DungeonResultPanelTests
	{
		private const string DUNGEON_PREFAB_PATH = "Assets/_WitchMendokusai/Domain/Dungeon/Dungeon/UI/Prefabs/[Panel] Dungeon.prefab";

		[TestCase(0, "00:00")]
		[TestCase(754, "12:34")]
		[TestCase(3725, "62:05")]
		public void Time_keeps_minutes_past_an_hour(int seconds, string expected)
		{
			Assert.AreEqual(expected, DungeonResultPanel.FormatTime(seconds));
		}

		[Test]
		public void Dungeon_prefab_hands_theme_to_result()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DUNGEON_PREFAB_PATH);
			SerializedObject dungeon = new(prefab.GetComponent<UIDungeon>());
			Assert.IsNotNull(dungeon.FindProperty("theme").objectReferenceValue);
			Assert.IsNotNull(prefab.GetComponentInChildren<UIDungeonRuntime>(true));
		}
	}
}
