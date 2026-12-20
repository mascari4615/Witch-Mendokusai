using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>관전 화면. 이름표, 행동 순서, 사건 한 줄, 재생 단추, 결과 판. 판을 열 때 만들고 닫을 때 Dispose</summary>
	public sealed class LeagueHudView : IDisposable
	{
		private readonly LeagueHudSettings settings;
		private readonly LeagueStage stage;
		private readonly LeagueMatchRecord record;
		private readonly LeagueScreen screen;
		private readonly string resultNote;
		private readonly VisualElement world;
		private readonly List<LeagueFighterPlate> plates = new();
		private readonly VisualElement turnOrder;
		private readonly Label round;
		private readonly Label caption;
		private readonly VisualElement controls;
		private readonly Button pauseButton;
		private readonly Button speedButton;
		private readonly VisualElement result;
		private int speedIndex;

		public event Action ReplayRequested = delegate { };
		public event Action ReviewRequested = delegate { };
		public event Action LeaveRequested = delegate { };

		/// <param name="resultNote">결과 판에서 승패 아래에 붙는 한 줄 (보상이나 연습 경기 표시)</param>
		public LeagueHudView(FullScreenFrame frame, LeagueHudSettings settings, LeagueStage stage, LeagueMatchRecord record, string homeName, string awayName, string resultNote)
		{
			this.settings = settings;
			this.stage = stage;
			this.record = record;
			this.resultNote = resultNote;

			screen = new LeagueScreen(frame, settings, nameof(LeagueHudView), false);
			VisualElement canvas = screen.Canvas;
			world = LeagueUI.Part(canvas, "wm-league__world");
			VisualElement header = LeagueUI.Part(canvas, "wm-league-header");
			LeagueUI.Text(header, homeName, "wm-league-header__team", "wm-league--home");
			round = LeagueUI.Text(header, string.Empty, "wm-league-header__round");
			LeagueUI.Text(header, awayName, "wm-league-header__team", "wm-league--away");
			turnOrder = LeagueUI.Part(canvas, "wm-league-order");

			VisualElement footer = LeagueUI.Part(canvas, "wm-league-footer");
			caption = LeagueUI.Text(footer, "경기 준비", "wm-league-caption");
			controls = LeagueUI.Part(footer, "wm-league-controls");
			pauseButton = screen.AddButton(controls, "pause", string.Empty, TogglePause);
			speedButton = screen.AddButton(controls, "speed", string.Empty, CycleSpeed);
			screen.AddButton(controls, "skip", "결과로 건너뛰기", SkipToEnd);
			screen.AddButton(controls, "leave", "팀으로", () => LeaveRequested());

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
			screen.Focus.FocusLater(pauseButton);
		}

		public void Dispose()
		{
			stage.EventStarted -= OnEventStarted;
			stage.EventLanded -= OnEventLanded;
			stage.Finished -= ShowResult;
			screen.Dispose();
		}

		/// <summary>카메라가 움직인 뒤 이름표를 선수 머리 위로</summary>
		public void FollowFighters(Camera camera)
		{
			if (screen.Panel == null)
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
			Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(screen.Panel, worldPosition, camera);
			Vector2 local = screen.Canvas.WorldToLocal(panelPosition);
			element.style.left = local.x;
			element.style.top = local.y;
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
			LeagueUI.Text(turnOrder, "다음 차례", "wm-league-order__title");
			for (int i = 0; i < order.Count; i++)
			{
				Label chip = LeagueUI.Text(turnOrder, record.EntryOf(order[i]).Fighter.Name, "wm-league-order__chip",
					record.IsHome(order[i]) ? "wm-league--home" : "wm-league--away");
				chip.EnableInClassList("wm-league-order__chip--next", i == 0);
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

		// 멈춰 둔 채 건너뛰면 정지도 풀림
		private void SkipToEnd()
		{
			stage.SkipToEnd();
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
			speedButton.text = $"속도 {settings.Speeds[speedIndex]:0.#}배";
		}

		private void ShowResult()
		{
			controls.style.display = DisplayStyle.None;
			caption.style.display = DisplayStyle.None;
			world.style.display = DisplayStyle.None;
			turnOrder.style.display = DisplayStyle.None;
			result.style.display = DisplayStyle.Flex;

			LeagueUI.Text(result, LeagueText.OutcomeTitle(record.Outcome), "wm-league-result__title");
			LeagueUI.Text(result, $"행동 {record.ActionCount}번, {resultNote}", "wm-league-result__sub");
			VisualElement table = LeagueUI.Part(result, "wm-league-result__table");
			AddRow(table, "wm-league-result__head", "선수", "준 피해", "받은 피해", "회복", "기술", "남은 체력");
			foreach (LeagueFighterResult fighter in LeagueMatchSummary.Summarize(record))
			{
				AddRow(table, record.IsHome(fighter.FighterId) ? "wm-league--home" : "wm-league--away",
					record.EntryOf(fighter.FighterId).Fighter.Name,
					fighter.DamageDealt.ToString(), fighter.DamageTaken.ToString(), fighter.Healed.ToString(),
					$"{fighter.SkillsUsed}번", fighter.RemainingHealth.ToString());
			}

			if (record.Events.Any(matchEvent => matchEvent.Kind == LeagueEventKind.StatusDamage))
			{
				LeagueUI.Text(result, "화상과 중독으로 준 피해는 받은 피해에만 셈", "wm-league-hint");
			}

			VisualElement buttons = LeagueUI.Part(result, "wm-league-result__buttons");
			Button review = screen.AddButton(buttons, "review", "복기", () => ReviewRequested());
			screen.AddButton(buttons, "replay", "다시 보기", () => ReplayRequested());
			screen.AddButton(buttons, "back", "팀으로", () => LeaveRequested());
			screen.Focus.FocusLater(review);
		}

		private static void AddRow(VisualElement table, string rowClass, params string[] cells)
		{
			VisualElement row = LeagueUI.Part(table, "wm-league-result__row", rowClass);
			for (int i = 0; i < cells.Length; i++)
			{
				LeagueUI.Text(row, cells[i], "wm-league-result__cell").EnableInClassList("wm-league-result__cell--name", i == 0);
			}
		}
	}
}
