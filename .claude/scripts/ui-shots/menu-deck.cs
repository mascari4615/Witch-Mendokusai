using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the level-up equipment choice. __ARG__ = reveal (returns while the cards still fly in) | open | focus (second card, for the yellow-free focus look) | skip (skip button focused) | tooltip (switches the UI input mode to keyboard, so the focused card shows its tooltip) | check | close.
// Side effects: enters dungeon 0 in Random mode when no dungeon is running, and grants one level-up. "close" cancels the choice without picking.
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
if (cards == null || PlayerProvider.Instance.CurrentObject == null) return "WAIT no cards";
if (action == "close") { cards.CancelSelection(); return "SHOWN closed"; }
if (cards.CurPanelType == CardPanelType.SelectCard) { cards.CancelSelection(); return "WAIT leaving the card choice"; }
if (cards.CurPanelType != CardPanelType.SelectDeck)
{
	SurvivalChoiceQueue choices = (SurvivalChoiceQueue)typeof(CardManager).GetField("choiceQueue", hidden).GetValue(cards);
	if (choices.PendingLevelUps == 0) cards.LevelUp();
	return "WAIT opening";
}
UISelectDeck panel = Object.FindAnyObjectByType<UISelectDeck>();
DeckChoiceScreen screen = (DeckChoiceScreen)typeof(UISelectDeck).GetField("screen", hidden).GetValue(panel);
VisualElement root = UIRoot.Instance.ScreenLayer.Q("DeckChoiceScreen");
List<VisualElement> choicesShown = root.Query<VisualElement>(className: "wm-iconcard").ToList();
string shown = string.Join("+", UIRoot.Instance.ScreenLayer.Children().Where(child => child.resolvedStyle.display == DisplayStyle.Flex && child.worldBound.width > 0f).Select(child => string.IsNullOrEmpty(child.name) ? child.GetType().Name : child.name));
string state = "screen=" + shown + " cards=" + choicesShown.Count + " new=" + root.Query<VisualElement>(className: "wm-iconcard__new").ToList().Count + " paused=" + TimeManager.Instance.IsPaused;
if (action == "reveal") return "SHOWN " + state + " revealing=" + screen.IsRevealing;
if (screen.IsRevealing) return "WAIT revealing";
Button skip = root.Q<Button>(className: "wm-cardchoice__button");
if (action == "focus") choicesShown[Mathf.Min(1, choicesShown.Count - 1)].Focus();
if (action == "skip") skip.Focus();
if (action == "tooltip")
{
	typeof(InputManager).GetProperty(nameof(InputManager.UIInputMode)).SetValue(InputManager.Instance, UIInputDeviceMode.Keyboard);
	choicesShown[0].Focus();
	VisualElement tip = UIRoot.Instance.TooltipLayer.Q(className: "wm-tooltip--visible");
	if (tip == null) return "WAIT tooltip";
	return "SHOWN " + state + " tooltip=" + tip.worldBound + " coversCard=" + tip.worldBound.Overlaps(choicesShown[0].worldBound);
}
if (action != "check") return "SHOWN " + state;
List<VisualElement> targets = new List<VisualElement>(choicesShown);
if (skip.enabledSelf) targets.Add(skip);
int blocked = 0;
int outside = 0;
Rect whole = root.panel.visualTree.worldBound;
foreach (VisualElement target in targets)
{
	VisualElement picked = root.panel.Pick(target.worldBound.center);
	while (picked != null && picked != target) picked = picked.parent;
	if (picked == null) blocked++;
	if (target.worldBound.xMin < whole.xMin || target.worldBound.xMax > whole.xMax || target.worldBound.yMin < whole.yMin || target.worldBound.yMax > whole.yMax) outside++;
}
HashSet<VisualElement> reached = new HashSet<VisualElement> { targets[0] };
Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(targets[0]);
while (queue.Count > 0)
{
	VisualElement current = queue.Dequeue();
	foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right })
	{
		current.Focus();
		using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = current; current.SendEvent(evt); }
		VisualElement next = root.focusController.focusedElement as VisualElement;
		if (next != null && reached.Add(next)) queue.Enqueue(next);
	}
}
targets[0].Focus();
return "SHOWN " + state + " targets=" + targets.Count + " blocked=" + blocked + " outside=" + outside + " unreached=" + targets.Count(target => reached.Contains(target) == false);
