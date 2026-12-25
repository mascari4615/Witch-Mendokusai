using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the crafting windows. __ARG__ = table | anvil | furnace | short (anvil, no ingredients) | win | lose (anvil verdict) | empty (anvil, nothing learned) | all (table, every craft recipe) | check | checkanvil | close.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || UIManager.Instance == null) return "WAIT no world";
UINPC npc = UIManager.Instance.NPC;
if (action == "close") { npc.ClosePanel(); return "SHOWN closed"; }
NPCPanelType type = action == "furnace" ? NPCPanelType.Furnace : action == "table" || action == "all" || action == "check" ? NPCPanelType.CraftingTable : NPCPanelType.Anvil;
CraftPanel panel = npc.Panels[type] as CraftPanel;
MenuWindow window = (MenuWindow)typeof(MenuWindowPanel).GetProperty("Window", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(panel);
Inventory bag = SOManager.Instance.ItemInventory;
Dictionary<int, bool> unlocked = DataManager.Instance.IsRecipeUnlocked;
List<ItemData> withRecipe = SOManager.Instance.DataSOs[typeof(ItemData)].Values.Cast<ItemData>().Where(item => item.Recipes.Count > 0).ToList();
if (window.IsOpen == false)
{
	foreach (ItemData item in withRecipe) unlocked[item.ID] = action != "empty";
	foreach (ItemData item in withRecipe)
		foreach (ItemInfo need in new CraftOption(item).Ingredients)
		{
			int owned = bag.CountByID(need.ItemData.ID);
			if (action == "short") bag.Consume(need.ItemData.ID, owned);
			else if (owned < 1 && bag.Data.Count(item => item == null) > 6) bag.Add(need.ItemData, need.ItemData.MaxAmount == 1 ? 1 : 12);
		}
	npc.SetPanel(type);
	return "WAIT opening";
}
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<CraftRow> rows = window.Query<CraftRow>().ToList();
CraftRow target = rows.Count > 0 ? rows[0] : null;
if (action == "win" || action == "lose")
{
	target.Focus();
	CraftDetail detail = window.Q<CraftDetail>();
	detail.ShowVerdict(target.Option, detail.ActionButton.Q<Label>().text, action == "win");
}
else if (target != null) target.Focus();
string state = "rows=" + rows.Count + " blockedRows=" + rows.Count(row => row.ClassListContains("wm-craft-row--blocked")) + " longestName=" + (rows.Count > 0 ? rows.OrderByDescending(row => row.Option.Result.Name.Length).First().Option.Result.Name : "-") + " bag=" + bag.Data.Count(item => item != null);
if (action.StartsWith("check") == false) return "SHOWN " + state;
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
