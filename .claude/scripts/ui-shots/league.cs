using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: arena league. __ARG__ = enter | state | leave | any button name or text on the league screen (clicks it).
// Returns WAIT while the mode changes, SHOWN with the state line.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
GameModeManager modes = UnityEngine.Object.FindAnyObjectByType<GameModeManager>();
LeagueStage stage = UnityEngine.Object.FindAnyObjectByType<LeagueStage>();
UIRoot uiRoot = UnityEngine.Object.FindAnyObjectByType<UIRoot>();
if (modes == null || uiRoot == null) return "WAIT no world";
if (action == "enter" && modes.CurrentMode != GameMode.Arena) { modes.SetMode(GameMode.Arena); return "WAIT entering"; }
if (action == "leave" && modes.CurrentMode != GameMode.Default) { modes.SetMode(GameMode.Default); return "WAIT leaving"; }
string clicked = "";
if (action != "enter" && action != "leave" && action != "state")
{
	Button button = uiRoot.ModeHudLayer.Query<Button>().ToList().FirstOrDefault(candidate => (candidate.text == action || candidate.name == action) && candidate.worldBound.height > 0f);
	if (button == null) return "NO BUTTON " + action;
	using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
	clicked = " clicked=" + action;
}
// Text wider than its box. Nothing should be listed
string clipped = string.Join("|", uiRoot.ModeHudLayer.Query<TextElement>().ToList()
	.Where(element => element.worldBound.height > 0f && element.resolvedStyle.whiteSpace == WhiteSpace.NoWrap
		&& element.MeasureTextSize(element.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x > element.contentRect.width + 1f)
	.Select(element => element.text));
int canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Count(canvas => canvas.isRootCanvas && canvas.enabled);
string labels = string.Join("|", uiRoot.ModeHudLayer.Query<Label>(className: "wm-league-caption").ToList().Select(label => label.text));
return "SHOWN mode=" + modes.CurrentMode + " running=" + (stage != null && stage.IsRunning) + " actors=" + (stage == null ? 0 : stage.Actors.Count)
	+ " hud=" + uiRoot.HudLayer.resolvedStyle.display + " windows=" + uiRoot.WindowsLayer.resolvedStyle.display + " canvases=" + canvases
	+ " caption=" + labels + clicked + " focus=" + (uiRoot.HudLayer.panel.focusController.focusedElement as VisualElement)?.name + " clipped=" + clipped;
