using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
using WitchMendokusai.Net;
// A constellation already linked tonight shows no board.
// Scenario: the star watching screen (UIStarPanel). __ARG__ = night (a constellation to link) | day (nothing to see) | check | close.
// The window list is made on the first village visit, so the first call may load WS_6_Village.
// Side effects: night and check move the world clock of the loaded save forward to 21:00, day to 12:00. Linking all stars by hand records the constellation in the save.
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
VisualElement root = UIRoot.Instance.GetComponent<UIDocument>().rootVisualElement;
VisualElement window = root.Q(className: "wm-hs-star");
VisualElement close = window == null ? null : window.Q(className: "wm-menu-close");
bool wantsNight = action == "night" || action == "check";
if (manager.Sim.IsStarHour(manager.Hour) != wantsNight)
{
	// The clock follows the calendar of the world when there is one, so SkipTo alone is undone on the next tick
	int hour = wantsNight ? 21 : 12;
	if (WorldDoor.Current is LocalWorldLink link)
	{
		WorldCalendar calendar = link.World.Calendar;
		calendar.AdvanceMinutes((hour - calendar.Hour + calendar.HoursPerDay) % calendar.HoursPerDay * 60 - calendar.Minute);
		WorldClock.Instance.SyncWithWorld();
	}
	else WorldClock.Instance.SkipTo(hour);
	return "WAIT changing the hour, now " + manager.Hour;
}
if (close == null || close.worldBound.width <= 0f || manager.Panels.CurPanelType != HomesteadPanelType.Stars)
{
	manager.Panels.Show(HomesteadPanelType.Stars);
	return "WAIT opening";
}
List<VisualElement> stars = root.Query(className: "wm-hs-star__dot").ToList().Where(star => star.worldBound.width > 0f).ToList();
string state = "stars=" + stars.Count + " hour=" + manager.Hour;
if (action != "check") return "SHOWN " + state;
List<VisualElement> buttons = stars.Concat(new[] { close }).ToList();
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
		VisualElement next = close.focusController.focusedElement as VisualElement;
		if (next != null && reached.Add(next)) queue.Enqueue(next);
	}
}
int blocked = buttons.Count(button => { VisualElement picked = close.panel.Pick(button.worldBound.center); while (picked != null && picked != button) picked = picked.parent; return picked == null; });
return "SHOWN " + state + overlapsIn(window) + " buttons=" + buttons.Count + " blocked=" + blocked + " unreached=" + buttons.Count(button => reached.Contains(button) == false);
