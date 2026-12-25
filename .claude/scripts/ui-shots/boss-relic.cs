using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the boss relic choice. __ARG__ = open (first three relics) | last (the other three) | focus (second card) | check | close.
// Side effects: works in and out of a dungeon. In a dungeon it cancels a level-up choice that is pending or open and closes an open chest. Picking grants nothing. The game is paused until "close" or a pick.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
if (action == "close") { UIBossRelicChoice.Close(); return "SHOWN closed"; }
DungeonManager dungeon = DungeonManager.Instance;
if (dungeon == null || UIRoot.Instance == null) return "WAIT no world";
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
if ((bool)typeof(DungeonManager).GetField("isTransitioning", hidden).GetValue(dungeon)) return "WAIT transition";
string shown = string.Join("+", UIRoot.Instance.ScreenLayer.Children().Where(child => child.resolvedStyle.display == DisplayStyle.Flex && child.worldBound.width > 0f).Select(child => string.IsNullOrEmpty(child.name) ? child.GetType().Name : child.name));
if (dungeon.IsDungeon)
{
	CardManager cards = Object.FindAnyObjectByType<CardManager>();
	if (cards == null || PlayerProvider.Instance.CurrentObject == null) return "WAIT no cards";
	SurvivalChoiceQueue choices = (SurvivalChoiceQueue)typeof(CardManager).GetField("choiceQueue", hidden).GetValue(cards);
	if (choices.IsChestOpen) { cards.CloseChest(); return "WAIT closing the chest"; }
	if (cards.CurPanelType != CardPanelType.None || choices.PendingLevelUps > 0) { cards.CancelSelection(); return "WAIT closing the level-up choice"; }
	if (shown.Contains("ChoiceScreen") || shown.Contains("ChestRewardScreen")) return "WAIT still visible " + shown;
}
string set = action == "last" ? "last" : "first";
if (UIBossRelicChoice.IsOpen && action != "check" && SessionState.GetString("wm-shot-relic", "") != set) { UIBossRelicChoice.Close(); return "WAIT closing the previous relics"; }
if (UIBossRelicChoice.IsOpen == false)
{
	if (action == "check") return "WAIT open it first";
	SessionState.SetString("wm-shot-relic", set);
	List<RunRelicId> relics = System.Enum.GetValues(typeof(RunRelicId)).Cast<RunRelicId>().Skip(set == "last" ? 3 : 0).Take(3).ToList();
	UIBossRelicChoice.Show(dungeon.gameObject, relics, _ => { });
	return "WAIT opening";
}
VisualElement root = UIRoot.Instance.ScreenLayer.Q("BossRelicScreen");
List<VisualElement> relicCards = root.Query<VisualElement>(className: "wm-reliccard").ToList();
Rect whole = root.panel.visualTree.worldBound;
int outside = relicCards.Count(card => card.worldBound.xMin < whole.xMin || card.worldBound.xMax > whole.xMax || card.worldBound.yMin < whole.yMin || card.worldBound.yMax > whole.yMax);
string state = "screen=" + shown + " cards=" + relicCards.Count + " outside=" + outside + " paused=" + TimeManager.Instance.IsPaused;
if (action == "focus") relicCards[1].Focus();
if (action != "check") return "SHOWN " + state;
int blocked = 0;
foreach (VisualElement card in relicCards)
{
	VisualElement picked = root.panel.Pick(card.worldBound.center);
	while (picked != null && picked != card) picked = picked.parent;
	if (picked == null) blocked++;
}
relicCards[0].Focus();
int reached = 1;
for (int i = 1; i < relicCards.Count; i++)
{
	VisualElement current = root.focusController.focusedElement as VisualElement;
	using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right)) { evt.target = current; current.SendEvent(evt); }
	if (root.focusController.focusedElement == relicCards[i]) reached++;
}
relicCards[0].Focus();
return "SHOWN " + state + " blocked=" + blocked + " reached=" + reached;
