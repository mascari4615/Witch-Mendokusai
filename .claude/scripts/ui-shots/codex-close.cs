using UnityEditor;
using UnityEngine;
using WitchMendokusai;
// Scenario: close the codex so the preview camera and pause state are released.
if (EditorApplication.isPlaying == false) return "not playing";
DiscoveryScreen screen = UnityEngine.Object.FindAnyObjectByType<DiscoveryScreen>(FindObjectsInactive.Include);
if (screen == null) return "NO SCREEN";
screen.Close();
return "SHOWN closed";
