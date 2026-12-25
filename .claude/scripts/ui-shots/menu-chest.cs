using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the full-screen chest window. __ARG__ = open | hold (pick a bag item up, point at an empty chest cell) | check | close.
// Puts one test chest building in the current stage when there is none, and fills it and the bag.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
const int CHEST_BUILDING_ID = 4005;
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || UIManager.Instance == null || BuildManager.Instance == null) return "WAIT no world";
MenuWindow window = uiRoot.WindowsLayer.Children().OfType<MenuWindow>().FirstOrDefault(candidate => candidate.WindowId == "ChestStorage");
if (action == "close") { if (window != null) window.Close(); return "SHOWN closed"; }
ChestStorage chest = Object.FindAnyObjectByType<ChestStorage>();
if (chest == null)
{
	WorldStage stage = StageManager.Instance.CurStage as WorldStage;
	if (stage == null) return "WAIT no world stage";
	Vector3 near = PlayerProvider.Instance.CurrentObject.transform.position;
	WitchMendokusai.Numerics.Vector3Int cell = new WitchMendokusai.Numerics.Vector3Int(Mathf.RoundToInt(near.x) + 3, Mathf.RoundToInt(near.y), Mathf.RoundToInt(near.z));
	stage.GridData.AddBuildingAt(cell, new BuildingInstanceData(CHEST_BUILDING_ID));
	typeof(BuildManager).GetMethod("SpawnBuildingObject", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(BuildManager.Instance, new object[] { cell, stage.GridData.BuildingData[cell] });
	// The shared world never heard of this chest and would remove it; keep it pending for the whole session.
	object reconciler = typeof(BuildManager).GetField("reconciler", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(BuildManager.Instance);
	reconciler.GetType().GetMethod("Predicted").Invoke(reconciler, new object[] { cell, Time.time + 1000000f });
	return "WAIT chest placed";
}
Inventory bag = SOManager.Instance.ItemInventory;
System.Action<Inventory, int, int> give = (inventory, id, amount) => { if (HoldingManager.Instance.IsHolding == false && inventory.CountByID(id) == 0) inventory.Add(SOHelper.GetItemData(id), amount); };
int[,] chestItems = { { 0, 240 }, { 1, 86 }, { 29, 312 }, { 15, 60 }, { 62, 18 }, { 91, 45 }, { 93, 7 }, { 89, 33 }, { 36, 9 }, { 20000003, 1 }, { 20000012, 1 } };
int[,] bagItems = { { 2, 173 }, { 4, 64 }, { 5, 38 }, { 30, 21 }, { 19, 3 }, { 25, 2 }, { 21, 5 }, { 48, 4 }, { 87, 12 }, { 75, 9 }, { 92, 27 }, { 67, 2 }, { 69, 6 }, { 90, 14 }, { 10001000, 8 }, { 10002001, 5 }, { 10000002, 11 }, { 20000000, 1 }, { 20000013, 1 }, { 20000009, 1 } };
for (int i = 0; i < chestItems.GetLength(0); i++) give(chest.Inventory, chestItems[i, 0], chestItems[i, 1]);
for (int i = 0; i < bagItems.GetLength(0); i++) give(bag, bagItems[i, 0], bagItems[i, 1]);
if (window == null || window.IsOpen == false) { chest.OnInteract(); return "WAIT opening"; }
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<ItemSlot> slots = window.Query<ItemSlot>().ToList();
HoldingManager holding = HoldingManager.Instance;
if (action == "hold" && holding.IsHolding == false)
{
	ItemSlot source = slots.First(slot => slot.Inventory == bag && slot.Index == 3);
	source.Focus();
	holding.HandleSlotClick(source, bag, 0, 1);
	slots.First(slot => slot.Inventory != bag && slot.Index == 23).Focus();
}
string state = "slots=" + slots.Count + " held=" + holding.IsHolding + " first=" + slots[0].worldBound + " last=" + slots[slots.Count - 1].worldBound + " saved=" + chest.GetComponentInParent<BuildingObject>().SaveData.RuntimeData.Length;
if (action != "check") return "SHOWN " + state;
List<VisualElement> buttons = window.Query<VisualElement>(className: WMWindow.NAV_CLASS).ToList().Where(element => element.worldBound.width > 0f).ToList();
int blocked = 0;
foreach (VisualElement button in buttons)
{
	VisualElement picked = window.panel.Pick(button.worldBound.center);
	while (picked != null && picked != button) picked = picked.parent;
	if (picked == null) blocked++;
}
HashSet<VisualElement> reached = new HashSet<VisualElement> { slots[0] };
Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(slots[0]);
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
slots[0].Focus();
return "SHOWN " + state + " buttons=" + buttons.Count + " blocked=" + blocked + " unreached=" + buttons.Count(button => reached.Contains(button) == false);
