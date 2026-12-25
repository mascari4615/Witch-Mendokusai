using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the dungeon entrance window. __ARG__ = open (two release dungeons) | one | many (every dungeon twice) | plain (dungeon without key art) | dungeon id | constraints (second layer, half on) | full (second layer, every family at its top level) | ask (unsaved confirm) | check | close.
// check looks at the selected dungeon only: open it by id first for another one.
// Close the window between scenarios. Never enters a dungeon and never saves. constraints, full, ask and check unlock every constraint in memory until the window is opened again. Run in a throwaway play session.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
if (UIRoot.Instance == null || UIManager.Instance == null) return "WAIT no world";
UINPC npc = UIManager.Instance.NPC;
if (action == "close") { npc.ClosePanel(); return "SHOWN closed"; }
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
DungeonEntrancePanel panel = npc.Panels[NPCPanelType.DungeonEntrance] as DungeonEntrancePanel;
MenuWindow window = (MenuWindow)typeof(MenuWindowPanel).GetProperty("Window", hidden).GetValue(panel);
DungeonConstraintLayer layer = (DungeonConstraintLayer)typeof(DungeonEntrancePanel).GetField("constraintLayer", hidden).GetValue(panel);
if (window.IsOpen == false)
{
	List<Dungeon> all = SOManager.Instance.DataSOs[typeof(Dungeon)].Values.Cast<Dungeon>().OrderBy(dungeon => dungeon.ID).ToList();
	int id;
	List<Dungeon> shown = int.TryParse(action, out id) ? all.Where(dungeon => dungeon.ID == id).ToList()
		: action == "open" ? all.Where(dungeon => dungeon.ID == 0 || dungeon.ID == 9019).ToList()
		: action == "plain" ? all.Where(dungeon => dungeon.ID == 9019).ToList()
		: action == "many" ? all.Concat(all).ToList()
		: all.Where(dungeon => dungeon.ID == 0).ToList();
	if (shown.Count == 0) return "SHOWN no such dungeon";
	typeof(DungeonEntrancePanel).GetField("dungeons", hidden).SetValue(panel, shown);
	npc.SetPanel(NPCPanelType.DungeonEntrance);
	return "WAIT opening";
}
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";

List<DungeonEntranceRow> rows = window.Query<DungeonEntranceRow>().ToList();
DungeonEntranceRow selected = (DungeonEntranceRow)typeof(DungeonEntrancePanel).GetProperty("SelectedRow", hidden).GetValue(panel);
System.Action openLayer = () =>
{
	Dungeon dungeon = selected.Dungeon;
	foreach (DungeonConstraint constraint in dungeon.Constraints) dungeon.UnlockedConstraints.Add(constraint.ID);
	typeof(DungeonEntrancePanel).GetMethod("OpenConstraints", hidden).Invoke(panel, null);
};
if (action == "constraints" || action == "full" || action == "ask")
{
	UIConfirmDialog dialog = window.Q<UIConfirmDialog>();
	if (layer.IsOpen == false)
	{
		openLayer();
		MethodInfo toggle = typeof(DungeonConstraintLayer).GetMethod("Toggle", hidden);
		List<DungeonConstraintCell> tops = layer.Query<DungeonConstraintCell>().ToList().GroupBy(cell => cell.Constraint.FamilyKey).Select(family => family.Last()).ToList();
		for (int i = 0; i < tops.Count; i += action == "full" ? 1 : 2)
			toggle.Invoke(layer, new object[] { tops[i] });
		return "WAIT layer";
	}
	if (action == "ask" && dialog.IsOpen == false) { layer.RequestClose(); return "WAIT ask"; }
	return "SHOWN layer cells=" + layer.Query<DungeonConstraintCell>().ToList().Count + " ask=" + dialog.IsOpen;
}

DungeonFoeStrip foes = window.Q<DungeonFoeStrip>();
string state = "dungeons=" + rows.Count + " foes=" + foes.Tiles.Count + " foeScroll=" + foes.Q<ScrollView>().horizontalScroller.highValue;
if (action != "check") return "SHOWN " + state;

