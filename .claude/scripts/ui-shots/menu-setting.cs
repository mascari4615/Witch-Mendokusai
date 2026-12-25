using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the settings window, in the lobby or in the world.
// __ARG__ = open | display | keys | effects | shaderpacks | credits | confirm | check | close.
// Side effects: the game is paused while it is open. No setting is changed: the check never sends left or right to a slider, and the confirm box is opened with an empty action.
// check walks every tab and every side group: mouse pick, arrow keys, text wider than its box or outside the screen.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null) return "WAIT no ui root";
SettingView view = uiRoot.SettingView;
BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
System.Func<bool> isConfirmOpen = () => (bool)typeof(SettingView).GetProperty("IsConfirmOpen", hidden).GetValue(view);
if (action == "close") { if (view.IsOpen && isConfirmOpen()) view.Close(); if (view.IsOpen) view.Close(); return "SHOWN closed"; }
if (view.IsOpen == false) { view.Open(); return "WAIT opening"; }
VisualElement window = uiRoot.ScreenLayer.Q<VisualElement>(className: "wm-setting-view");
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
Button close = window.Q<Button>("MenuClose");
if (action == "confirm")
{
	if (isConfirmOpen() == false)
	{
		System.Action nothing = () => { };
		typeof(SettingView).GetMethod("AskConfirm", hidden).Invoke(view, new object[] { WMLoc.UI("setting.general.clear_confirm_title"), WMLoc.UI("setting.general.clear_confirm_desc"), WMLoc.UI("setting.general.clear_confirm_accept"), nothing });
		return "WAIT confirm";
	}
	Rect box = window.Q<VisualElement>(className: "wm-setting-confirm").worldBound;
	return "SHOWN confirm box=" + box + " buttonsInside=" + window.Q<VisualElement>(className: "wm-setting-confirm__buttons").Children().All(button => button.worldBound.xMin >= box.xMin && button.worldBound.xMax <= box.xMax && button.worldBound.yMax <= box.yMax);
}
if (isConfirmOpen()) { view.Close(); return "WAIT confirm closing"; }
string look = "title=" + window.Q<VisualElement>(className: "wm-menu-title").worldBound + " close=" + close.worldBound + " screen=" + window.worldBound + " blur=" + (window.Q<VisualElement>(className: "wm-fullmenu__backdrop--blur") != null);
if (action != "check")
{
	Button wanted = window.Q<Button>(className: "wm-setting-tab--" + (action == "open" ? "general" : action));
	wanted.Focus();
	return "SHOWN " + look + " tab=" + wanted.text + " settle=600";
}
// Pages change inside one call, so the layout has to be brought up to date by hand
MethodInfo validate = window.panel.GetType().GetMethod("ValidateLayout", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
System.Action layout = () => validate.Invoke(window.panel, null);
System.Action<Button, VisualElement> show = (tab, anchor) => { tab.Focus(); layout(); anchor.Focus(); layout(); };
System.Func<VisualElement, bool> isShown = element =>
{
	for (VisualElement walker = element; walker != null && walker != window; walker = walker.parent)
		if (walker.resolvedStyle.display == DisplayStyle.None) return false;
	return element.worldBound.width > 0f;
};
System.Func<VisualElement, string> nameOf = element => element == null ? "null" : string.Join(" ", element.Query<TextElement>().ToList().Select(text => text.text).Where(text => string.IsNullOrEmpty(text) == false).Take(2).ToArray());
List<string> blocked = new List<string>();
List<string> unreached = new List<string>();
List<string> cut = new List<string>();
// Tabs and side groups are neighbours of each other, so they are judged over all pages
HashSet<VisualElement> selectors = new HashSet<VisualElement>();
HashSet<VisualElement> reachedSelectors = new HashSet<VisualElement>();
System.Func<VisualElement, bool> isSelector = element => element.ClassListContains("wm-setting-tab") || element.ClassListContains("wm-setting-side-item");
int pageCount = 0;
int buttonCount = 0;
int letterCount = 0;
foreach (Button tab in window.Query<Button>(className: "wm-setting-tab").ToList())
{
	if (tab.resolvedStyle.display == DisplayStyle.None) continue;
	tab.Focus();
	layout();
	List<VisualElement> anchors = window.Query<VisualElement>(className: "wm-setting-side-item").ToList().Where(isShown).ToList();
	if (anchors.Count == 0) anchors.Add(tab);
	foreach (VisualElement anchor in anchors)
	{
		// The walk of the page before may have ended on another tab, and focusing a side group does not switch the tab back
		show(tab, anchor);
		pageCount++;
		string page = tab.text + "/" + nameOf(anchor) + ": ";
		List<VisualElement> buttons = window.Query<VisualElement>(className: "wm-setting-nav").ToList().Where(element => element.enabledInHierarchy && isShown(element)).ToList();
		buttonCount += buttons.Count;
		selectors.UnionWith(buttons.Where(isSelector));
		foreach (TextElement text in window.Query<TextElement>().ToList())
		{
			if (string.IsNullOrEmpty(text.text) || isShown(text) == false) continue;
			letterCount += text.text.Length;
			bool isInScroll = text.GetFirstAncestorOfType<ScrollView>() != null;
			bool isOutside = text.worldBound.xMin < window.worldBound.xMin || text.worldBound.xMax > window.worldBound.xMax || (isInScroll == false && (text.worldBound.yMin < window.worldBound.yMin || text.worldBound.yMax > window.worldBound.yMax));
			float width = text.MeasureTextSize(text.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
			bool isCut = text.resolvedStyle.whiteSpace == WhiteSpace.NoWrap && width > text.contentRect.width + 1f;
			if (isOutside || isCut) cut.Add(page + text.text);
		}
		foreach (VisualElement button in buttons)
		{
			ScrollView scroll = button.GetFirstAncestorOfType<ScrollView>();
			if (scroll != null) { scroll.ScrollTo(button); layout(); }
			// A step row takes the mouse on its value box; its slider has no handle to click
			VisualElement target = button.ClassListContains("wm-setting-slider--step") ? button.parent.Q<Label>(className: "wm-setting-pill") : button;
			VisualElement picked = window.panel.Pick(target.worldBound.center);
			while (picked != null && picked != target) picked = picked.parent;
			if (picked == null) blocked.Add(page + nameOf(button));
		}
		HashSet<VisualElement> reached = new HashSet<VisualElement> { anchor };
		Queue<VisualElement> queue = new Queue<VisualElement>();
		queue.Enqueue(anchor);
		while (queue.Count > 0)
		{
			VisualElement current = queue.Dequeue();
			foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right })
			{
				bool isSideways = direction == NavigationMoveEvent.Direction.Left || direction == NavigationMoveEvent.Direction.Right;
				if (current is Slider && isSideways) continue;
				show(tab, anchor);
				current.Focus();
				layout();
				using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = current; current.SendEvent(evt); }
				VisualElement next = window.focusController.focusedElement as VisualElement;
				if (next == null) continue;
				if (next != current && isSelector(next)) reachedSelectors.Add(next);
				if (reached.Add(next) == false) continue;
				// Another tab or group swaps the page. It counts as reached and is walked on its own turn
				if (isSelector(next) == false) queue.Enqueue(next);
				else if (next == tab) queue.Enqueue(next);
			}
		}
		unreached.AddRange(buttons.Where(button => isSelector(button) == false && reached.Contains(button) == false).Select(button => page + nameOf(button)));
	}
}
unreached.AddRange(selectors.Where(selector => reachedSelectors.Contains(selector) == false).Select(nameOf));
window.Q<Button>(className: "wm-setting-tab--general").Focus();
return "SHOWN " + look + " pages=" + pageCount + " buttons=" + buttonCount + " letters=" + letterCount + " blocked=[" + string.Join(" | ", blocked.ToArray()) + "] unreached=[" + string.Join(" | ", unreached.Distinct().ToArray()) + "] cut=[" + string.Join(" | ", cut.Distinct().ToArray()) + "]";
