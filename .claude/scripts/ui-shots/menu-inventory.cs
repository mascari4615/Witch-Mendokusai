using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the full-screen bag. __ARG__ = open | many (every cell filled) | long (the longest description) | empty (a filter with no item) | hold | check | close.
// Items are added to the test save, never removed.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || UIManager.Instance == null) return "WAIT no world";
MenuWindow window = uiRoot.WindowsLayer.Children().OfType<MenuWindow>().FirstOrDefault(candidate => candidate.WindowId == "Inventory");
if (window == null) return "WAIT no window";
if (action == "close") { window.Close(); return "SHOWN closed"; }
const int LONG_ITEM_ID = 20000070;
Inventory bag = SOManager.Instance.ItemInventory;
HoldingManager holding = HoldingManager.Instance;
System.Action<int, int> give = (id, amount) => { if (holding.IsHolding == false && bag.CountByID(id) == 0) bag.Add(SOHelper.GetItemData(id), amount); };
int[,] items = { { 2, 173 }, { 4, 64 }, { 5, 38 }, { 30, 21 }, { 19, 3 }, { 25, 2 }, { 21, 5 }, { 48, 4 }, { 87, 12 }, { 75, 9 }, { 10001000, 8 }, { 10002001, 5 }, { 10000002, 11 }, { 20000000, 1 }, { 20000013, 1 }, { 20000009, 1 } };
if (action == "long") give(LONG_ITEM_ID, 1);
for (int i = 0; i < items.GetLength(0); i++) give(items[i, 0], items[i, 1]);
if (action == "many")
{
	foreach (ItemData item in SOManager.Instance.DataSOs[typeof(ItemData)].Values.Cast<ItemData>().Where(item => item.Sprite != null).OrderBy(item => item.ID).ToList())
		if (bag.Data.Contains(null)) give(item.ID, 1);
}
if (window.IsOpen == false) { window.Open(); return "WAIT opening"; }
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
MenuItemGrid grid = window.Query<MenuItemGrid>().ToList().First(candidate => candidate.Slots[0].Inventory == bag);
InventoryFilterBar filters = window.Q<InventoryFilterBar>();
MethodInfo select = typeof(InventoryFilterBar).GetMethod("Select", BindingFlags.Instance | BindingFlags.NonPublic);
if (action == "empty")
{
	foreach (ItemType type in new[] { ItemType.Aspects, ItemType.Potion, ItemType.Equipment, ItemType.Loot })
	{
		select.Invoke(filters, new object[] { type });
		if (grid.CountItems() == 0) break;
	}
}
else select.Invoke(filters, new object[] { ItemType.None });
ItemSlot target = action == "long" ? grid.Slots.First(slot => slot.Item != null && slot.Item.Data.ID == LONG_ITEM_ID) : grid.FirstCell();
target.Focus();
if (action == "hold" && holding.IsHolding == false)
{
	ItemSlot source = grid.Slots.First(slot => slot.Item != null);
	source.Focus();
	holding.HandleSlotClick(source, bag, 0, 1);
	target = grid.Slots.FirstOrDefault(slot => slot.Item == null && slot != source) ?? grid.Slots[1];
	target.Focus();
}
string state = "items=" + grid.CountItems() + "/" + bag.Capacity + " filter=" + filters.Current + " held=" + holding.IsHolding + " first=" + grid.FirstCell().worldBound + " last=" + grid.Slots[grid.Slots.Count - 1].worldBound;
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
