using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the dungeon chest reward (menu-chest.cs is the storage chest). __ARG__ = one | three | five | evolution | nyang | reveal (five cards, returns during the reveal) | real (a picked-up chest through the real queue, closes by itself) | check | close.
// Side effects: enters dungeon 0 in Random mode when no dungeon is running, and cancels a level-up choice that is pending or open. All but "real" only draw: nothing is granted, but the choice queue counts one open chest and the game is paused until "close" or the confirm button ("real" grants cards). The first reveal ever raises the seen counter in the save.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
DungeonManager dungeon = DungeonManager.Instance;
if (dungeon == null || UIRoot.Instance == null) return "WAIT no world";
bool isTransitioning = (bool)typeof(DungeonManager).GetField("isTransitioning", hidden).GetValue(dungeon);
if (dungeon.IsDungeon == false)
{
	if (action == "close") return "SHOWN no dungeon";
	if (isTransitioning == false) dungeon.StartDungeon(SOHelper.GetDungeon(0), runMode: DungeonRunMode.Random, threatLevel: 0);
	return "WAIT entering dungeon";
}
if (isTransitioning) return "WAIT transition";
CardManager cards = Object.FindAnyObjectByType<CardManager>();
UIChestReward chest = Object.FindAnyObjectByType<UIChestReward>();
if (cards == null || chest == null || PlayerProvider.Instance.CurrentObject == null) return "WAIT no cards";
SurvivalChoiceQueue choices = (SurvivalChoiceQueue)typeof(CardManager).GetField("choiceQueue", hidden).GetValue(cards);
string shown = string.Join("+", UIRoot.Instance.ScreenLayer.Children().Where(child => child.resolvedStyle.display == DisplayStyle.Flex && child.worldBound.width > 0f).Select(child => string.IsNullOrEmpty(child.name) ? child.GetType().Name : child.name));
if (action == "close") { cards.CloseChest(); return "SHOWN closed"; }
if (action == "check" && chest.IsOpen == false) return "WAIT open it first";
// Another argument shows other cards: close first.
if (chest.IsOpen && action != "check" && SessionState.GetString("wm-shot-chest", "") != action) { cards.CloseChest(); return "WAIT closing the previous chest"; }
if (chest.IsOpen == false)
{
	if (choices.IsChestOpen) { cards.CloseChest(); return "WAIT closing a stale chest"; }
	if (cards.CurPanelType != CardPanelType.None || choices.PendingLevelUps > 0) { cards.CancelSelection(); return "WAIT closing the level-up choice"; }
	if (UIBossRelicChoice.IsOpen) { UIBossRelicChoice.Close(); return "WAIT closing the relic choice"; }
	if (shown.Contains("ChoiceScreen")) return "WAIT still visible " + shown;
	SessionState.SetString("wm-shot-chest", action);
	if (action == "real")
	{
		EventBusBridge.Publish(new ChestPickedUpEvent { Position = PlayerProvider.Instance.CurrentObject.transform.position });
		return "WAIT opening";
	}
	List<List<CardData>> buffers = (List<List<CardData>>)typeof(CardManager).GetField("cardDataBuffers", hidden).GetValue(cards);
	List<CardData> pool = buffers.SelectMany(buffer => buffer).Where(card => card != null).GroupBy(card => card.ID).Select(group => group.First()).OrderByDescending(card => card.Name.Length).ToList();
	if (pool.Count == 0) return "WAIT no card pool";
	int count = action == "one" || action == "nyang" ? 1 : action == "three" || action == "evolution" ? 3 : 5;
	List<ChestReward> rewards = new List<ChestReward>();
	for (int i = 0; i < count; i++)
	{
		if (action == "nyang" || (count == 5 && i == 4)) rewards.Add(new ChestReward { Nyang = 20 });
		else rewards.Add(new ChestReward { Card = pool[i % pool.Count], IsEvolution = action == "evolution" && i == 0 });
	}
	// An open chest in the queue and the pause keep a later level-up from opening on top.
	choices.AddChest();
	choices.TryOpenChest();
	TimeManager.Instance.Pause(cards.gameObject);
	EventBusBridge.Publish(new ChestOpenedEvent { Rewards = rewards, AutoCloseSeconds = 600f });
	return action == "reveal" ? "SHOWN screen=ChestRewardScreen revealing=" + chest.IsRevealing : "WAIT opening";
}
VisualElement root = UIRoot.Instance.ScreenLayer.Q("ChestRewardScreen");
if (chest.IsRevealing && action != "reveal") return "WAIT revealing";
List<VisualElement> slots = root.Query<VisualElement>(className: "wm-reward__slot").ToList();
Button close = root.Q<Button>(className: "wm-reward__close");
Rect whole = root.panel.visualTree.worldBound;
int outside = slots.Append(close).Count(element => element.worldBound.xMin < whole.xMin || element.worldBound.xMax > whole.xMax || element.worldBound.yMin < whole.yMin || element.worldBound.yMax > whole.yMax);
if (shown.Contains("ChoiceScreen")) return "WAIT covered by " + shown;
string state = "screen=" + shown + " cards=" + slots.Count + " first=" + slots[0].worldBound + " outside=" + outside + " revealing=" + chest.IsRevealing;
if (action != "check") return "SHOWN " + state;
VisualElement picked = root.panel.Pick(close.worldBound.center);
while (picked != null && picked != close) picked = picked.parent;
bool isStable = true;
foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right })
{
	close.Focus();
	using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = close; close.SendEvent(evt); }
	if (root.focusController.focusedElement != close) isStable = false;
}
return "SHOWN " + state + " clickable=" + (picked != null) + " keyboard=" + isStable;
