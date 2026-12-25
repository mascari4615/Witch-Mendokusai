using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the shared confirm dialog. __ARG__ = ask (two choices) | save (one choice, longest save notice) | three (two choices plus a third) | check (ask + arrows + mouse) | close.
// Side effects: none. The accept choice runs an empty action.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null) return "WAIT no world";
VisualElement old = UQueryExtensions.Q(uiRoot.ScreenLayer, "wm-confirm-preview", (string)null);
if (action == "close")
{
	uiRoot.MenuConfirmView.Dismiss();
	if (uiRoot.SaveNoticeView.IsOpen) uiRoot.SaveNoticeView.Cancel();
	if (old != null) old.RemoveFromHierarchy();
	return "SHOWN closed";
}
string title = WMLoc.UI("setting.general.unstuck_confirm_title");
string text = WMLoc.UI("setting.general.unstuck_confirm_desc");
string accept = WMLoc.UI("setting.general.unstuck_confirm_accept");
UIConfirmDialog dialog = uiRoot.ScreenLayer.Query<UIConfirmDialog>().ToList().FirstOrDefault(candidate => candidate.IsOpen);
if (dialog == null)
{
	if (action == "save") uiRoot.SaveNoticeView.ShowIfNeeded(SaveLoadOutcome.ReadOnlyOtherOwner);
	else if (action == "three")
	{
		VisualElement host = new VisualElement { name = "wm-confirm-preview" };
		host.style.position = Position.Absolute; host.style.left = 0; host.style.right = 0; host.style.top = 0; host.style.bottom = 0;
		uiRoot.ScreenLayer.Add(host);
		UIConfirmDialog preview = new UIConfirmDialog();
		host.Add(preview);
		preview.Open(title, text, new UIConfirmDialog.Choice(accept, null, true), new UIConfirmDialog.Choice(accept, null), new UIConfirmDialog.Choice(accept, null));
	}
	else uiRoot.MenuConfirmView.Ask(title, text, accept, () => { });
	return "WAIT opening";
}
if (dialog.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<Button> buttons = dialog.Query<Button>().ToList().Where(button => button.resolvedStyle.display != DisplayStyle.None && button.worldBound.width > 0f).OrderBy(button => button.worldBound.x).ToList();
System.Func<int> focusedIndex = () => buttons.IndexOf(dialog.focusController.focusedElement as Button);
string state = "buttons=" + string.Join("|", buttons.Select(button => button.text).ToArray()) + " focus=" + focusedIndex() + " (0 = leftmost)";
if (action != "check") return "SHOWN " + state;
List<string> steps = new List<string>();
foreach (NavigationMoveEvent.Direction direction in new[] { NavigationMoveEvent.Direction.Right, NavigationMoveEvent.Direction.Right, NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Left })
{
	using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(direction)) { evt.target = dialog.focusController.focusedElement as VisualElement; dialog.panel.visualTree.SendEvent(evt); }
	steps.Add(direction + ":" + focusedIndex());
}
List<string> blocked = new List<string>();
foreach (Button button in buttons)
{
	VisualElement picked = dialog.panel.Pick(button.worldBound.center);
	while (picked != null && picked != button) picked = picked.parent;
	if (picked == null) blocked.Add(button.text);
}
return "SHOWN " + state + " steps=" + string.Join(",", steps.ToArray()) + " expected=Right:1,Right:1,Left:0,Left:0 blocked=[" + string.Join(",", blocked.ToArray()) + "]";
