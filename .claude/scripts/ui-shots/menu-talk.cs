using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the NPC talk screen. __ARG__ = open (first line, fully shown) | npc (NPC speaking) | options | long (three-line text) | many (ten options) | check (reach every option, camera framing) | checkmany | close (verifies that camera, HUD and player come back).
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
if (UIRoot.Instance == null || UIManager.Instance == null || CameraManager.Instance == null) return "WAIT no world";
const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
UINPC group = UIManager.Instance.NPC;
UIChat chat = UIManager.Instance.Chat;
CameraManager cameras = CameraManager.Instance;
TalkView view = (TalkView)typeof(UIChat).GetField("view", PRIVATE).GetValue(chat);
if (action == "close")
{
	group.ClosePanel();
	return "SHOWN closed viewOpen=" + (view != null && view.IsOpen) + " chatting=" + UIChat.IsChatting + " talkFocus=" + cameras.IsTalkFocused + " hudHidden=" + UIHideWhileChatting.IsHidden + " hudOpacityInline=" + UIRoot.Instance.HudLayer.style.opacity.keyword;
}
NPCObject npc = Object.FindObjectsByType<NPCObject>(FindObjectsSortMode.None).FirstOrDefault(candidate => candidate.Data != null && candidate.Data.ID == 7);
if (npc == null) return "WAIT no npc 7 in the scene";
if (group.CurPanelType != NPCPanelType.NPC)
{
	group.ClosePanel();
	PlayerObject player = PlayerProvider.Instance.CurrentObject;
	if (player == null) return "WAIT no player";
	Vector3 front = npc.GetComponent<NPCModel3D>() != null ? npc.GetComponent<NPCModel3D>().Head.forward : Vector3.back;
	front.y = 0f;
	if (Vector3.Distance(player.transform.position, npc.transform.position) > 2.5f)
	{
		player.UnitMovement.Teleport(npc.transform.position + (front.sqrMagnitude > 0.01f ? front.normalized : Vector3.back) * 1.6f);
		return "WAIT moving next to npc 7";
	}
	npc.OnInteract();
	return "WAIT opening";
}
if (view == null || view.IsOpen == false) return "WAIT view";
VisualElement root = UIRoot.Instance.WindowsLayer.Q("Talk");
if (root.resolvedStyle.opacity < 0.99f) return "WAIT fading";
bool isMany = action == "many" || action == "checkmany";
if (isMany || action == "long" || action == "npc") typeof(UINPCMenu).GetMethod("FocusSpeaker", PRIVATE).Invoke(group.Panels[NPCPanelType.NPC], new object[] { false });
bool needsOptions = isMany || action == "options" || action == "check";
if (needsOptions == false)
{
	typeof(UIChat).GetMethod("StopLoop", PRIVATE).Invoke(chat, null);
	view.ClearOptions();
	string text = Enumerable.Range(0, action == "long" ? 34 : 6).Aggregate("", (built, index) => built + (index > 0 ? " " : "") + (char)(0xAC00 + index * 588 % 11000) + (char)(0xB098 + index * 28 % 560) + (char)(0xB2E4 + index % 7));
	if (action == "long") view.SetLine(npc.Data.Name, text);
	if (action == "npc") view.SetLine(npc.Data.Name, text);
	view.ShowWholeLine();
	view.SetNextMark(true);
}
else
{
	int wanted = isMany ? 10 : -1;
	List<TalkOptionRow> existing = root.Query<TalkOptionRow>().ToList();
	if (existing.Count == 0 || (isMany && existing.Count != wanted) || (isMany == false && existing[0].Option.Label.StartsWith("Option ")))
	{
		typeof(UIChat).GetMethod("StopLoop", PRIVATE).Invoke(chat, null);
		typeof(UIChat).GetProperty("IsChatting").GetSetMethod(true).Invoke(null, new object[] { false });
		view.ShowWholeLine();
		view.SetNextMark(false);
		if (isMany) chat.ShowOptions(npc.Data.Name, Enumerable.Range(1, wanted).Select(index => new TalkOption(index == 4 ? "Option 4 with a name long enough to need a second line here" : "Option " + index, () => { })).ToList());
		else typeof(UINPCMenu).GetMethod("ShowMenu", PRIVATE).Invoke(group.Panels[NPCPanelType.NPC], null);
		return "WAIT options";
	}
	if (root.focusController.focusedElement is TalkOptionRow == false) return "WAIT focus";
}
NPCModel3D model = npc.GetComponent<NPCModel3D>();
Camera camera = ViewCameraResolver.Current;
Vector3 headView = model != null ? camera.WorldToViewportPoint(model.Head.position + Vector3.up * chat.Settings.CameraShot.HeadCenterHeight) : Vector3.zero;
Label line = root.Q<Label>(className: "wm-talk__line");
string state = "talkFocus=" + cameras.IsTalkFocused + " headViewport=" + headView.ToString("F2") + " fov=" + camera.fieldOfView.ToString("F1") + " lineRect=" + line.worldBound + " panel=" + root.worldBound + " hudHidden=" + UIHideWhileChatting.IsHidden;
if (action.StartsWith("check") == false) return "SHOWN " + state;
ScrollView scroll = root.Q<ScrollView>();
List<TalkOptionRow> rows = root.Query<TalkOptionRow>().ToList();
List<string> blocked = new List<string>();
List<string> unreached = new List<string>();
List<string> cut = new List<string>();
rows[0].Focus();
for (int index = 0; index < rows.Count; index++)
{
	if (root.focusController.focusedElement != rows[index]) unreached.Add(rows[index].Option.Label);
	VisualElement picked = root.panel.Pick(rows[index].worldBound.center);
	while (picked != null && picked != rows[index]) picked = picked.parent;
	if (picked == null) blocked.Add(rows[index].Option.Label);
	Label label = rows[index].Q<Label>();
	if (label.worldBound.height > rows[index].worldBound.height + 1f || label.worldBound.xMax > rows[index].worldBound.xMax) cut.Add(rows[index].Option.Label);
	VisualElement current = (VisualElement)root.focusController.focusedElement;
	using (NavigationMoveEvent evt = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down)) { evt.target = current; current.SendEvent(evt); }
}
rows[0].Focus();
return "SHOWN " + state + " options=" + rows.Count + " scroll=" + scroll.worldBound + " blocked=[" + string.Join(",", blocked.ToArray()) + "] unreached=[" + string.Join(",", unreached.ToArray()) + "] cut=[" + string.Join(",", cut.ToArray()) + "]";
