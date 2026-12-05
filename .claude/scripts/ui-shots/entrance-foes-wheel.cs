using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: with the entrance window open (run entrance-foes first), send mouse wheel events to the foes row and report the scroll offset. __ARG__ unused.
if (EditorApplication.isPlaying == false) return "not playing";
const BindingFlags ANY = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
UINPC npcUI = UnityEngine.Object.FindAnyObjectByType<UINPC>(FindObjectsInactive.Include);
UIDungeonEntranceToolkit entrance = (UIDungeonEntranceToolkit)npcUI.Panels[NPCPanelType.DungeonEntrance];
ScrollView foes = (ScrollView)typeof(UIDungeonEntranceToolkit).GetField("foesUI", ANY).GetValue(entrance);
float before = foes.scrollOffset.x;
float max = foes.horizontalScroller.highValue;
Event wheelY = new Event { type = EventType.ScrollWheel, delta = new Vector2(0f, 3f), mousePosition = foes.worldBound.center };
using (WheelEvent wheel = WheelEvent.GetPooled(wheelY)) { wheel.target = foes; foes.SendEvent(wheel); }
float afterY = foes.scrollOffset.x;
Event wheelX = new Event { type = EventType.ScrollWheel, delta = new Vector2(3f, 0f), mousePosition = foes.worldBound.center };
using (WheelEvent wheel = WheelEvent.GetPooled(wheelX)) { wheel.target = foes; foes.SendEvent(wheel); }
float afterX = foes.scrollOffset.x;
return "SHOWN wheel before=" + before + " afterWheelY=" + afterY + " afterWheelX=" + afterX + " max=" + max + " children=" + foes.contentContainer.childCount;
