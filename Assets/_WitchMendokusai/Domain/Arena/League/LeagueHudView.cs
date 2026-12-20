using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>관전 화면. 이름표, 행동 순서, 사건 한 줄, 재생 단추, 결과 판. 판을 열 때 만들고 닫을 때 Dispose</summary>
	public sealed class LeagueHudView : IDisposable
	{
		private const string NAV_CLASS = "wm-league-nav";

		private readonly LeagueHudSettings settings;
		private readonly LeagueStage stage;
		private readonly LeagueMatchRecord record;
		private readonly VisualElement root;
		private readonly VisualElement canvas;
		private readonly VisualElement world;
		private readonly List<LeagueFighterPlate> plates = new();
		private readonly VisualElement turnOrder;
		private readonly Label round;
		private readonly Label caption;
		private readonly VisualElement controls;
		private readonly Button pauseButton;
		private readonly Button speedButton;
		private readonly VisualElement result;
		private readonly MenuFocus focus;
		private int speedIndex;

		public event Action ReplayRequested = delegate { };
		public event Action LeaveRequested = delegate { };

		public LeagueHudView(UIRoot uiRoot, LeagueHudSettings settings, LeagueStage stage, LeagueMatchRecord record, string homeName, string awayName)
		{
			this.settings = settings;
			this.stage = stage;
			this.record = record;

			root = new VisualElement { name = nameof(LeagueHudView), pickingMode = PickingMode.Ignore };
			root.AddToClassList("wm-fullmenu-palette");
			root.AddToClassList("wm-league");
			foreach (StyleSheet style in settings.Styles)
			{
				root.styleSheets.Add(style);
			}
			canvas = LeagueUI.Part(root, "wm-league__canvas");
			root.RegisterCallback<GeometryChangedEvent>(_ => MenuStage.Fit(root, canvas, settings.ReferenceHeight, settings.MinimumWidth));
			focus = new MenuFocus(root, NAV_CLASS, () => root.panel != null, () => settings.FocusOverlapTolerance, () => settings.FocusAcrossWeight)
			{
				FocusFirst = FocusFirst,
			};

			world = LeagueUI.Part(canvas, "wm-league__world");
			VisualElement header = LeagueUI.Part(canvas, "wm-league-header");
			LeagueUI.Text(header, homeName, "wm-league-header__team", "wm-league--home");
			round = LeagueUI.Text(header, string.Empty, "wm-league-header__round");
			LeagueUI.Text(header, awayName, "wm-league-header__team", "wm-league--away");
			turnOrder = LeagueUI.Part(canvas, "wm-league-order");

			VisualElement footer = LeagueUI.Part(canvas, "wm-league-footer");
			caption = LeagueUI.Text(footer, "경기 준비", "wm-league-caption");
			controls = LeagueUI.Part(footer, "wm-league-controls");
			pauseButton = AddButton(controls, string.Empty, TogglePause);
			speedButton = AddButton(controls, string.Empty, CycleSpeed);
			AddButton(controls, "결과 보기", stage.SkipToEnd);
			AddButton(controls, "나가기", () => LeaveRequested());

			result = LeagueUI.Part(canvas, "wm-league-result");
			result.style.display = DisplayStyle.None;

			for (int i = 0; i < record.InitialFighters.Count; i++)
			{
				LeagueFighterPlate plate = new(record.EntryOf(i).Fighter, record.IsHome(i), record.Setup.Rules.MaxCharge);
				plates.Add(plate);
				world.Add(plate);
			}
			ShowState(1, record.InitialFighters, record.InitialTurnOrder);
			stage.Speed = settings.Speeds[speedIndex];
			RefreshControls();

			stage.EventStarted += OnEventStarted;
			stage.EventLanded += OnEventLanded;
			stage.Finished += ShowResult;
			uiRoot.ModeHudLayer.Add(root);
		}

		public void Dispose()
		{
			stage.EventStarted -= OnEventStarted;
			stage.EventLanded -= OnEventLanded;
			stage.Finished -= ShowResult;
			root.RemoveFromHierarchy();
		}

		/// <summary>카메라가 움직인 뒤 이름표를 선수 머리 위로</summary>
		public void FollowFighters(Camera camera)
		{
			if (root.panel == null)
			{
				return;
			}
			for (int i = 0; i < plates.Count; i++)
			{
				PlaceAt(plates[i], stage.Actors[i].Position + Vector3.up * settings.PlateHeight, camera);
			}
		}

		private void PlaceAt(VisualElement element, Vector3 worldPosition, Camera camera)
		{
			Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, worldPosition, camera);
			Vector2 local = canvas.WorldToLocal(panelPosition);
			element.style.left = local.x;
			element.style.top = local.y;
		}

		private Button AddButton(VisualElement parent, string text, Action clicked)
		{
			Button button = LeagueUI.Button(parent, text, clicked);
			focus.Register(button);
			return button;
		}

		private void OnEventStarted(LeagueMatchEvent matchEvent)
		{
			caption.text = LeagueText.Describe(record, matchEvent);
			for (int i = 0; i < plates.Count; i++)
			{
				plates[i].EnableInClassList("wm-league-plate--acting", i == matchEvent.ActorId);
			}
		}

		private void OnEventLanded(LeagueMatchEvent matchEvent)
		{
			ShowState(matchEvent.Round, matchEvent.Fighters, matchEvent.TurnOrder);
			if (matchEvent.Kind is LeagueEventKind.Attack or LeagueEventKind.StatusDamage)
			{
				PopNumber(matchEvent, matchEvent.Amount.ToString(), matchEvent.HasAdvantage ? "wm-league-number--strong" : "wm-league-number--damage");
			}
			else if (matchEvent.Kind == LeagueEventKind.Support && matchEvent.Amount > 0)
			{
				PopNumber(matchEvent, $"+{matchEvent.Amount}", "wm-league-number--heal");
			}
		}

		private void ShowState(int roundNumber, IReadOnlyList<LeagueFighterSnapshot> fighters, IReadOnlyList<int> order)
		{
			round.text = $"{roundNumber}라운드";
			for (int i = 0; i < plates.Count; i++)
			{
				plates[i].Show(fighters[i]);
			}
			turnOrder.Clear();
			foreach (int fighterId in order)
			{
				LeagueUI.Text(turnOrder, record.EntryOf(fighterId).Fighter.Name, "wm-league-order__chip",
					record.IsHome(fighterId) ? "wm-league--home" : "wm-league--away");
			}
		}

		private void PopNumber(LeagueMatchEvent matchEvent, string text, string kindClass)
		{
			Label number = LeagueUI.Text(world, text, "wm-league-number", kindClass);
			PlaceAt(number, stage.Actors[matchEvent.TargetId].Position + Vector3.up * settings.NumberHeight, ViewCameraResolver.Current);
			// 첫 배치 다음 프레임에 클래스를 붙여야 떠오르는 움직임이 걸림
			number.schedule.Execute(() => number.AddToClassList("wm-league-number--rise"));
			number.schedule.Execute(number.RemoveFromHierarchy).StartingIn(settings.NumberMilliseconds);
		}

		private void TogglePause()
		{
			stage.IsPaused = stage.IsPaused == false;
			RefreshControls();
		}

		private void CycleSpeed()
		{
			speedIndex = (speedIndex + 1) % settings.Speeds.Count;
			stage.Speed = settings.Speeds[speedIndex];
			RefreshControls();
		}

		private void RefreshControls()
		{
			pauseButton.text = stage.IsPaused ? "계속" : "일시 정지";
			speedButton.text = $"{settings.Speeds[speedIndex]:0.#}배속";
		}

		private void ShowResult()
		{
			controls.style.display = DisplayStyle.None;
			caption.style.display = DisplayStyle.None;
			world.style.display = DisplayStyle.None;
			turnOrder.style.display = DisplayStyle.None;
			result.style.display = DisplayStyle.Flex;

			LeagueUI.Text(result, LeagueText.OutcomeTitle(record.Outcome), "wm-league-result__title");
			LeagueUI.Text(result, $"행동 {record.ActionCount}번", "wm-league-result__sub");
			VisualElement table = LeagueUI.Part(result, "wm-league-result__table");
			AddRow(table, "wm-league-result__head", "선수", "준 피해", "받은 피해", "회복", "기술", "남은 체력");
			foreach (LeagueFighterResult fighter in LeagueMatchSummary.Summarize(record))
			{
				AddRow(table, record.IsHome(fighter.FighterId) ? "wm-league--home" : "wm-league--away",
					record.EntryOf(fighter.FighterId).Fighter.Name,
					fighter.DamageDealt.ToString(), fighter.DamageTaken.ToString(), fighter.Healed.ToString(),
					$"{fighter.SkillsUsed}번", fighter.RemainingHealth.ToString());
			}

			VisualElement buttons = LeagueUI.Part(result, "wm-league-result__buttons");
			AddButton(buttons, "다시 보기", () => ReplayRequested());
			AddButton(buttons, "나가기", () => LeaveRequested());
			focus.FocusWhenReady();
		}

		private static void AddRow(VisualElement table, string rowClass, params string[] cells)
		{
			VisualElement row = LeagueUI.Part(table, "wm-league-result__row", rowClass);
			foreach (string cell in cells)
			{
				LeagueUI.Text(row, cell, "wm-league-result__cell");
			}
		}

		private bool FocusFirst()
		{
			List<VisualElement> candidates = focus.Collect();
			if (candidates.Count == 0)
			{
				return false;
			}
			candidates[0].Focus();
			return true;
		}
	}
}
