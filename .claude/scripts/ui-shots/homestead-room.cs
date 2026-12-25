using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the room decoration screen (UIRoomPanel). __ARG__ = open | empty | placed | buttons | check | close.
// open = spare furniture in the list, placed = first piece on the plan focused, buttons = the undo button focused, empty = the save as it is.
// check drives the arrow keys through the four focus zones (list, plan, buttons, close) and hit-tests the buttons.
// The window list is made on the first village visit, so the first call may load WS_6_Village.
// Side effects: gives one of every furniture to the loaded save, and placed adds nothing by itself (place a piece by hand first if none is there).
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
if (HomesteadManager.TryGetExistingInstance(out HomesteadManager manager) == false || manager.Sim == null) return "WAIT no homestead manager";
if (manager.Panels == null)
{
	DevContent.OverrideForTest(true, new[] { DevFeature.DevStages });
	if (StageManager.Instance.CurStage == null || StageManager.Instance.CurStage.name != "WS_6_Village")
		StageManager.Instance.LoadStage(AssetDatabase.LoadAssetAtPath<Stage>("Assets/_WitchMendokusai/Domain/World/Stage/0006_Village/WS_6_Village.asset"));
	return "WAIT the windows are made on the first village visit";
}
if (action == "close") { manager.Panels.ClosePanel(); return "SHOWN closed"; }
UIRoomPanel panel = (UIRoomPanel)manager.Panels.Panels[HomesteadPanelType.Room];
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
VisualElement view = (VisualElement)typeof(UIRoomPanel).GetField("view", hidden).GetValue(panel);
if (view == null || view.worldBound.width <= 0f || view.resolvedStyle.display == DisplayStyle.None)
{
	if (action != "empty") manager.Sim.DevGiveFurniture();
	manager.Panels.Show(HomesteadPanelType.Room);
	return "WAIT opening";
}
FieldInfo focusField = typeof(UIRoomPanel).GetField("focus", hidden);
System.Action<NavigationMoveEvent.Direction> move = direction =>
{
	using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = view; view.SendEvent(evt); }
};
System.Func<string> zone = () => focusField.GetValue(panel).ToString();
int placed = manager.Sim.State.Placed.Count;
if (action == "placed" && zone() == "Palette") move(NavigationMoveEvent.Direction.Right);
if (action == "buttons")
{
	for (int i = 0; i < 40 && zone() != "Buttons"; i++) move(zone() == "Palette" ? NavigationMoveEvent.Direction.Right : NavigationMoveEvent.Direction.Down);
}
string state = "placed=" + placed + " rows=" + view.Query(className: "wm-hs-room__row").ToList().Count + " zone=" + zone();
if (action != "check") return "SHOWN " + state;
// The arrow keys move a held piece instead of the focus
typeof(UIRoomPanel).GetMethod("Drop", hidden).Invoke(panel, null);
System.Collections.Generic.HashSet<string> zones = new System.Collections.Generic.HashSet<string>();
System.Random random = new System.Random(7);
NavigationMoveEvent.Direction[] directions = { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right };
for (int i = 0; i < 800; i++) { move(directions[random.Next(4)]); zones.Add(zone()); }
string blocked = string.Join(",", view.Query(className: "wm-hs-room__button").ToList().Concat(view.Query(className: "wm-menu-close").ToList()).Where(button =>
{
	VisualElement picked = view.panel.Pick(button.worldBound.center);
	while (picked != null && picked != button) picked = picked.parent;
	return picked == null;
}).Select(button => button.Q<Label>().text).ToArray());
return "SHOWN " + state + overlapsIn(view) + " zones=[" + string.Join(",", zones.ToArray()) + "] (want Palette,Plan if placed,Buttons,Close) blocked=[" + blocked + "]";
