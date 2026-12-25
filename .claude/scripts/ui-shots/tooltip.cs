using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
using WitchMendokusai.Presentation;
// Scenario: tooltips. __ARG__ = item (longest item text) | detail | building | deck | corner (item at the bottom right edge) | check | close. Anchored, so the pointer does not move it. Side effects: none.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || SOManager.Instance == null) return "WAIT no world";
TooltipController tooltip = UnityEngine.Object.FindAnyObjectByType<TooltipController>();
if (tooltip == null) return "WAIT no tooltip";
if (action == "close") { tooltip.Hide(); return "SHOWN closed"; }
List<ItemData> items = AssetDatabase.FindAssets("t:ItemData").Select(guid => AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid))).Where(item => item != null).ToList();
ItemData longest = items.OrderByDescending(item => (item.Description ?? "").Length).First();
object data = longest;
if (action == "building") data = AssetDatabase.FindAssets("t:Building").Select(guid => AssetDatabase.LoadAssetAtPath<Building>(AssetDatabase.GUIDToAssetPath(guid))).Where(building => building != null).OrderByDescending(building => (building.Description ?? "").Length).First();
if (action == "deck") data = new DeckChoiceTooltipData(longest.Sprite, longest.Name, longest.Description, false, 3, items.Where(item => item.Sprite != null).Take(9).Select((item, index) => new DeckChoiceTooltipData.UpgradeEntry(item.Sprite, item.Name, index < 2 ? index + 1 : 0)).ToList());
bool isCorner = action == "corner" || action == "check";
Vector2 position = isCorner ? new Vector2(Screen.width - 4f, 4f) : new Vector2(Screen.width * 0.4f, Screen.height * 0.6f);
TooltipView view = uiRoot.TooltipLayer.Q<TooltipView>();
if (action == "check" && view != null && view.childCount > 0 && view.worldBound.width > 0f && view.ClassListContains("wm-tooltip--visible"))
{
	Rect screen = view.panel.visualTree.worldBound;
	Rect box = view.worldBound;
	bool isInside = box.xMin >= screen.xMin && box.yMin >= screen.yMin && box.xMax <= screen.xMax && box.yMax <= screen.yMax;
	return "SHOWN inside=" + isInside + " box=" + box + " screen=" + screen;
}
tooltip.ShowAnchored(data, position, action == "detail" ? TooltipMode.Detailed : TooltipMode.Simple);
return action == "check" ? "WAIT shown" : "SHOWN " + action;
