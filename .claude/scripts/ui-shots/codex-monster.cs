using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using WitchMendokusai;
// Scenario: open the codex monster log page of one species. __ARG__ = monster id, __MODE__ = 3d | 2d.
// A species not met yet is marked met (one kill) so the page shows the real picture, not the silhouette.
if (EditorApplication.isPlaying == false) return "not playing";
const BindingFlags ANY = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
int monsterId = __ARG__;
string mode = "__MODE__";
DiscoveryScreen screen = UnityEngine.Object.FindAnyObjectByType<DiscoveryScreen>(FindObjectsInactive.Include);
if (screen == null) return "NO SCREEN";
MonsterLogManager manager = (MonsterLogManager)typeof(DiscoveryScreen).GetField("monsterLog", ANY).GetValue(screen);
Monster monster = Resources.FindObjectsOfTypeAll<Monster>().FirstOrDefault(candidate => candidate.ID == monsterId);
if (monster == null) return "NO MONSTER " + monsterId;
if (manager.Book.IsMet(monsterId) == false)
{
	manager.Book.AddKill(monsterId, false, -1, "2026-12-05", manager.TargetsOf(monster));
}
if (screen.IsOpen == false)
{
	screen.Open();
}
object listPage = typeof(DiscoveryScreen).GetField("listPage", ANY).GetValue(screen);
IList cards = (IList)listPage.GetType().GetField("cards", ANY).GetValue(listPage);
DiscoveryScreenCard card = cards.Cast<DiscoveryScreenCard>().FirstOrDefault(candidate => candidate.Entry.Source is Monster listed && listed.ID == monsterId);
if (card == null) return "NO CARD for " + monsterId + " (list has " + cards.Count + " cards). The codex lists species of enterable dungeon waves; a species only in a dev-only dungeon needs DevFeature.DiscoveryDev";
typeof(DiscoveryScreen).GetMethod("ShowEntry", ANY).Invoke(screen, new object[] { card.Entry });
object page = typeof(DiscoveryScreen).GetField("monsterPage", ANY).GetValue(screen);
MonsterBodyView bodyView = (MonsterBodyView)page.GetType().GetField("bodyView", ANY).GetValue(page);
// The 3D/2D choice lives in the page instance and survives species changes, so press the button until it matches.
// A species without a 3D body stays 2D whatever the mode (showing3D=False in the result).
bool wants3D = mode != "2d";
if (bodyView.Showing3D != wants3D)
{
	typeof(MonsterBodyView).GetMethod("OnToggleClicked", ANY).Invoke(bodyView, null);
}
return "SHOWN M_" + monsterId + " " + monster.Name + " showing3D=" + bodyView.Showing3D;
