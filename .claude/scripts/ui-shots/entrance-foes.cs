using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using WitchMendokusai;
// Scenario: open the dungeon entrance window on one dungeon by id, even one no NPC lists (dev dungeons). __ARG__ = dungeon id.
if (EditorApplication.isPlaying == false) return "not playing";
const BindingFlags ANY = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
int dungeonId = __ARG__;
UINPC npcUI = UnityEngine.Object.FindAnyObjectByType<UINPC>(FindObjectsInactive.Include);
if (npcUI == null) return "NO UINPC";
UIDungeonEntranceToolkit entrance = (UIDungeonEntranceToolkit)npcUI.Panels[NPCPanelType.DungeonEntrance];
Dungeon dungeon = SOHelper.GetDungeon(dungeonId);
if (dungeon == null) return "NO DUNGEON " + dungeonId;
typeof(UIDungeonEntranceToolkit).GetField("dungeons", ANY).SetValue(entrance, new List<Dungeon> { dungeon });
typeof(UIDungeonEntranceToolkit).GetMethod("EnsureButtonCount", ANY).Invoke(entrance, new object[] { 1 });
npcUI.SetPanel(NPCPanelType.DungeonEntrance);
entrance.SelectDungeon(0);
return "SHOWN entrance " + dungeon.name;
