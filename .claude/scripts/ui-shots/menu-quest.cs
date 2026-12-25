using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the full-screen quest window. __ARG__ = open | work (first quest can start work) | long (longest description) | full (every quest in the game) | check | close.
// check: every button is the topmost element at its center (mouse) and reachable by direction keys.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || UIManager.Instance == null) return "WAIT no world";
MenuWindow window = uiRoot.WindowsLayer.Children().OfType<MenuWindow>().FirstOrDefault(candidate => candidate.WindowId == "Quest");
if (window == null) return "WAIT no window";
if (action == "close") { window.Close(); return "SHOWN closed"; }
QuestBuffer buffer = SOManager.Instance.QuestBuffer;
QuestManager quests = (QuestManager)typeof(QuestView).GetField("questManager", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(uiRoot.GetComponent<QuestView>());
System.Action<int> add = id => { if (buffer.Data.Exists(quest => quest.QuestSOID == id) == false) quests.AddQuest(RuntimeQuestFactory.FromQuestSO(SOHelper.GetQuestSO(id), quests.CreateCriteriaContext())); };
System.Action<RuntimeQuest, RuntimeQuestState> setState = (quest, state) => typeof(RuntimeQuest).GetProperty("State").SetValue(quest, state);
foreach (int id in new[] { 10000002, 1001 }) add(id);
if (action == "full")
	foreach (QuestSO quest in SOManager.Instance.DataSOs[typeof(QuestSO)].Values.Cast<QuestSO>().Where(quest => quest.Data.Type != QuestType.Achievement)) add(quest.ID);
if (window.IsOpen == false) { window.Open(); return "WAIT opening"; }
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<QuestEntry> entries = window.Query<QuestEntry>().ToList();
QuestEntry target = entries[0];
if (action == "work") { target = entries.First(entry => entry.Quest.QuestSOID == 10000002); target.Quest.Criteria.Clear(); target.Quest.Evaluate(); }
if (action == "long" || action == "full") target = entries.OrderByDescending(entry => (entry.Quest.Description ?? "").Length).First();
target.Focus();
window.Q<ScrollView>(className: "wm-quest-grid__list").ScrollTo(target);
VisualElement body = window.Q(className: "wm-quest-panel__body");
string state = "entries=" + entries.Count + " selected=" + target.Quest.Name + " state=" + target.Quest.State + " body=" + body.worldBound + " content=" + ((ScrollView)body).contentContainer.worldBound + " longestName=" + entries.OrderByDescending(entry => entry.Quest.Name.Length).First().Quest.Name;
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