System.Func<VisualElement, string> nameOf = element => element.GetType().Name + ":" + string.Join(" ", element.GetClasses().Where(name => name.StartsWith("wm-entrance") || name.StartsWith("wm-constraints") || name.StartsWith("wm-menu-close")).ToArray());
System.Func<VisualElement, bool> isShown = element =>
{
	if (element.enabledInHierarchy == false || element.worldBound.width <= 0f) return false;
	for (VisualElement parent = element; parent != null; parent = parent.parent)
		if (parent.resolvedStyle.display == DisplayStyle.None || parent.resolvedStyle.visibility == Visibility.Hidden) return false;
	return true;
};
MethodInfo step = typeof(DungeonEntrancePanel).GetMethod("Step", hidden);
System.Func<VisualElement, string> walk = start =>
{
	List<VisualElement> buttons = window.Query<VisualElement>(className: WMWindow.NAV_CLASS).ToList().Where(isShown).ToList();
	List<string> blocked = new List<string>();
	foreach (VisualElement button in buttons)
	{
		// scroll each one into view first: a cell outside its list cannot be clicked anyway
		ScrollView scroll = button.GetFirstAncestorOfType<ScrollView>();
		if (scroll != null) scroll.ScrollTo(button);
		VisualElement top = window.panel.Pick(button.worldBound.center);
		VisualElement picked = top;
		while (picked != null && picked != button) picked = picked.parent;
		if (picked == null) blocked.Add(nameOf(button) + " by " + (top == null ? "nothing" : nameOf(top)));
	}
	HashSet<VisualElement> reached = new HashSet<VisualElement> { start };
	Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(start);
	while (queue.Count > 0)
	{
		VisualElement current = queue.Dequeue();
		foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right })
		{
			current.Focus();
			// focusing another dungeon rebuilds the detail cells, which have no layout until the next frame. Count the row, do not go in
			DungeonEntranceRow other = step.Invoke(panel, new object[] { current, direction }) as DungeonEntranceRow;
			if (other != null && other != selected) { reached.Add(other); continue; }
			using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = current; current.SendEvent(evt); }
			VisualElement next = window.focusController.focusedElement as VisualElement;
			if (next != null && reached.Add(next)) queue.Enqueue(next);
		}
	}
	start.Focus();
	Rect screen = window.worldBound;
	int outside = window.Query<Label>().ToList().Where(isShown).Count(label => label.GetFirstAncestorOfType<ScrollView>() == null && (label.worldBound.xMax > screen.xMax + 1f || label.worldBound.yMax > screen.yMax + 1f));
	return "buttons=" + buttons.Count + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", buttons.Where(button => reached.Contains(button) == false).Select(nameOf).ToArray()) + "] outside=" + outside;
};
// Real key events from the first foe to the last and back. Each one must take focus and sit fully inside the row
System.Func<string> walkFoes = () =>
{
	if (foes.Tiles.Count == 0) return " foeKeys=none";
	Rect view = foes.Q<ScrollView>().contentViewport.worldBound;
	List<int> missed = new List<int>();
	foes.Tiles[0].Focus();
	for (int i = 1; i < foes.Tiles.Count * 2 - 1; i++)
	{
		bool isBack = i >= foes.Tiles.Count;
		int index = isBack ? foes.Tiles.Count * 2 - 2 - i : i;
		VisualElement from = window.focusController.focusedElement as VisualElement;
		using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(isBack ? NavigationMoveEvent.Direction.Left : NavigationMoveEvent.Direction.Right)) { evt.target = from; from.SendEvent(evt); }
		VisualElement tile = foes.Tiles[index];
		Rect bound = tile.worldBound;
		if (window.focusController.focusedElement != tile || bound.xMin < view.xMin - 1f || bound.xMax > view.xMax + 1f || bound.yMin < view.yMin - 1f || bound.yMax > view.yMax + 1f) missed.Add(index);
	}
	selected.Focus();
	return " foeKeys=" + foes.Tiles.Count + " missed=[" + string.Join(",", missed.Distinct().ToArray()) + "]";
};
if (layer.IsOpen == false)
{
	SessionState.SetString("menu-entrance", walk(selected) + walkFoes());
	openLayer();
	return "WAIT layer";
}
DungeonConstraintCell first = layer.Query<DungeonConstraintCell>().First();
if (first.worldBound.width <= 0f) return "WAIT layout";
string second = walk(first);
layer.RequestClose();
return "SHOWN " + state + " main: " + SessionState.GetString("menu-entrance", "") + " layer: " + second;
