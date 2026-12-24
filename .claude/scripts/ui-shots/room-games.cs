// settle=900
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai;
// Scenario: rent day and no-work, both room games. Args: hub, hub-enter-<RentDay|NoWork>, enter-<RentDay|NoWork>, exit, reload (from disk, outside a game), state
//   rent day: mode-<Fight|Plus|Room|Rain>, step (take a card, place it, start the day or night), skip, begin, menu, auto-<seconds>
//   no-work: tap, buy (everything affordable), wait-<seconds>, rich, release, spin, parcel, move, perk, alarm, use-<thing>
//   both: drag-<x>-<y>-<x2>-<y2> with a real mouse (screen pixels from the top left), same point twice is a click
if (EditorApplication.isPlaying == false) return "not playing";
if (GameModeManager.TryGetExistingInstance(out GameModeManager modes) == false) return "no world";
string[] parts = "__ARG__".Split('-');
string arg = parts[0];
string option = parts[parts.Length - 1];
if (arg == "enter") { modes.SetMode((GameMode)Enum.Parse(typeof(GameMode), option)); return "SHOWN entered " + modes.CurrentMode; }
if (arg == "exit") { modes.SetMode(GameMode.Default); return "SHOWN left"; }
if (arg == "reload")
{
	// forget what is in memory, then read the save file on disk again
	DataManager data = UnityEngine.Object.FindAnyObjectByType<DataManager>();
	RoomGameSaveSlice slice = data.FeatureSave<RoomGameSaveSlice>();
	int before = slice.Capture().Length;
	slice.Reset();
	data.SaveManager.LoadLocalData();
	return $"SHOWN reloaded memory={before} disk={slice.Capture().Length} names={string.Join("/", slice.Records.Keys)}";
}
if (arg == "hub")
{
	NPCObject host = null;
	foreach (NPCObject npc in UnityEngine.Object.FindObjectsByType<NPCObject>(FindObjectsInactive.Exclude))
		if (npc.Data != null && NPCUtil.GetMinigameEntries(npc.Data).Any(candidate => candidate.TargetGameMode == GameMode.RentDay)) host = npc;
	if (host == null) return "NO HOST NPC";
	if (parts.Length == 1) { UnityEngine.Object.FindAnyObjectByType<UIManager>().NPC.SetPanel(NPCPanelType.Hub, host); return "SHOWN hub at " + host.Data.Name; }
	MinigameEntrySO entry = NPCUtil.GetMinigameEntries(host.Data).Find(candidate => candidate.TargetGameMode.ToString() == option);
	VisualElement hub = UnityEngine.Object.FindAnyObjectByType<UIRoot>().ScreenLayer.Q(nameof(UIMinigameHubToolkit));
	void Press(Button button) { using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); } }
	Button entryButton = hub.Query<Button>().ToList().Find(button => button.text == entry.Name);
	if (entryButton == null) return "NO ENTRY BUTTON";
	Press(entryButton);
	if (parts[1] == "enter") Press(hub.Q<Button>("EnterButton"));
	return "SHOWN pressed, mode=" + modes.CurrentMode;
}
if (arg == "drag")
{
	UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
	if (mouse == null) return "NO MOUSE";
	UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
	UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
	int[] numbers = parts.Skip(1).Select(int.Parse).ToArray();
	Vector2 from = new(numbers[0], 1080 - numbers[1]);
	Vector2 to = new(numbers[2], 1080 - numbers[3]);
	int frame = 0;
	EditorApplication.CallbackFunction move = null;
	move = () =>
	{
		frame++;
		if (frame % 4 != 0) return;
		int step = frame / 4;
		if (step > 16) { EditorApplication.update -= move; return; }
		Vector2 at = step < 4 ? from : Vector2.Lerp(from, to, Mathf.Clamp01((step - 4) / 8f));
		ushort held = (ushort)(step >= 3 && step < 14 ? 1 : 0);
		UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = at, buttons = held });
	};
	EditorApplication.update += move;
}
IRoomGame game = RoomGameModeController.Instance.Game;
if (game is RentDayGame rent)
{
	string State()
	{
		RentDayRun run = rent.Session.Run;
		return $"step={rent.Step} mode={run.Mode} rent={run.Rent} day={run.Day} cash={run.Cash:0} due={rent.Session.Shop.Due:0} health={run.Health:0} house={rent.Session.Room.House} cells={rent.Session.Room.OpenCells().Count} pieces={run.Pieces.Count} lost={run.IsLost}";
	}
	if (arg == "mode") rent.Enter((RentDayMode)Enum.Parse(typeof(RentDayMode), option));
	if (arg == "skip") rent.PressSkip();
	if (arg == "menu") rent.OpenMenu();
	if (arg == "auto")
	{
		// plays by itself for <seconds>: buys what it can, fills the room, starts the day or night, hurries
		double end = EditorApplication.timeSinceStartup + int.Parse(option);
		double next = 0;
		int round = 0;
		EditorApplication.CallbackFunction drive = null;
		drive = () =>
		{
			if (EditorApplication.timeSinceStartup > end || RoomGameModeController.Instance == null || RoomGameModeController.Instance.Game != rent) { EditorApplication.update -= drive; return; }
			if (EditorApplication.timeSinceStartup < next) return;
			next = EditorApplication.timeSinceStartup + 0.6;
			RentDaySession now = rent.Session;
			if (rent.Step == RentDayStep.Over) { if (now.Run.IsLost) { EditorApplication.update -= drive; return; } rent.KeepGoing(); return; }
			if (rent.Step != RentDayStep.Choose) { rent.PressSkip(); return; }
			if (now.Run.RelicChoices.Count > 0) { rent.Take(0); return; }
			RentDayPiece waiting = now.Run.Pieces.FirstOrDefault(candidate => candidate.Place < 0);
			if (now.Mode.PlacesByHand && waiting != null)
			{
				List<int> free = now.Room.OpenCells().Where(open => now.Run.Pieces.All(other => other.Place != open)).ToList();
				if (free.Count > 0) { now.Place(waiting, free[0]); rent.StopPlacing(); return; }
			}
			int count = now.Run.Pieces.Count;
			if (round < 5) { rent.Take(round++); return; }
			round = 0;
			rent.Begin();
		};
		EditorApplication.update += drive;
	}
	if (arg == "begin") rent.Begin();
	if (arg == "step")
	{
		if (rent.Step == RentDayStep.Over) return "SHOWN over " + State();
		if (rent.Step != RentDayStep.Choose) { rent.PressSkip(); return "WAIT " + State(); }
		RentDaySession session = rent.Session;
		int before = session.Run.Pieces.Count;
		for (int i = 0; i < 5; i++) rent.Take(i);
		foreach (RentDayPiece piece in session.Run.Pieces.Where(candidate => candidate.Place < 0).ToList())
		{
			int cell = session.Room.OpenCells().FirstOrDefault(open => session.Run.Pieces.All(other => other.Place != open));
			session.Place(piece, cell);
		}
		if (session.Mode.PlacesByHand) rent.StopPlacing();
		if (option != "take") rent.Begin();
	}
	return "SHOWN " + State();
}
if (game is NoWorkGame work)
{
	NoWorkSession session = work.Session;
	NoWorkState state = session.State;
	string State() => $"phase={state.Phase} house={state.House} days={state.Days:0} upgrades={string.Join(",", state.Upgrades.Select(pair => pair.Key + ":" + pair.Value))} jobs={state.Jobs.Count}";
	if (arg == "tap") for (int i = 0; i < 25; i++) work.PressSkip();
	if (arg == "rich") state.Days += 1e9;
	if (arg == "buy") foreach (NoWorkUpgradeKind kind in Enum.GetValues(typeof(NoWorkUpgradeKind))) if (session.Shop.CanBuy(kind)) work.Buy(kind);
	if (arg == "wait") for (int i = 0; i < int.Parse(option) * 2; i++) session.Advance(0.5);
	if (arg == "release") for (int i = 0; i < state.Jobs.Count; i++) work.Release(i);
	if (arg == "spin") work.Spin();
	if (arg == "parcel") session.OpenParcel();
	if (arg == "move") work.StartMove();
	if (arg == "perk") { if (state.Offers.Count == 0) return "NO OFFERS " + State(); work.ChoosePerk(state.Offers[0]); }
	if (arg == "alarm") work.StopAlarm();
	if (arg == "use")
	{
		// the room actions stay private to the game, so the shot reaches in
		object actions = typeof(NoWorkGame).GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Select(field => field.GetValue(work)).OfType<NoWorkRoomActions>().First();
		((NoWorkRoomActions)actions).Use((NoWorkThing)Enum.Parse(typeof(NoWorkThing), option), 0);
	}
	return "SHOWN " + State();
}
return "NO GAME mode=" + modes.CurrentMode;
