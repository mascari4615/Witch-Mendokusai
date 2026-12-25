using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the 13 homestead life windows (one frame, UIHomesteadPanel).
// __ARG__ = Village | Guild | Store | Museum | Wardrobe | Seeds | Ranch | Mine | Workshop | Bench | Cook | Brew | Spell | close.
// __VARIANT__ = none (first row) | tab1 | tab2 ... (that tab) | last (last row) | poor (as saved, no dev fill) | check, check1, check2 ... (every button of that tab by mouse and by arrow keys).
// check walks the actions of the first row, then the list once (down every line, right along the lines of a grid), then all tabs. It stops itself after 25 s and says unfinished. One page a call: a call takes 10 s or more, so 13 pages do not fit in one 120 s command. It changes tab only at the end and comes back to the checked tab.
// Works in any stage of the World scene, no stage move needed (use homestead-village.cs first for the village behind it).
// Side effects: turns the DevStages feature on for the session, and unless poor, fills goods, money, guild exp and buildings of the loaded save once. Use a throwaway save.
if (EditorApplication.isPlaying == false) return "not playing";
string page = "__ARG__";
string variant = "__VARIANT__";
if (HomesteadManager.TryGetExistingInstance(out HomesteadManager manager) == false || manager.Sim == null) return "WAIT no homestead manager";
if (manager.Panels == null)
{
	DevContent.OverrideForTest(true, new[] { DevFeature.DevStages });
	if (StageManager.Instance.CurStage == null || StageManager.Instance.CurStage.name != "WS_6_Village")
		StageManager.Instance.LoadStage(AssetDatabase.LoadAssetAtPath<Stage>("Assets/_WitchMendokusai/Domain/World/Stage/0006_Village/WS_6_Village.asset"));
	return "WAIT the windows are made on the first village visit";
}
if (page == "close") { manager.Panels.ClosePanel(); return "SHOWN closed"; }
if (System.Enum.TryParse(page, out HomesteadPanelType type) == false) return "NO PAGE " + page;
UIHomesteadPanel panel = manager.Panels.Panels[type] as UIHomesteadPanel;
if (panel == null) return "NOT A LIFE WINDOW " + page;
MenuWindow window = (MenuWindow)typeof(MenuWindowPanel).GetProperty("Window", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(panel);
string digits = new string(variant.Where(char.IsDigit).ToArray());
int wantedTab = digits.Length > 0 ? int.Parse(digits) : 0;
System.Action<VisualElement, NavigationMoveEvent.Direction> send = (from, direction) =>
{
	using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = from; from.SendEvent(evt); }
};
if (window.IsOpen == false)
{
	if (variant != "poor" && SessionState.GetBool("homestead-life-filled", false) == false)
	{
		manager.Sim.DevFill(40, 4000);
		manager.Sim.DevAddGuildExp(400);
		manager.Sim.DevBuildAll();
		SessionState.SetBool("homestead-life-filled", true);
	}
	manager.Panels.Show(type, wantedTab);
	return "WAIT opening";
}
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<Button> tabs = window.Query<Button>(className: "wm-hsm-tab").ToList();
System.Func<int> activeTab = () => tabs.FindIndex(button => button.ClassListContains("wm-menu-tab--active"));
if (tabs.Count > 0 && activeTab() != wantedTab)
{
	if (wantedTab >= tabs.Count) return "NO TAB " + wantedTab;
	tabs[activeTab()].Focus();
	send(tabs[activeTab()], activeTab() < wantedTab ? NavigationMoveEvent.Direction.Down : NavigationMoveEvent.Direction.Up);
	return "WAIT changing tab";
}
List<HomesteadListItem> items = window.Query<HomesteadListItem>().ToList().Where(item => item.resolvedStyle.display != DisplayStyle.None && item.worldBound.width > 0f).ToList();
VisualElement start = items.Count == 0 ? (window.focusController.focusedElement as VisualElement ?? window.Q("MenuClose")) : variant == "last" ? items[items.Count - 1] : items[0];
// New action buttons have no place until the next frame
bool wasSelected = start is HomesteadListItem == false || start.ClassListContains(MenuWindow.ROW_SELECTED_CLASS);
start.Focus();
if (wasSelected == false) return "WAIT selecting";
window.schedule.Execute(() => start.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(start));
System.Func<VisualElement, string> nameOf = element => element == null ? "null" : string.Join(" ", element.Query<Label>().ToList().Select(label => label.text).ToArray());
Rect stage = window.Q(className: "wm-menu__stage").worldBound;
List<string> outside = window.Query<Label>().ToList().Where(label => label.GetFirstAncestorOfType<ScrollView>() == null && string.IsNullOrEmpty(label.text) == false && label.resolvedStyle.display != DisplayStyle.None && (label.worldBound.xMax > stage.xMax + 1f || label.worldBound.yMax > stage.yMax + 1f)).Select(label => label.text).ToList();
string state = page + " tab=" + activeTab() + " rows=" + items.Count + " outside=[" + string.Join(",", outside.ToArray()) + "]";
if (variant.StartsWith("check") == false) return "SHOWN " + state;
List<VisualElement> buttons = window.CollectNavigable();
List<string> blocked = new List<string>();
foreach (VisualElement button in buttons)
{
	ScrollView scroll = button.GetFirstAncestorOfType<ScrollView>();
	if (scroll != null && scroll.contentViewport.worldBound.Contains(button.worldBound.center) == false) continue;
	VisualElement picked = window.panel.Pick(button.worldBound.center);
	while (picked != null && picked != button) picked = picked.parent;
	if (picked == null) blocked.Add(nameOf(button));
}
VisualElement close = window.Q("MenuClose");
NavigationMoveEvent.Direction[] directions = { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right };
List<VisualElement> actions = buttons.Where(button => button.ClassListContains("wm-hsm-action--primary") || button.ClassListContains("wm-hsm-action--sub")).ToList();
List<string> names = buttons.Select(nameOf).ToList();
HashSet<VisualElement> reached = new HashSet<VisualElement> { start };
System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
string unfinished = "";
System.Func<VisualElement, NavigationMoveEvent.Direction, VisualElement> step = (from, direction) =>
{
	if (watch.ElapsedMilliseconds > 25000) { unfinished = " UNFINISHED"; return null; }
	if (window.focusController.focusedElement != from) from.Focus();
	send(from, direction);
	return window.focusController.focusedElement as VisualElement;
};
System.Action<List<VisualElement>> walk = allowed =>
{
	Queue<VisualElement> queue = new Queue<VisualElement>();
	HashSet<VisualElement> visited = new HashSet<VisualElement>();
	foreach (VisualElement seed in allowed.Where(reached.Contains)) { queue.Enqueue(seed); visited.Add(seed); }
	while (queue.Count > 0)
	{
		VisualElement current = queue.Dequeue();
		foreach (NavigationMoveEvent.Direction direction in directions)
		{
			VisualElement next = step(current, direction);
			if (next == null) continue;
			reached.Add(next);
			if (allowed.Contains(next) && visited.Add(next)) queue.Enqueue(next);
		}
	}
};
// 1. The actions of the first row, while they are laid out. 2. All rows. 3. Tabs, because they rebuild the list
VisualElement action = step(start, NavigationMoveEvent.Direction.Right);
if (action != null) reached.Add(action);
walk(actions);
reached.RemoveWhere(element => element is HomesteadListItem && element != start);
if (items.Count > 0)
{
	reached.Add(step(items[0], NavigationMoveEvent.Direction.Up));
	reached.Add(step(items[0], NavigationMoveEvent.Direction.Left));
	bool isGrid = items.Count > 1 && Mathf.Abs(items[0].worldBound.yMin - items[1].worldBound.yMin) < 1f;
	VisualElement line = items[0];
	for (int i = 0; i < items.Count && line != null; i++)
	{
		VisualElement cell = line;
		for (int j = 0; j < items.Count && isGrid; j++)
		{
			cell = step(cell, NavigationMoveEvent.Direction.Right);
			if (cell is HomesteadListItem == false || reached.Add(cell) == false) break;
		}
		VisualElement below = step(line, NavigationMoveEvent.Direction.Down);
		line = below is HomesteadListItem && reached.Add(below) ? below : null;
	}
}
reached.Add(step(close, NavigationMoveEvent.Direction.Left));
if (tabs.Count > 0 && reached.Contains(tabs[activeTab()]))
{
	for (int i = 0; i < tabs.Count; i++) reached.Add(step(tabs[activeTab()], NavigationMoveEvent.Direction.Up));
	for (int i = 0; i < tabs.Count; i++) reached.Add(step(tabs[activeTab()], NavigationMoveEvent.Direction.Down));
	for (int i = 0; i < tabs.Count && activeTab() != wantedTab; i++) step(tabs[activeTab()], NavigationMoveEvent.Direction.Up);
}
return "SHOWN " + state + unfinished + " ms=" + watch.ElapsedMilliseconds + " buttons=" + buttons.Count + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", names.Where((name, index) => reached.Contains(buttons[index]) == false).ToArray()) + "]";
