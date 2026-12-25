using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: title lobby and loading screen. __ARG__ = title | open | check | setting | notice | loading | close.
// Side effects: from World it goes back to Lobby through ReturnFromWorld (drops the dungeon run, writes the save). Use a fresh save (wm-play-fresh.ps1).
// loading and close press start, so the game ends in World. loading keeps the Loading scene for 20 s so it can be captured.
// title must run before open in one lobby visit: once revealed the menu stays.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
string scene = SceneManager.GetActiveScene().name;
UISceneLoading loading = UnityEngine.Object.FindAnyObjectByType<UISceneLoading>();
if (loading != null)
{
	// Past the Loading scene the same object only covers World and is about to go away, so do not capture it.
	if (action == "loading" && scene == "Loading")
	{
		float hold = (float)typeof(UISceneLoading).GetField("minLoadingTime", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(loading);
		if (hold > 10f) return Time.timeSinceLevelLoad < 1.5f ? "WAIT wipe" : "SHOWN loading scene=" + scene + " elapsed=" + Time.timeSinceLevelLoad + " settle=300";
	}
	return "WAIT loading";
}
if (scene == "World")
{
	if (action == "close") return "SHOWN world";
	if (SceneStartup.IsRunning) return "WAIT world startup";
	LobbyManager.ReturnFromWorld(UnityEngine.Object.FindAnyObjectByType<DataManager>(), UnityEngine.Object.FindAnyObjectByType<InputManager>());
	return "WAIT to lobby";
}
LobbyManager lobby = LobbyManager.Instance;
DataManager data = UnityEngine.Object.FindAnyObjectByType<DataManager>();
if (scene != "Lobby" || lobby == null || data == null || data.IsDataLoaded == false) return "WAIT scene=" + scene;
UIRoot uiRoot = UIRoot.Instance;
if (action != "setting" && uiRoot.SettingView.IsOpen) { uiRoot.SettingView.Close(); return "WAIT closing settings"; }
if (action != "notice" && uiRoot.SaveNoticeView.IsOpen) { uiRoot.SaveNoticeView.Cancel(); return "WAIT closing notice"; }
if (action == "loading")
{
	// sceneLoaded runs before Start, so the hold is in place before the loading coroutine begins.
	UnityEngine.Events.UnityAction<Scene, LoadSceneMode> holdLoading = null;
	holdLoading = (loaded, mode) =>
	{
		if (loaded.name != "Loading") return;
		SceneManager.sceneLoaded -= holdLoading;
		typeof(UISceneLoading).GetField("minLoadingTime", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(UnityEngine.Object.FindAnyObjectByType<UISceneLoading>(), 20f);
	};
	// A second poll can land here while the wipe still covers the lobby. StartGame ignores it, extra handlers only set the same value.
	SceneManager.sceneLoaded += holdLoading;
	lobby.StartGame();
	return "WAIT starting";
}
if (action == "close") { lobby.StartGame(); return "WAIT starting"; }
VisualElement root = uiRoot.HudLayer.Q<VisualElement>(className: "wm-lobby");
if (action == "title") return "SHOWN title menuVisible=" + (root.resolvedStyle.display == DisplayStyle.Flex);
if (root.resolvedStyle.display == DisplayStyle.None)
{
	typeof(TitleIntro).GetMethod("Reveal", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(UnityEngine.Object.FindAnyObjectByType<TitleIntro>(), null);
	return "WAIT revealing";
}
if (root.resolvedStyle.opacity < 0.99f) return "WAIT fading";
if (action == "setting") { if (uiRoot.SettingView.IsOpen == false) lobby.ToggleSettings(); return "SHOWN settings settle=1500"; }
if (action == "notice") { if (uiRoot.SaveNoticeView.IsOpen == false) uiRoot.SaveNoticeView.ShowIfNeeded(SaveLoadOutcome.RestoredFromBackup); return "SHOWN notice settle=1500"; }
List<Button> rows = root.Query<Button>(className: "wm-lobby__row").ToList();
Button focused = root.focusController.focusedElement as Button;
if (focused == null || rows.Contains(focused) == false) return "WAIT focus";
System.Func<VisualElement, string> nameOf = element => element == null ? "null" : string.Join(" ", element.Query<Label>().ToList().Select(label => label.text).ToArray());
string state = "rows=" + string.Join(",", rows.Select(nameOf).ToArray()) + " focus=" + nameOf(focused) + " version=" + root.Q<Label>(className: "wm-lobby__version").text;
if (action == "open") return "SHOWN " + state;
if (action != "check") return "unknown action";
Rect screen = root.panel.visualTree.worldBound;
List<string> outside = root.Query<Label>().ToList().Where(label => label.worldBound.xMin < screen.xMin || label.worldBound.xMax > screen.xMax || label.worldBound.yMin < screen.yMin || label.worldBound.yMax > screen.yMax).Select(label => label.text).ToList();
List<string> blocked = new List<string>();
foreach (Button row in rows)
{
	VisualElement picked = root.panel.Pick(row.worldBound.center);
	while (picked != null && picked != row) picked = picked.parent;
	if (picked == null) blocked.Add(nameOf(row));
}
HashSet<VisualElement> reached = new HashSet<VisualElement> { focused };
Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(focused);
while (queue.Count > 0)
{
	VisualElement current = queue.Dequeue();
	foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down })
	{
		current.Focus();
		using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = current; current.SendEvent(evt); }
		VisualElement next = root.focusController.focusedElement as VisualElement;
		if (next != null && reached.Add(next)) queue.Enqueue(next);
	}
}
focused.Focus();
return "SHOWN " + state + " outside=[" + string.Join(",", outside.ToArray()) + "] blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", rows.Where(row => reached.Contains(row) == false).Select(nameOf).ToArray()) + "]";
