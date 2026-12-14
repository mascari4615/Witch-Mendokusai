using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: one upgrade card tooltip on top of the running World. __ARG__ = card id (negative = tilted toward the pointer corner).
if (EditorApplication.isPlaying == false) return "not playing";
int id = __ARG__;
bool tilted = id < 0;
id = Mathf.Abs(id);
CardData card = AssetDatabase.FindAssets("t:CardData")
	.Select(guid => AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid)))
	.FirstOrDefault(candidate => candidate != null && candidate.ID == id);
if (card == null) return "NO CARD " + id;
UIRoot root = UIRoot.Instance;
if (root == null) return "NO UIROOT";
VisualElement old = UQueryExtensions.Q(root.ScreenLayer, "wm-cardtip-preview", (string)null);
if (old != null) old.RemoveFromHierarchy();
VisualElement veil = new VisualElement { name = "wm-cardtip-preview" };
veil.style.position = Position.Absolute;
veil.style.left = 0; veil.style.right = 0; veil.style.top = 0; veil.style.bottom = 0;
veil.style.backgroundColor = new Color(0.005f, 0.008f, 0.02f, 0.95f);
veil.style.alignItems = Align.Center;
veil.style.justifyContent = Justify.Center;
veil.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_WitchMendokusai/Domain/Dungeon/Card/UI/Tooltip/CardTooltip.uss"));
CardTooltipElement element = new CardTooltipElement();
element.Bind(CardTooltipModel.From(card, new List<CardData>(), null), card.Sprite);
veil.Add(element);
root.ScreenLayer.Add(veil);
if (tilted)
	element.schedule.Execute(() => element.Tilt(new Vector2(0.85f, -0.7f))).ExecuteLater(200);
return "SHOWN card " + id + " " + card.Name + " effects=" + card.Effects.Count;
