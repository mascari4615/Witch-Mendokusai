using UnityEditor;
using UnityEngine;
using WitchMendokusai;
// Scenario: enter the scale lineup dungeon (dev command "scale"). __ARG__ and __MODE__ are unused.
// The dungeon takes a few seconds to start; capture after the dungeon is running.
if (EditorApplication.isPlaying == false) return "not playing";
if (DungeonManagerBridge.IsDungeon) return "SHOWN already in a dungeon";
DevWindowController.Instance.Showcase.EnterScale();
return "SHOWN scale lineup requested";
