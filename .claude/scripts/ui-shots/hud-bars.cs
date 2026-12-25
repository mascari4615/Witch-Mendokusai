using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: small HUD pieces. __ARG__ = quick (Tab menu held open) | quick2 (second group) | build (build bar, fifth cell picked) | normal (hotbar) | check | close.
// Side effects: build switches the game mode, close puts it back to Default. quick turns the quick menu component off until close, nothing is applied.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
InputManager input = UnityEngine.Object.FindAnyObjectByType<InputManager>();
GameModeManager mode = GameModeManager.Instance;
if (uiRoot == null || input == null || mode == null) return "WAIT no world";
QuickMenuView quick = uiRoot.GetComponent<QuickMenuView>();
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
System.Action closeQuick = () =>
{
	if ((bool)typeof(QuickMenuView).GetField("isOpen", hidden).GetValue(quick)) typeof(QuickMenuView).GetMethod("Close", hidden).Invoke(quick, new object[] { false });
	quick.enabled = true;
};
System.Func<IEnumerable<VisualElement>, string> outside = elements =>
{
	Rect screen = uiRoot.HudLayer.panel.visualTree.worldBound;
	return string.Join(",", elements.Where(element => element.worldBound.xMin < screen.xMin || element.worldBound.xMax > screen.xMax || element.worldBound.yMin < screen.yMin || element.worldBound.yMax > screen.yMax).Select(element => element.worldBound.ToString()).ToArray());
};
if (action == "close" || action == "normal") { closeQuick(); if (mode.IsBuildMode) mode.SetMode(GameMode.Default); return "SHOWN " + action; }
if (action == "quick" || action == "quick2")
{
	if (mode.IsBuildMode) mode.SetMode(GameMode.Default);
	quick.enabled = false;
	if ((bool)typeof(QuickMenuView).GetMethod("EnsureBuilt", hidden).Invoke(quick, null) == false) return "WAIT no hud";
	typeof(QuickMenuView).GetMethod("Open", hidden).Invoke(quick, new object[] { input });
	if (action == "quick2") typeof(QuickMenuView).GetMethod("SetCategory", hidden).Invoke(quick, new object[] { 1 });
	return "SHOWN quick settle=300";
}
closeQuick();
if (mode.IsBuildMode == false) { mode.SetMode(GameMode.Build); return "WAIT build mode"; }
List<VisualElement> cells = uiRoot.HudLayer.Q<VisualElement>("BuildingBar").Query<VisualElement>(className: "wm-mode-bar__cell").ToList();
if (cells.Count == 0 || cells[0].worldBound.width <= 0f) return "WAIT layout";
VisualElement target = cells[Mathf.Min(4, cells.Count - 1)];
using (PointerDownEvent evt = PointerDownEvent.GetPooled()) { evt.target = target; target.SendEvent(evt); }
List<string> blocked = new List<string>();
foreach (VisualElement cell in cells)
{
	VisualElement picked = cell.panel.Pick(cell.worldBound.center);
	while (picked != null && picked != cell) picked = picked.parent;
	if (picked == null) blocked.Add(cells.IndexOf(cell).ToString());
}
List<VisualElement> others = uiRoot.HudLayer.Query<VisualElement>().Where(element => element.ClassListContains("wm-currency") || element.ClassListContains("wm-vitals") || element.ClassListContains("wm-run-equipment")).ToList().Where(element => element.resolvedStyle.display != DisplayStyle.None && element.worldBound.width > 0f).ToList();
string overlaps = string.Join(",", others.Where(other => cells.Any(cell => cell.worldBound.Overlaps(other.worldBound))).Select(other => other.GetClasses().First()).ToArray());
return "SHOWN visibleHud=" + string.Join(",", others.Select(other => other.GetClasses().First()).ToArray()) + " overlaps=[" + overlaps + "] rows=" + cells.Select(cell => Mathf.Round(cell.worldBound.y)).Distinct().Count() + " cells=" + cells.Count + " selected=" + cells.Count(cell => cell.ClassListContains("wm-mode-bar__cell--selected")) + " outside=[" + outside(cells) + "] blocked=[" + string.Join(",", blocked.ToArray()) + "]";
