using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
using WitchMendokusai.DomainSDK.Homestead;
// Scenario: the village HUD. __ARG__ = field (feed, notice, goal) | digest | build (build bar and tools) | held (a piece in hand) | fishing (duel bar and touch buttons) | mine | check | close.
// check = build plus overlaps (texts and buttons drawn over each other) and buttons that do not take the mouse. Mine enters floor 1 in the save (records the reached floor).
// __VARIANT__ = none | touch (shows the touch only buttons: decorate, reel, stop).
// Loads WS_6_Village when elsewhere (WAIT). Side effects: turns the DevStages feature on, build and held fill goods and money of the loaded save. Nothing is placed.
// close leaves the build view and hides the pictured bars.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
System.Func<VisualElement, bool> drawn = element => { for (VisualElement up = element; up != null; up = up.hierarchy.parent) if (up.resolvedStyle.display == DisplayStyle.None || up.resolvedStyle.visibility == Visibility.Hidden || up.resolvedStyle.opacity <= 0.01f) return false; return element.worldBound.width > 1f && element.worldBound.height > 1f; };
System.Func<VisualElement, Rect> seen = element => { Rect box = element.worldBound; for (VisualElement up = element.hierarchy.parent; up != null; up = up.hierarchy.parent) if (up.ClassListContains("unity-scroll-view__content-viewport")) box = Rect.MinMaxRect(Mathf.Max(box.xMin, up.worldBound.xMin), Mathf.Max(box.yMin, up.worldBound.yMin), Mathf.Min(box.xMax, up.worldBound.xMax), Mathf.Min(box.yMax, up.worldBound.yMax)); return box; };
System.Func<VisualElement, string> titleOf = element => element is TextElement text && string.IsNullOrEmpty(text.text) == false ? text.text.Replace((char)10, ' ') : string.IsNullOrEmpty(element.name) ? element.GetClasses().LastOrDefault() : element.name;
System.Func<VisualElement, string> overlapsIn = scope =>
{
	System.Collections.Generic.List<VisualElement> parts = scope.Query<VisualElement>().Where(element => (element is Button || element is TextElement label && string.IsNullOrEmpty(label.text) == false) && drawn(element)).ToList();
	System.Collections.Generic.List<string> found = new System.Collections.Generic.List<string>();
	for (int i = 0; i < parts.Count; i++)
		for (int j = i + 1; j < parts.Count; j++)
		{
			if (parts[i].Contains(parts[j]) || parts[j].Contains(parts[i])) continue;
			Rect a = seen(parts[i]); Rect b = seen(parts[j]);
			if (Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 2f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 2f) found.Add(titleOf(parts[i]) + " x " + titleOf(parts[j]));
		}
	return " overlaps=[" + string.Join(", ", found.Take(12).ToArray()) + "]";
};
bool touch = "__VARIANT__" == "touch";
DevContent.OverrideForTest(true, new[] { DevFeature.DevStages });
if (StageManager.Instance.CurStage == null || StageManager.Instance.CurStage.name != "WS_6_Village")
{
	StageManager.Instance.LoadStage(AssetDatabase.LoadAssetAtPath<Stage>("Assets/_WitchMendokusai/Domain/World/Stage/0006_Village/WS_6_Village.asset"));
	return "WAIT loading village";
}
HomesteadManager manager = HomesteadManager.Instance;
if (manager == null || manager.Hud == null || manager.Panels == null) return "WAIT no village hud";
HomesteadHud hud = manager.Hud;
VisualElement document = UIRoot.Instance.GetComponent<UIDocument>().rootVisualElement;
document.Query(className: KeyHint.TOUCH_CLASS).ForEach(element => element.style.display = touch ? new StyleEnum<DisplayStyle>(DisplayStyle.Flex) : new StyleEnum<DisplayStyle>(StyleKeyword.Null));
CameraManager cameraManager = Object.FindAnyObjectByType<CameraManager>();
VisualElement bar = document.Q(className: "wm-hs-build__bar");
if (action == "close")
{
	hud.ShowDuel(false);
	hud.ShowMine(false);
	manager.Panels.ClosePanel();
	if (bar != null) cameraManager.SetContentCameraMode(ContentCameraMode.Normal);
	return "SHOWN closed";
}
// What the last shot left open
if (action != "fishing") { hud.ShowDuel(false); if (manager.Panels.CurPanelType == HomesteadPanelType.Fishing) manager.Panels.ClosePanel(); }
if (action != "mine") hud.ShowMine(false);
bool wantsBuild = action == "build" || action == "held" || action == "check";
if (wantsBuild == false && bar != null) { cameraManager.SetContentCameraMode(ContentCameraMode.Normal); return "WAIT leaving the build view"; }
if (action == "field") { hud.ShowGoal(true); hud.Notice("Notice title", "Notice text on one line", HomesteadArt.Instance.Icon("house")); return "SHOWN field settle=600"; }
if (action == "digest")
{
	hud.ShowDigest(new HomesteadDigest { RipePlots = 3, DoneCrafts = 2, JobYields = 5, AnimalProducts = 4, DeliverableRequests = 1, DirtyRelics = 2 });
	return "SHOWN digest settle=400";
}
if (action == "mine") { hud.ShowMine(true); hud.SetMine(manager.Sim.EnterMine(1)); if (document.Q(className: "wm-hs-hud__mine").worldBound.width <= 1f) return "WAIT laying out"; return "SHOWN mine" + overlapsIn(UIRoot.Instance.ModeHudLayer); }
if (action == "fishing")
{
	hud.ShowDuel(true);
	hud.SetDuel(manager.Sim.StartDuel(manager.Sim.Catalog.Fishes.First()));
	if (manager.Panels.CurPanelType != HomesteadPanelType.Fishing) manager.Panels.Show(HomesteadPanelType.Fishing);
	if (document.Q(className: "wm-hs-hud__duel").worldBound.width <= 1f) return "WAIT laying out";
	return "SHOWN fishing" + overlapsIn(UIRoot.Instance.ModeHudLayer);
}
if (bar == null)
{
	manager.Sim.DevFill(20, 2000);
	cameraManager.SetContentCameraMode(ContentCameraMode.CityView);
	return "WAIT entering the build view";
}
if (action == "held")
{
	VillageStage stage = Object.FindAnyObjectByType<VillageStage>();
	typeof(VillageStage).GetMethod("TakeNew", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(stage, new object[] { manager.Sim.Catalog.Placeables.First(placeable => placeable.Kind != PlaceableKind.Building) });
}
System.Collections.Generic.List<Button> buttons = document.Query<Button>(className: "wm-hs-build__slot").ToList().Concat(document.Query<Button>(className: "wm-hs-build__tool").ToList()).Where(button => button.worldBound.width > 0f).ToList();
int blocked = buttons.Count(button => { VisualElement picked = button.panel.Pick(button.worldBound.center); while (picked != null && picked != button) picked = picked.parent; return picked == null; });
// Keyboard: slots by the number keys, tools by the key written on them, so no focus walk here
return "SHOWN " + action + overlapsIn(UIRoot.Instance.ModeHudLayer) + " buttons=" + buttons.Count + " blocked=" + blocked + " keys=[" + string.Join(",", document.Query<Label>(className: "wm-key-cap").ToList().Select(label => label.text).ToArray()) + "]";
