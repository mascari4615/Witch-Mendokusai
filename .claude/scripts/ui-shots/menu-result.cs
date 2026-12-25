using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the dungeon result window over the current scene. __ARG__ = win | lose | many (long values, 20 item kinds) | reveal (count-up running) | check | close.
// Side effects until close: a made-up result record replaces the last one and the dungeon item buffer is filled. Do not press the buttons: they really leave or restart. No run is needed.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
DungeonManager dungeon = DungeonManager.Instance;
UIDungeon group = Object.FindAnyObjectByType<UIDungeon>(FindObjectsInactive.Include);
if (dungeon == null || group == null || group.Panels.ContainsKey(DungeonPanelType.DungeonResult) == false) return "WAIT no world";
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
if (dungeon.IsDungeon) return "a run is going on, finish it first";
DungeonResultPanel panel = (DungeonResultPanel)group.Panels[DungeonPanelType.DungeonResult];
MenuWindow window = (MenuWindow)typeof(MenuWindowPanel).GetProperty("Window", hidden).GetValue(panel);
if (window == null) return "WAIT panel not built";
if (action == "close") { SOManager.Instance.DungeonItemBuffer.Clear(); window.userData = null; group.ClosePanel(); return "SHOWN closed"; }
// Asked for another state while open: close first, the next call opens it again. check keeps the open state.
if (action != "check" && window.IsOpen && (string)window.userData != action) { group.ClosePanel(); return "WAIT reopening"; }
if (window.IsOpen == false)
{
	window.userData = action == "check" ? "win" : action;
	bool isMany = action == "many";
	FieldInfo recorderField = typeof(DungeonManager).GetFields(hidden).First(field => field.FieldType == typeof(DungeonRecorder));
	object recorder = recorderField.GetValue(dungeon);
	if (recorder == null)
	{
		recorder = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(DungeonRecorder));
		recorderField.SetValue(dungeon, recorder);
	}
	DungeonRecord record = new DungeonRecord
	{
		PlayTime = System.TimeSpan.FromSeconds(isMany ? 4505 : 754),
		KillCount = isMany ? 128450 : 1482,
		Nyang = isMany ? 1234567 : 2480,
		Level = 23,
		IsCleared = action != "lose",
		NewRecords = isMany ? DungeonNewRecords.PlayTime | DungeonNewRecords.Kills | DungeonNewRecords.Nyang : action == "lose" ? DungeonNewRecords.None : DungeonNewRecords.PlayTime,
		EquipmentDamages = new EquipmentDamageSummary[0],
	};
	typeof(DungeonRecorder).GetProperty("ResultRecord").SetValue(recorder, record);
	ItemDataBuffer buffer = SOManager.Instance.DungeonItemBuffer;
	buffer.Clear();
	List<ItemData> items = SOManager.Instance.DataSOs[typeof(ItemData)].Values.OfType<ItemData>().Where(item => item is EquipmentData == false && item.Sprite != null).OrderBy(item => item.ID).Take(isMany ? 20 : action == "lose" ? 2 : 5).ToList();
	for (int i = 0; i < items.Count; i++)
		for (int count = 0; count < (isMany ? 100 + i : i + 1); count++) buffer.Add(items[i]);
	group.SetPanel(DungeonPanelType.DungeonResult);
	return action == "reveal" ? "SHOWN counting" : "WAIT opening";
}
if (action == "reveal") return "SHOWN counting";
if (panel.IsRevealing) { panel.FinishReveal(); return "WAIT settling"; }
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
System.Func<VisualElement, string> nameOf = element => string.Join(" ", element.Query<Label>().ToList().Select(label => label.text).ToArray());
VisualElement board = window.Q(null, "wm-result__board");
List<string> outside = window.Stage.Query<Label>().ToList().Where(label => label.text != "" && label.GetFirstAncestorOfType<ScrollView>() == null && window.worldBound.Contains(label.worldBound.min) == false).Select(label => label.text).ToList();
VisualElement first = window.Q(null, "wm-menu-action");
VisualElement lastCell = window.Query(null, "wm-result__cell--equipment").ToList().LastOrDefault();
string state = "cells=" + window.Query(null, "wm-result__cell").ToList().Count + " outside=[" + string.Join(",", outside.ToArray()) + "] gap=" + (lastCell == null ? "-" : (first.worldBound.yMin - lastCell.worldBound.yMax).ToString("0")) + " settle=500";
if (action != "check") return "SHOWN " + state;
List<VisualElement> buttons = window.Query<VisualElement>(className: WMWindow.NAV_CLASS).ToList().Where(element => element.enabledInHierarchy && element.resolvedStyle.display != DisplayStyle.None && element.worldBound.width > 0f).ToList();
List<string> blocked = new List<string>();
foreach (VisualElement button in buttons)
{
	VisualElement picked = window.panel.Pick(button.worldBound.center);
	while (picked != null && picked != button) picked = picked.parent;
	if (picked == null) blocked.Add(nameOf(button));
}
HashSet<VisualElement> reached = new HashSet<VisualElement> { first };
Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(first);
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
first.Focus();
return "SHOWN " + state + " buttons=" + buttons.Count + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", buttons.Where(button => reached.Contains(button) == false).Select(nameOf).ToArray()) + "]";
