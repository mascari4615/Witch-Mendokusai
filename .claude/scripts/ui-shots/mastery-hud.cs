using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the shard stack row under the HP group. __ARG__ = <first>-<second> shards picked up, "-confirm" confirms the first track (3-2, 6-4, 6-4-confirm), "none" = a character without stacks.
// Enters dungeon 0 with the first doll that has mastery data. Shards go through DollMasteryRun.Pickup like in play. Ask for growing counts in one run.
if (EditorApplication.isPlaying == false) return "not playing";
string state = "__ARG__";
DungeonManager dungeon = DungeonManager.Instance;
if (dungeon == null) return "WAIT no dungeon manager";
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
PlayerObject player = PlayerProvider.Instance.CurrentObject;
if (player == null) return "WAIT no player";
if (dungeon.IsDungeon == false)
{
	if ((bool)typeof(DungeonManager).GetField("isTransitioning", hidden).GetValue(dungeon) == false)
	{
		Doll doll = SOManager.Instance.DataSOs[typeof(Doll)].Values.Cast<Doll>().First(candidate => (candidate.Mastery != null) == (state != "none"));
		DataManager.Instance.SetCurDoll(doll.ID);
		player.SetDoll(doll.ID);
		dungeon.StartDungeon(SOHelper.GetDungeon(0), runMode: DungeonRunMode.Random, threatLevel: 0);
	}
	return "WAIT entering dungeon";
}
if ((bool)typeof(DungeonManager).GetField("isTransitioning", hidden).GetValue(dungeon)) return "WAIT transition";
CardManager cards = Object.FindAnyObjectByType<CardManager>();
if (cards == null) return "WAIT no cards";
cards.CancelSelection();
if (TimeManager.Instance.IsPaused) return "WAIT paused";
player.UnitStat[UnitStatType.HP_CUR] = player.UnitStat[UnitStatType.HP_MAX];
VisualElement hudLayer = UIRoot.Instance.HudLayer;
VisualElement stack = hudLayer.Q("DollMasteryHud");
if (state == "none")
	return "SHOWN none stack=" + (stack != null) + " hp=" + hudLayer.Q("PlayerVitalsHud").worldBound;
if (stack == null) return "WAIT no stack row";
string[] parts = state.Split('-');
for (int track = 0; track < 2; track++)
	while (DollMasteryRun.Active.Progress(track) < int.Parse(parts[track]))
		DollMasteryRun.Pickup(track, player, player.transform.position);
if (parts.Length > 2 && DollMasteryRun.Active.AcceptsShards) DollMasteryRun.Confirm(0);
VisualElement healthBar = hudLayer.Q(null, "wm-vitals__bar");
string cells = string.Join(" ", stack.Query(null, "wm-mastery__cell").ToList().Select(cell => cell.worldBound.xMin.ToString("0.0") + ".." + cell.worldBound.xMax.ToString("0.0")));
return "SHOWN " + state + " bar=" + healthBar.worldBound + " cells=" + cells + " icons=" + string.Join(" ", stack.Query(null, "wm-mastery__icon").ToList().Select(icon => icon.worldBound.ToString())) + " settle=1300";
