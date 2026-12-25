using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the full-screen doll window. __ARG__ = open (the current doll) | other (another doll, switch button enabled) | small (a doll without a big picture) | pick (choose equipment) | check (picker closed) | checkpick (picker open) | close.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || UIManager.Instance == null || PlayerProvider.Instance.HasPlayer == false) return "WAIT no world";
MenuWindow window = uiRoot.WindowsLayer.Children().OfType<MenuWindow>().FirstOrDefault(candidate => candidate.WindowId == "Doll");
if (window == null) return "WAIT no window";
if (action == "close") { window.Close(); return "SHOWN closed"; }
Inventory bag = SOManager.Instance.ItemInventory;
foreach (int id in new[] { 20000000, 20000013, 20000009 })
	if (HoldingManager.Instance.IsHolding == false && bag.CountByID(id) == 0) bag.Add(SOHelper.GetItemData(id), 1);
if (window.IsOpen == false) { UIManager.Instance.Dolls.Open(); return "WAIT opening"; }
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
int currentId = DataManager.Instance.CurDollID;
List<DollEntry> entries = window.Query<DollEntry>().ToList();
VisualElement target = action == "other" ? entries.First(entry => entry.Doll.ID != currentId)
	: action == "small" ? entries.First(entry => entry.Doll.Illustration == null)
	: entries.First(entry => entry.Doll.ID == currentId);
DollDetail detail = window.Q<DollDetail>();
DollEquipmentPicker picker = window.Q<DollEquipmentPicker>();
bool wantsPicker = action == "pick" || action == "checkpick";
bool isPicking = window.ClassListContains("wm-menu-doll--picking");
if (wantsPicker && isPicking == false)
{
	target.Focus();
	typeof(DollView).GetMethod("TogglePicker", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(UIManager.Instance.Dolls, new object[] { detail.EquipmentGrid.Slots[0] });
	return "WAIT picker opening";
}
if (wantsPicker == false && isPicking)
{
	typeof(DollView).GetMethod("ClosePicker", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(UIManager.Instance.Dolls, new object[] { false });
	return "WAIT picker closing";
}
if (wantsPicker) target = picker.FirstTarget();
target.Focus();
string state = "dolls=" + entries.Count + " selected=" + entries.First(entry => entry.ClassListContains(MenuWindow.ROW_SELECTED_CLASS)).Doll.ID + " current=" + currentId + " equipment=" + detail.EquipmentGrid.worldBound + " stats=" + detail.Stats.worldBound;
if (action != "check" && action != "checkpick") return "SHOWN " + state;
System.Func<VisualElement, string> nameOf = element => element == null ? "null" : string.Join(" ", element.Query<Label>().ToList().Select(label => label.text).ToArray());
// A closed panel keeps the last layout of its cells, so every ancestor has to be displayed.
System.Func<VisualElement, bool> isDisplayed = element =>
{
	for (VisualElement current = element; current != null; current = current.parent)
		if (current.resolvedStyle.display == DisplayStyle.None) return false;
	return true;
};
// While picking, the list is one step away but another doll closes the picker, so the list is not walked.
List<VisualElement> buttons = window.Query<VisualElement>(className: WMWindow.NAV_CLASS).ToList().Where(element => element.enabledInHierarchy && isDisplayed(element) && element.worldBound.width > 0f && (wantsPicker == false || picker.Contains(element) || detail.EquipmentGrid.Contains(element))).ToList();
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
		if (next != null && reached.Add(next) && (wantsPicker == false || next is DollEntry == false)) queue.Enqueue(next);
	}
}
target.Focus();
string hidden = string.Join(",", reached.Where(element => isDisplayed(element) == false).Select(nameOf).ToArray());
bool isStillPicking = window.ClassListContains("wm-menu-doll--picking");
return "SHOWN " + state + " buttons=" + buttons.Count + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", buttons.Where(button => reached.Contains(button) == false).Select(nameOf).ToArray()) + "] hiddenReached=[" + hidden + "] picking=" + isStillPicking;
