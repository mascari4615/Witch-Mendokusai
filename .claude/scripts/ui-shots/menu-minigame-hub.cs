using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the simulation console (UIMinigameHubToolkit) of Timeto (NPC id 7). __ARG__ = open | last | check | close.
// Needs the stage where Timeto stands (home). No save change unless the start button is pressed (play count, mode change).
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
if (UIManager.Instance == null) return "WAIT no world";
UINPC npc = UIManager.Instance.NPC;
if (action == "close") { npc.ClosePanel(); return "SHOWN closed"; }
UIMinigameHubToolkit panel = (UIMinigameHubToolkit)npc.Panels[NPCPanelType.Hub];
MenuWindow window = (MenuWindow)typeof(MenuWindowPanel).GetProperty("Window", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(panel);
if (window.IsOpen == false)
{
	NPCObject timeto = Object.FindObjectsByType<NPCObject>(FindObjectsInactive.Include).FirstOrDefault(candidate => candidate.Data != null && candidate.Data.ID == 7);
	if (timeto == null) return "NO TIMETO in this stage";
	npc.SetPanel(NPCPanelType.Hub, timeto);
	return "WAIT opening";
}
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<VisualElement> rows = window.Query<VisualElement>(className: "wm-menu-row").ToList();
VisualElement start = rows.Count == 0 ? window.Q("MenuClose") : action == "last" ? rows[rows.Count - 1] : rows[0];
start.Focus();
if (action != "check") return "SHOWN rows=" + rows.Count;
List<VisualElement> buttons = window.CollectNavigable();
System.Func<VisualElement, string> nameOf = element => string.Join(" ", element.Query<Label>().ToList().Select(label => label.text).ToArray());
HashSet<VisualElement> reached = new HashSet<VisualElement> { start };
Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(start);
while (queue.Count > 0)
{
	VisualElement current = queue.Dequeue();
	foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right })
	{
		current.Focus();
		using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = current; current.SendEvent(evt); }
		VisualElement next = window.focusController.focusedElement as VisualElement;
		if (next != null && reached.Add(next)) queue.Enqueue(next);
	}
}
start.Focus();
List<string> blocked = buttons.Where(button => { VisualElement picked = window.panel.Pick(button.worldBound.center); while (picked != null && picked != button) picked = picked.parent; return picked == null; }).Select(nameOf).ToList();
return "SHOWN rows=" + rows.Count + " buttons=" + buttons.Count + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", buttons.Where(button => reached.Contains(button) == false).Select(nameOf).ToArray()) + "]";
