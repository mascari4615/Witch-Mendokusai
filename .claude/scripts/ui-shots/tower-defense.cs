using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the tower defense mode screens. __ARG__ = hud | core (the core picked) | research | map | menu | win | lose | close.
// core is a side panel over the running game, the others cover the screen. Every shot turns off the screen edge pan (a parked pointer slides the view off the board) and recentres; close gives it back.
// __VARIANT__ = none | check (overlaps = texts and buttons drawn over each other, buttons of the open cover by mouse and by arrow keys, hud: mouse only).
// Side effects: enters GameMode.TowerDefense from the World scene (WAIT while the match is built), win and lose only draw the result over a running match (no reward, no record). close returns to GameMode.Default.
// Call one cover at a time: each call closes the others first.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
System.Func<VisualElement, bool> drawn = element => { for (VisualElement up = element; up != null; up = up.hierarchy.parent) if (up.resolvedStyle.display == DisplayStyle.None || up.resolvedStyle.visibility == Visibility.Hidden || up.resolvedStyle.opacity <= 0.01f) return false; return element.worldBound.width > 1f && element.worldBound.height > 1f; };
System.Func<VisualElement, Rect> seen = element => { Rect box = element.worldBound; for (VisualElement up = element.hierarchy.parent; up != null; up = up.hierarchy.parent) if (up.ClassListContains("unity-scroll-view__content-viewport")) box = Rect.MinMaxRect(Mathf.Max(box.xMin, up.worldBound.xMin), Mathf.Max(box.yMin, up.worldBound.yMin), Mathf.Min(box.xMax, up.worldBound.xMax), Mathf.Min(box.yMax, up.worldBound.yMax)); return box; };
System.Func<VisualElement, string> titleOf = element => element is TextElement text && string.IsNullOrEmpty(text.text) == false ? text.text.Replace((char)10, ' ') : string.IsNullOrEmpty(element.name) ? element.GetClasses().LastOrDefault() : element.name;
System.Func<VisualElement, string> overlapsIn = scope =>
{
	System.Collections.Generic.List<VisualElement> parts = scope.Query<VisualElement>().Where(element => (element is Button || element is TextElement label && string.IsNullOrEmpty(label.text) == false) && drawn(element)).ToList();
	System.Collections.Generic.List<string> found = new System.Collections.Generic.List<string>();
	for (int i = 0; i < parts.Count; i++)
		for (int j = i + 1; j < parts.Count; j++)
		{
			if (parts[i].Contains(parts[j]) || parts[j].Contains(parts[i])) continue;
			Rect a = seen(parts[i]); Rect b = seen(parts[j]);
			if (Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 2f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 2f) found.Add(titleOf(parts[i]) + " x " + titleOf(parts[j]));
		}
	return " overlaps=[" + string.Join(", ", found.Take(12).ToArray()) + "]";
};
if (GameModeManager.Instance == null) return "WAIT no world";
TowerDefenseModeController.TryGetExistingInstance(out TowerDefenseModeController controller);
System.Action<bool> edgePan = isOn =>
{
	OverheadContentCameraController overhead = Object.FindAnyObjectByType<OverheadContentCameraController>();
	if (overhead == null) return;
	FieldInfo band = typeof(OverheadContentCameraController).GetField("edgePanBand", BindingFlags.Instance | BindingFlags.NonPublic);
	if (isOn == false && (float)band.GetValue(overhead) > 0f) { SessionState.SetFloat("uiShotEdgePan", (float)band.GetValue(overhead)); band.SetValue(overhead, 0f); typeof(TowerDefenseModeController).GetMethod("ResetCamera", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(controller, null); }
	if (isOn && (float)band.GetValue(overhead) <= 0f) band.SetValue(overhead, SessionState.GetFloat("uiShotEdgePan", 24f));
};
if (action == "close") { if (controller != null) edgePan(true); GameModeManager.Instance.SetMode(GameMode.Default); return "SHOWN closed"; }
if (GameModeManager.Instance.CurrentMode != GameMode.TowerDefense) { GameModeManager.Instance.SetMode(GameMode.TowerDefense); return "WAIT entering"; }
if (controller == null || controller.Hud == null) return "WAIT no controller";
edgePan(false);
VisualElement layer = UIRoot.Instance.ModeHudLayer;
TowerDefenseHudView hud = controller.Hud;
System.Func<string, VisualElement> shown = name => layer.Query(name: name).ToList().FirstOrDefault(element => element.resolvedStyle.display == DisplayStyle.Flex && element.worldBound.width > 0f);
string coverName = action == "core" ? "SelectionPanel" : action == "research" ? "ResearchScreen" : action == "map" ? "MapPanel" : action == "menu" ? "TowerDefenseMenu" : action == "win" || action == "lose" ? "BannerWrapper" : null;
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
string[] covers = { "SelectionPanel", "ResearchScreen", "MapPanel", "TowerDefenseMenu", "BannerWrapper" };
bool isOtherOutcome = coverName == "BannerWrapper" && shown(coverName) != null && action.Equals(shown(coverName).userData) == false;
if (isOtherOutcome || covers.Any(name => name != coverName && shown(name) != null))
{
	// What the last shot left open
	controller.CloseOverlays();
	hud.ResetForNewMatch((TowerDefenseStageSO)typeof(TowerDefenseModeController).GetField("stage", hidden).GetValue(controller));
	return "WAIT closing the last one";
}
if (coverName != null && shown(coverName) == null)
{
	TowerDefenseMatch match = (TowerDefenseMatch)typeof(TowerDefenseModeController).GetField("match", hidden).GetValue(controller);
	if (match == null || match.CoreCombatant == null) return "WAIT no match";
	if (action == "core")
	{
		TowerDefensePlacement placement = (TowerDefensePlacement)typeof(TowerDefenseModeController).GetField("placement", hidden).GetValue(controller);
		placement.SelectBuilding(match.CoreCombatant);
	}
	else if (action == "research") controller.OpenResearchPanel();
	else if (action == "map") controller.OpenMapForVerification();
	else if (action == "menu") hud.SetMenuOpen(true);
	else
	{
		hud.ShowOutcome(action == "win" ? TowerDefenseOutcome.Victory : TowerDefenseOutcome.Defeat, 754, 3, 754, 610, 4, 2, true, 3, 12, true, match.BuildSummary());
		layer.Q("BannerWrapper").userData = action;
	}
	return "WAIT opening";
}
VisualElement root = coverName == null ? layer.Q(nameof(TowerDefenseHudView)) : shown(coverName);
if (root == null) return "WAIT no hud";
if ("__VARIANT__" != "check") return "SHOWN " + action;
System.Func<VisualElement, string> nameOf = element => element is Button button && string.IsNullOrEmpty(button.text) == false ? button.text : string.IsNullOrEmpty(element.name) ? string.Join(" ", element.Query<Label>().ToList().Select(label => label.text).ToArray()) : element.name;
List<VisualElement> buttons = root.Query<VisualElement>().Where(element => element.focusable && element.enabledInHierarchy && element.resolvedStyle.display != DisplayStyle.None && element.worldBound.width > 0f && (element is Button || element.ClassListContains("wm-td-node"))).ToList();
List<string> blocked = buttons.Where(button => { VisualElement picked = root.panel.Pick(button.worldBound.center); while (picked != null && picked != button) picked = picked.parent; return picked == null; }).Select(nameOf).ToList();
string state = action + overlapsIn(action == "research" ? root : layer) + " buttons=" + buttons.Count + " blocked=[" + string.Join(",", blocked.ToArray()) + "]";
if (coverName == null) return "SHOWN " + state;
VisualElement start = buttons[0];
HashSet<VisualElement> reached = new HashSet<VisualElement> { start };
Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(start);
while (queue.Count > 0)
{
	VisualElement current = queue.Dequeue();
	foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right })
	{
		current.Focus();
		using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = current; current.SendEvent(evt); }
		VisualElement next = root.focusController.focusedElement as VisualElement;
		if (next != null && reached.Add(next)) queue.Enqueue(next);
	}
}
return "SHOWN " + state + " unreached=[" + string.Join(",", buttons.Where(button => reached.Contains(button) == false).Select(nameOf).ToArray()) + "]";
