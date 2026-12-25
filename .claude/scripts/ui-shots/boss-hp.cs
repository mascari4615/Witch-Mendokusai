using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the boss health bars at the top centre, drawn from made-up entries. __ARG__ = one | low | phase | three (longest real names, shared width) | hit (trail running) | close.
// Needs the world HUD only, no boss and no run. The entries are not tied to any monster; close removes them.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || uiRoot.HudLayer == null) return "WAIT no hud";
VisualElement sample = uiRoot.HudLayer.Q("BossHpSample");
if (action == "close") { if (sample != null) sample.RemoveFromHierarchy(); return "SHOWN closed"; }
if (sample == null || (string)sample.userData != action)
{
	if (sample != null) sample.RemoveFromHierarchy();
	sample = new VisualElement { name = "BossHpSample", userData = action, pickingMode = PickingMode.Ignore };
	sample.AddToClassList(BossHpHudBinder.USS_ROOT);
	uiRoot.HudLayer.Add(sample);
	int count = action == "three" ? 3 : 1;
	sample.EnableInClassList(BossHpHudBinder.USS_SHARED, count > 1);
	string[] names = SOManager.Instance.DataSOs[typeof(Monster)].Values.OfType<Monster>().Where(monster => monster.Type == MonsterType.Boss && monster.ID < 900).Select(monster => monster.DisplayName).Distinct().OrderByDescending(name => name.Length).ToArray();
	for (int i = 0; i < count; i++)
	{
		BossHpEntry entry = new BossHpEntry(names[i % names.Length], 3);
		entry.SetRatio(action == "low" ? 0.18f : action == "hit" ? 0.9f : 0.72f - i * 0.2f);
		sample.Add(entry);
		if (action == "phase" || count > 1) entry.SetPhase(Mathf.Min(i + 2, 3));
	}
	return "WAIT entering";
}
BossHpEntry shown = sample.Q<BossHpEntry>();
if (shown.resolvedStyle.opacity < 0.99f) return "WAIT fading";
if (action == "hit") shown.SetRatio(shown.Ratio > 0.5f ? 0.4f : 0.9f);
string sizes = string.Join(" ", sample.Query<BossHpEntry>().ToList().Select(entry => entry.worldBound.width.ToString("0") + ":" + entry.Q(null, BossHpEntry.USS_NAME).Q(null, SoftShadowLabel.USS_TEXT).worldBound.xMax.ToString("0") + "<" + entry.Q(null, BossHpEntry.USS_PIPS).worldBound.xMin.ToString("0")).ToArray());
return "SHOWN boss-hp " + action + " bottom=" + sample.worldBound.yMax.ToString("0") + " entries=" + sizes;
