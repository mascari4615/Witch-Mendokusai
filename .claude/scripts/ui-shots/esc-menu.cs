using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: ESC menu. __ARG__ = open | check | setting | unstuck | guide | doll | close.
// check: every button is the topmost element at its center (mouse) and reachable by direction keys.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UnityEngine.Object.FindAnyObjectByType<UIRoot>();
if (uiRoot == null) return "WAIT no world";
FullMenuView menu = uiRoot.FullMenuView;
System.Func<VisualElement, string> nameOf = element => element == null ? "null" : string.Join("", element.Query<Label>().ToList().Select(label => label.text).Take(1).ToArray());
System.Action<VisualElement> submit = element => { using (NavigationSubmitEvent evt = NavigationSubmitEvent.GetPooled()) { evt.target = element; element.SendEvent(evt); } };
if (action == "close") { menu.Close(); if (uiRoot.SettingView.IsOpen) uiRoot.SettingView.Close(); return "SHOWN closed"; }
if (action == "setting" || action == "guide" || action == "unstuck")
{
	menu.Close(); uiRoot.SettingView.Open();
	if (action == "guide") uiRoot.ScreenLayer.Q<Button>(className: "wm-setting-tab--keys").Focus();
	string text = WMLoc.UI(action == "guide" ? "setting.keys.open_guide" : "setting.general.unstuck");
	Button target = uiRoot.ScreenLayer.Query<Button>().ToList().FirstOrDefault(button => button.text == text);
	if (target == null) return "NO BUTTON " + text;
	if (action == "guide") { submit(target); return "SHOWN guide settingsOpen=" + uiRoot.SettingView.IsOpen + " window=" + uiRoot.WindowsLayer.Query<Label>().ToList().Any(label => label.text.Contains("(F1)") && label.worldBound.width > 0f); }
	uiRoot.ScreenLayer.schedule.Execute(() => target.Focus()).ExecuteLater(200);
	return "SHOWN settings button=" + target.text + " enabled=" + target.enabledSelf + " settle=2500";
}
if (action == "doll")
{
	menu.Close();
	InputManager input = UnityEngine.Object.FindAnyObjectByType<InputManager>();
	input.PressFromScreenButton(InputEventType.DollToggle); input.ReleaseFromScreenButton(InputEventType.DollToggle);
	return "SHOWN doll";
}
if (menu.IsOpen == false) { menu.Open(); return "WAIT opening"; }
VisualElement root = uiRoot.ScreenLayer.Q<VisualElement>(className: "wm-escmenu");
if (root == null || root.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<VisualElement> buttons = root.Query<VisualElement>(className: "wm-fullmenu-nav").ToList().Where(element => element.resolvedStyle.display != DisplayStyle.None && element.worldBound.width > 0f).ToList();
VisualElement focused = root.focusController.focusedElement as VisualElement;
string state = "buttons=" + string.Join(",", buttons.Select(nameOf).ToArray()) + " focus=" + nameOf(focused);
if (action == "open") return "SHOWN " + state;
if (action == "check")
{
	List<string> blocked = new List<string>();
	foreach (VisualElement button in buttons)
	{
		VisualElement picked = root.panel.Pick(button.worldBound.center);
		while (picked != null && picked != button) picked = picked.parent;
		if (picked == null) blocked.Add(nameOf(button));
	}
	HashSet<VisualElement> reached = new HashSet<VisualElement> { focused };
	Queue<VisualElement> queue = new Queue<VisualElement>(); queue.Enqueue(focused);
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
	focused.Focus();
	return "SHOWN " + state + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", buttons.Where(button => reached.Contains(button) == false).Select(nameOf).ToArray()) + "]";
}
return "unknown action";
