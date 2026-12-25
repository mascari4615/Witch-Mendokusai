using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the shop window. __ARG__ = open (nothing added) | cart (buy and sell added) | sell (sell tab) | poor (3 nyang) | full (bag full, pay blocked) | many (free dev shop, more items than cart slots) | check | close.
// Nyang and the bag are changed for the picture, nothing is paid or saved. Run in a throwaway play session.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || UIManager.Instance == null) return "WAIT no world";
UINPC npc = UIManager.Instance.NPC;
if (action == "close") { npc.ClosePanel(); return "SHOWN closed"; }
ShopPanel panel = npc.Panels[NPCPanelType.Shop] as ShopPanel;
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
MenuWindow window = (MenuWindow)typeof(MenuWindowPanel).GetProperty("Window", hidden).GetValue(panel);
Inventory bag = SOManager.Instance.ItemInventory;
if (window.IsOpen == false)
{
	bool isDev = action == "many";
	NPCObject seller = Object.FindObjectsByType<NPCObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(other => other.Data != null && other.Data.ItemDataBuffers != null && other.Data.ItemDataBuffers.Count > 0 && other.Data.IsShopFree == isDev);
	if (seller == null) return "SHOWN no seller in this world, free=" + isDev;
	List<ItemData> stackable = SOManager.Instance.DataSOs[typeof(ItemData)].Values.Cast<ItemData>().Where(item => item.MaxAmount > 1).OrderBy(item => item.ID).ToList();
	foreach (ItemData item in stackable.Take(4))
		if (bag.CountByID(item.ID) == 0) bag.Add(item, 6);
	ItemData single = seller.Data.ItemDataBuffers[0].InitItems.FirstOrDefault(item => item.MaxAmount == 1);
	if (action == "full" && single != null) bag.Add(single, bag.Capacity);
	DataManager.Instance.GameStat[GameStatType.NYANG] = action == "poor" ? 3 : 240;
	npc.SetPanel(NPCPanelType.Shop, seller);
	return "WAIT opening";
}
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
System.Func<string, object[], object> call = (method, arguments) => typeof(ShopPanel).GetMethod(method, hidden).Invoke(panel, arguments);
ShopCart cart = (ShopCart)typeof(ShopPanel).GetField("cart", hidden).GetValue(panel);
List<ShopCell> cells = window.Query<ShopCell>().ToList();
ShopCell target = cells[0];
if (action == "sell")
{
	call("ShowCategory", new object[] { ShopCategory.Sell });
	target = window.Query<ShopCell>().ToList()[0];
	call("SetAmount", new object[] { 2 });
}
else if (action == "cart" || action == "check")
{
	call("ShowCategory", new object[] { ShopCategory.Sell });
	call("SetAmount", new object[] { 3 });
	call("ShowCategory", new object[] { ShopCategory.All });
	cells = window.Query<ShopCell>().ToList();
	target = cells.FirstOrDefault(cell => cell.Item.MaxAmount > 1 && cell.Item.PurchasePrice > 0 && cell.Item.PurchasePrice <= 80) ?? cells[0];
	call("Select", new object[] { target.Item });
	call("SetAmount", new object[] { 2 });
}
else if (action == "full")
{
	target = cells.FirstOrDefault(cell => cell.Item.MaxAmount == 1 && cell.Item.PurchasePrice <= 240) ?? cells[0];
	call("Select", new object[] { target.Item });
	call("SetAmount", new object[] { 1 });
}
else if (action == "many")
{
	foreach (ShopCell cell in cells.Take(9))
	{
		call("Select", new object[] { cell.Item });
		call("SetAmount", new object[] { cell.Item.MaxAmount == 1 ? 1 : 12 });
	}
	call("Select", new object[] { target.Item });
}
target.Focus();
string state = "cells=" + window.Query<ShopCell>().ToList().Count + " selected=" + target.Item.Name + " lines=" + cart.Lines.Count + " net=" + cart.Net + " bag=" + bag.Data.Count(item => item != null) + " pay=" + window.Q<ShopCartView>().PayButton.enabledSelf;
if (action != "check") return "SHOWN " + state;

System.Func<VisualElement, string> nameOf = element => element == null ? "null" : element is ShopCell ? ((ShopCell)element).Item.Name : string.Join(" ", element.GetClasses().Where(name => name.StartsWith("wm-shop") || name.StartsWith("wm-menu-close")).ToArray()) + " " + string.Join(" ", element.Query<Label>().ToList().Select(label => label.text).ToArray());
System.Action<VisualElement, NavigationMoveEvent.Direction> press = (element, direction) =>
{
	using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = element; element.SendEvent(evt); }
};
System.Func<VisualElement> focused = () => window.focusController.focusedElement as VisualElement;
System.Func<VisualElement, bool> isShown = element =>
{
	if (element.enabledInHierarchy == false || element.worldBound.width <= 0f) return false;
	for (VisualElement parent = element; parent != null; parent = parent.parent)
		if (parent.resolvedStyle.display == DisplayStyle.None) return false;
	return true;
};
List<VisualElement> buttons = window.Query<VisualElement>(className: WMWindow.NAV_CLASS).ToList().Where(isShown).ToList();
List<string> blocked = new List<string>();
Rect view = window.Q<ScrollView>().worldBound;
foreach (VisualElement button in buttons)
{
	if (button is ShopCell && view.Contains(button.worldBound.center) == false) continue;
	VisualElement picked = window.panel.Pick(button.worldBound.center);
	while (picked != null && picked != button) picked = picked.parent;
	if (picked == null) blocked.Add(nameOf(button));
}
HashSet<VisualElement> reached = new HashSet<VisualElement> { target };
Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(target);
while (queue.Count > 0)
{
	VisualElement current = queue.Dequeue();
	bool isTab = current.ClassListContains("wm-menu-tab");
	foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right })
	{
		// tabs change the goods, walked separately below
		if (isTab && (direction == NavigationMoveEvent.Direction.Up || direction == NavigationMoveEvent.Direction.Down)) continue;
		if (current is ShopCell == false) call("Select", new object[] { target.Item });
		current.Focus();
		press(current, direction);
		VisualElement next = focused();
		if (next != null && reached.Add(next)) queue.Enqueue(next);
	}
}
VisualElement tab = window.Q<ShopCategoryBar>().ActiveButton;
tab.Focus();
for (int i = 0; i < 8; i++)
{
	reached.Add(focused());
	press(focused(), NavigationMoveEvent.Direction.Down);
}
call("ShowCategory", new object[] { ShopCategory.All });
window.Query<ShopCell>().ToList()[0].Focus();
return "SHOWN " + state + " buttons=" + buttons.Count + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", buttons.Where(button => reached.Contains(button) == false).Select(nameOf).ToArray()) + "]";
