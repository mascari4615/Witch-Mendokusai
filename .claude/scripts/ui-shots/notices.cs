using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: the top notice bands. __ARG__ = quest (longest quest name) | stage (current stage) | both | check | close. Bands are held on until close. Side effects: none.
if (EditorApplication.isPlaying == false) return "not playing";
string action = "__ARG__";
UIRoot uiRoot = UIRoot.Instance;
if (uiRoot == null || UIManager.Instance == null) return "WAIT no world";
foreach (VisualElement old in uiRoot.OverlayLayer.Query<VisualElement>("wm-notice-preview").ToList()) old.RemoveFromHierarchy();
if (action == "close") return "SHOWN closed";
QuestSO quest = SOManager.Instance.DataSOs[typeof(QuestSO)].Values.Cast<QuestSO>().OrderByDescending(candidate => candidate.Name.Length).First();
string done = (string)typeof(PopupView).GetField("QUEST_COMPLETED", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
List<NoticeBand> bands = new List<NoticeBand>();
if (action != "quest")
{
	Stage stage = StageManager.TryGetExistingInstance(out StageManager stageManager) ? stageManager.CurStage : null;
	if (stage == null) return "WAIT no stage";
	NoticeBand stageBand = new NoticeBand { name = "wm-notice-preview" };
	stageBand.AddToClassList(NoticeBand.USS_STAGE);
	stageBand.SetData(stage.Sprite, stage.Name, stage.Description);
	bands.Add(stageBand);
}
if (action != "stage")
{
	NoticeBand questBand = new NoticeBand { name = "wm-notice-preview" };
	questBand.SetData(quest.Sprite, quest.Name, done);
	bands.Add(questBand);
}
foreach (NoticeBand band in bands) { uiRoot.OverlayLayer.Add(band); band.SetActive(true); }
if (action != "check") return "SHOWN bands=" + bands.Count + " quest=" + quest.Name + " settle=600";
// The real path: queue one quest popup on top of the held ones
UIManager.Instance.Popup(quest);
return "SHOWN real popup queued, total bands=" + uiRoot.OverlayLayer.Query<NoticeBand>().ToList().Count + " settle=600";
