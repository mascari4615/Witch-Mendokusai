using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using WitchMendokusai;
// Scenario: the combat HUD in a running dungeon (dungeon 0, Random mode). __ARG__ = calm | hurt | low.
// Keeps the run alive (level-up cards are cancelled) and fills the equipment slots with the first weapons of the run pool.
// Returns WAIT while the dungeon loads (wm-ui-shot retries), SHOWN when the HUD is live.
if (EditorApplication.isPlaying == false) return "not playing";
string state = "__ARG__";
DungeonManager dungeon = DungeonManager.Instance;
if (dungeon == null) return "WAIT no dungeon manager";
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
if (dungeon.IsDungeon == false)
{
	if ((bool)typeof(DungeonManager).GetField("isTransitioning", hidden).GetValue(dungeon) == false)
		dungeon.StartDungeon(SOHelper.GetDungeon(0), runMode: DungeonRunMode.Random, threatLevel: 0);
	return "WAIT entering dungeon";
}
if ((bool)typeof(DungeonManager).GetField("isTransitioning", hidden).GetValue(dungeon)) return "WAIT transition";
CardManager cards = UnityEngine.Object.FindAnyObjectByType<CardManager>();
if (cards == null) return "WAIT no cards";
cards.CancelSelection();
PlayerObject player = PlayerProvider.Instance.CurrentObject;
if (player == null) return "WAIT no player";
MethodInfo acquire = typeof(CardManager).GetMethod("AcquireEquipment", hidden);
int[] wanted = { 20000009 };
foreach (int id in wanted)
{
	if (DataManager.Instance.RunLoadout.Equipments().Any(equipment => equipment != null && equipment.ID == id) == false)
		acquire.Invoke(cards, new object[] { RunLoadout.GetEquipment(id) });
}
if (TimeManager.Instance.IsPaused) return "WAIT paused";
int max = player.UnitStat[UnitStatType.HP_MAX];
float ratio = state == "low" ? 0.18f : state == "hurt" ? 0.62f : 1f;
player.UnitStat[UnitStatType.HP_CUR] = Mathf.Max(1, Mathf.RoundToInt(max * ratio));
string skills = string.Join(",", player.SkillHandler.SkillDic.Select(pair => pair.Key + ":" + pair.Value.Data.name));
string equipments = string.Join(",", DataManager.Instance.RunLoadout.Equipments().Select(equipment => equipment == null ? "-" : equipment.ID + ":" + equipment.name));
return "SHOWN combat-hud " + state + " skills=" + skills + " equipments=" + equipments + " settle=700";
