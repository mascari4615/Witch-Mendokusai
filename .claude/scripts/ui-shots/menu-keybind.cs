using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the key guide (F1). __ARG__ = open | check | close. Side effects: none saved. In a dungeon the game is paused while it is open.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null) return "WAIT no world";
KeybindHelpView view = uiRoot.KeybindHelpView;
MenuWindow window = (MenuWindow)typeof(KeybindHelpView).GetField("window", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
if (action == "close") { if (window.IsOpen) window.Close(); return "SHOWN closed"; }
if (window.IsOpen == false) { view.Open(); return "WAIT opening"; }
if (window.resolvedStyle.opacity < 0.99f) return "WAIT fading";
List<VisualElement> groups = window.Query<VisualElement>(className: "wm-keys__group").ToList();
if (groups.Count == 0 || groups[0].worldBound.width <= 0f) return "WAIT layout";
// Everything must end above the bottom edge and every name must stay left of its keys
float bottom = groups.Max(group => group.worldBound.yMax);
float limit = window.worldBound.yMax;
List<string> clipped = window.Query<VisualElement>(className: "wm-keys__row").ToList().Where(row => row[0].worldBound.xMax > row[1].worldBound.xMin + 0.5f || row[row.childCount - 1].worldBound.xMax > row.parent.worldBound.xMax).Select(row => ((Label)row[0]).text).ToList();
string state = "groups=" + groups.Count + " rows=" + window.Query<VisualElement>(className: "wm-keys__row").ToList().Count + " bottom=" + bottom.ToString("0") + "/" + limit.ToString("0") + " fits=" + (bottom <= limit) + " clipped=[" + string.Join(",", clipped.ToArray()) + "]";
if (action != "check") return "SHOWN " + state;
Button close = window.Q<Button>("MenuClose");
VisualElement picked = window.panel.Pick(close.worldBound.center);
while (picked != null && picked != close) picked = picked.parent;
return "SHOWN " + state + " closeMouse=" + (picked == close) + " closeFocused=" + (window.focusController.focusedElement == close);
