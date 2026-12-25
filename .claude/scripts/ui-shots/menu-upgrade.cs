using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the permanent upgrade window. __ARG__ = open (mixed levels) | max | poor | zero | ask | check | close. Levels and nyang are set for the picture.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || UIManager.Instance == null) return "WAIT no world";
UINPC npc = UIManager.Instance.NPC;
if (action == "close") { npc.ClosePanel(); return "SHOWN closed"; }
UpgradePanel panel = npc.Panels[NPCPanelType.Upgrade] as UpgradePanel;
MenuWindow window = (MenuWindow)typeof(MenuWindowPanel).GetProperty("Window", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(panel);
if (window.IsOpen == false)
{
	int order = 0;
	foreach (UpgradeData upgrade in SOManager.Instance.DataSOs[typeof(UpgradeData)].Values.Cast<UpgradeData>().OrderBy(upgrade => upgrade.ID))
	{
		int level = action == "zero" ? 0 : order % 3 == 1 ? upgrade.MaxLevel : order % 3 == 0 ? Mathf.Min(2, upgrade.MaxLevel - 1) : 0;
		typeof(UpgradeData).GetProperty("CurLevel").SetValue(upgrade, level);
		order++;
	}
	DataManager.Instance.GameStat[GameStatType.NYANG] = action == "poor" || action == "zero" ? 40 : 4820;
	npc.SetPanel(NPCPanelType.Upgrade);
	return "WAIT opening";
}
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<UpgradeCell> cells = window.Query<UpgradeCell>().ToList();
UpgradeCell target = action == "max" ? cells.First(cell => cell.Upgrade.IsMaxLevel) : cells[0];
target.Focus();
if (action == "ask") typeof(UpgradePanel).GetMethod("Ask", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(panel, new object[] { true });
string state = "cells=" + cells.Count + " selected=" + target.Upgrade.DisplayName + " longest=" + cells.OrderByDescending(cell => cell.Upgrade.DisplayDescription.Length).First().Upgrade.DisplayName;
if (action != "check") return "SHOWN " + state;
System.Func<VisualElement, string> nameOf = element => element == null ? "null" : string.Join(" ", element.Query<Label>().ToList().Select(label => label.text).ToArray());
List<VisualElement> buttons = window.Query<VisualElement>(className: WMWindow.NAV_CLASS).ToList().Where(element => element.enabledInHierarchy && element.resolvedStyle.display != DisplayStyle.None && element.worldBound.width > 0f).ToList();
List<string> blocked = new List<string>();
foreach (VisualElement button in buttons)
{
	VisualElement picked = window.panel.Pick(button.worldBound.center);
	while (picked != null && picked != button) picked = picked.parent;
	if (picked == null) blocked.Add(nameOf(button));
}
HashSet<VisualElement> reached = new HashSet<VisualElement> { target };
Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(target);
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
target.Focus();
return "SHOWN " + state + " buttons=" + buttons.Count + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", buttons.Where(button => reached.Contains(button) == false).Select(nameOf).ToArray()) + "]";
