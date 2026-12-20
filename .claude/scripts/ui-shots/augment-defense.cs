// settle=700
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: one step of an augment defense run. Args: hub (open the entry window at its NPC), hub-enter (pick this game and press start there), enter, buy (hold a unit over a valid cell), step (do what the phase asks), state, menu, exit
if (EditorApplication.isPlaying == false) return "not playing";
if (GameModeManager.TryGetExistingInstance(out GameModeManager modes) == false) return "no world";
string arg = "__ARG__";
if (arg == "enter") { modes.SetMode(GameMode.AugmentDefense); return "SHOWN entered"; }
MinigameEntrySO entry = null;
NPCObject host = null;
foreach (NPCObject npc in UnityEngine.Object.FindObjectsByType<NPCObject>(FindObjectsInactive.Exclude))
{
	MinigameEntrySO found = npc.Data == null ? null : NPCUtil.GetMinigameEntries(npc.Data).Find(candidate => candidate.TargetGameMode == GameMode.AugmentDefense);
	if (found != null) { entry = found; host = npc; }
}
if (arg == "hub")
{
	if (host == null) return "NO HOST NPC";
	UnityEngine.Object.FindAnyObjectByType<UIManager>().NPC.SetPanel(NPCPanelType.Hub, host);
	return "SHOWN hub at " + host.Data.Name;
}
if (arg == "hub-enter")
{
	VisualElement hub = UnityEngine.Object.FindAnyObjectByType<UIRoot>().ScreenLayer.Q(nameof(UIMinigameHubToolkit));
	void Press(Button button) { using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); } }
	Button entryButton = hub.Query<Button>().ToList().Find(button => button.text == entry.Name);
	if (entryButton == null) return "NO ENTRY BUTTON";
	Press(entryButton);
	Press(hub.Q<Button>("EnterButton"));
	return "SHOWN pressed start, mode=" + modes.CurrentMode;
}
if (arg == "exit") { modes.SetMode(GameMode.Default); return "SHOWN left"; }
AugmentDefenseModeController controller = AugmentDefenseModeController.Instance;
AugmentDefenseSession session = controller.Session;
if (session == null) return "NO RUN";
AugmentDefenseRun run = session.Run;
if (arg == "menu") { controller.CancelOrMenu(); return "SHOWN menu"; }
bool Aim()
{
	double bestX = 0;
	double bestY = 0;
	double bestDistance = double.MaxValue;
	for (double y = 12.5; y < run.Field.Height; y += 25)
	{
		for (double x = 12.5; x < run.Field.Width; x += 25)
		{
			session.PointAt(x, y);
			if (session.CanDrop == false) continue;
			double distance = Math.Pow(x - 720, 2) + Math.Pow(y - 440, 2);
			if (distance >= bestDistance) continue;
			bestDistance = distance;
			bestX = x;
			bestY = y;
		}
	}
	if (bestDistance == double.MaxValue) return false;
	session.PointAt(bestX, bestY);
	return true;
}
string State() => $"phase={run.Phase} wave={run.Wave}/{run.FinalWave} gold={run.Gold} lives={run.Lives} kills={run.Kills} units={run.Board.Units.Count} augments={run.Augments.Count} enemies={run.Battle.Enemies.Count} spawned={run.Battle.Spawned}/{run.Battle.Total} speed={session.Speed}";
if (arg == "buy")
{
	for (int i = 0; i < run.Shop.Offers.Count; i++)
		if (run.CanBuy(i) && session.TryBuy(i) && Aim()) return "SHOWN holding " + State();
	return "NOTHING TO BUY " + State();
}
if (arg == "step")
{
	if (session.IsHolding) { if (session.CanDrop == false) Aim(); session.TryDrop(); }
	if (run.Phase == AugmentDefensePhase.Augment) session.TryChooseAugment(run.AugmentChoices[0].Kind);
	else if (run.Phase == AugmentDefensePhase.Reward) { session.TryChooseReward(0); if (session.IsHolding && Aim()) session.TryDrop(); }
	else if (run.Phase == AugmentDefensePhase.Build)
	{
		for (int round = 0; round < 12; round++)
		{
			bool isBought = false;
			for (int i = 0; i < run.Shop.Offers.Count; i++)
			{
				if (run.CanBuy(i) == false || session.TryBuy(i) == false) continue;
				if (Aim() && session.TryDrop()) isBought = true; else session.TryStepBack();
			}
			if (isBought == false && (run.Gold < 4 || session.TryReroll() == false)) break;
		}
		while (session.Speed < session.MaxSpeed) session.CycleSpeed();
		session.TryStartWave();
	}
}
return "SHOWN " + State();
