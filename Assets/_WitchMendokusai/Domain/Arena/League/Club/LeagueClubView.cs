using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	public enum LeagueClubTab
	{
		Home = 0,
		Squad = 1,
		Training = 2,
		Scout = 3,
		Season = 4,
	}

	/// <summary>팀 운영 화면의 틀. 위 줄과 탭을 갖고, 내용은 탭마다 한 쪽. 무언가 바뀌면 내용을 통째로 다시 그림</summary>
	public sealed class LeagueClubView : IDisposable
	{
		private readonly Dictionary<LeagueClubTab, ILeagueClubPage> pages;
		private readonly Dictionary<LeagueClubTab, Button> tabs = new();
		private readonly LeagueScreen screen;
		private readonly LeagueClub club;
		private readonly LeaguePortraitStudio portraits;
		private readonly Label status;
		private readonly ScrollView body;
		private LeagueClubTab current;

		public event Action MatchRequested = delegate { };
		public event Action PracticeRequested = delegate { };
		public event Action LeaveRequested = delegate { };

		public LeagueClubView(FullScreenFrame frame, LeagueHudSettings settings, LeagueClub club, LeaguePortraitStudio portraits, LeagueClubTab firstTab, string notice)
		{
			this.club = club;
			this.portraits = portraits;
			pages = new Dictionary<LeagueClubTab, ILeagueClubPage>
			{
				[LeagueClubTab.Home] = new LeagueHomePage(this, club),
				[LeagueClubTab.Squad] = new LeagueSquadPage(this, club, settings.PlanThresholdStep),
				[LeagueClubTab.Training] = new LeagueTrainingPage(this, club),
				[LeagueClubTab.Scout] = new LeagueScoutPage(this, club),
				[LeagueClubTab.Season] = new LeagueSeasonPage(club),
			};

			screen = new LeagueScreen(frame, settings, nameof(LeagueClubView), true);
			VisualElement desk = LeagueUI.Part(screen.Canvas, "wm-league-club");
			VisualElement top = LeagueUI.Part(desk, "wm-league-club__top");
			LeagueUI.Text(top, "마계 투기장 리그", "wm-league-club__title");
			status = LeagueUI.Text(top, string.Empty, "wm-league-club__status");
			screen.AddButton(top, "leave", "나가기", () => LeaveRequested());

			VisualElement tabRow = LeagueUI.Part(desk, "wm-league-club__tabs");
			AddTab(tabRow, LeagueClubTab.Home, "본부");
			AddTab(tabRow, LeagueClubTab.Squad, "편성과 작전");
			AddTab(tabRow, LeagueClubTab.Training, "훈련");
			AddTab(tabRow, LeagueClubTab.Scout, "스카우트");
			AddTab(tabRow, LeagueClubTab.Season, "대회");
			if (string.IsNullOrEmpty(notice) == false)
			{
				LeagueUI.Text(desk, notice, "wm-league-club__notice");
			}
			body = LeagueUI.Scroll(desk, "wm-league-club__body");
			Show(firstTab);
		}

		public void Dispose() => screen.Dispose();

		public void Show(LeagueClubTab tab)
		{
			current = tab;
			foreach ((LeagueClubTab key, Button button) in tabs)
			{
				button.EnableInClassList("wm-league-button--current", key == tab);
			}
			Redraw();
			screen.Focus.FocusLater(tabs[tab]);
		}

		/// <summary>팀이나 화면 상태를 바꾸고 다시 그림. 누르던 단추가 남아 있으면 포커스도 그대로</summary>
		public void Apply(Action change)
		{
			string focusedId = (screen.Panel?.focusController.focusedElement as VisualElement)?.name;
			change();
			Redraw();
			VisualElement again = string.IsNullOrEmpty(focusedId) ? null : screen.Canvas.Q(focusedId);
			screen.Focus.FocusLater(again != null && again.enabledSelf ? again : tabs[current]);
		}

		/// <summary>누르면 <see cref="Apply"/> 로 이어지는 단추</summary>
		public Button AddAction(VisualElement parent, string id, string text, Action change, bool isEnabled = true, params string[] classes)
		{
			Button button = screen.AddButton(parent, id, text, () => Apply(change), classes);
			button.SetEnabled(isEnabled);
			return button;
		}

		/// <summary>선수의 얼굴 한 칸</summary>
		public Image AddPortrait(VisualElement parent, string fighterKey, params string[] classes)
		{
			Image portrait = new() { image = portraits.Of(fighterKey), pickingMode = PickingMode.Ignore };
			portrait.AddToClassList("wm-league-portrait");
			foreach (string className in classes)
			{
				portrait.AddToClassList(className);
			}
			parent.Add(portrait);
			return portrait;
		}

		public void RequestMatch() => MatchRequested();
		public void RequestPractice() => PracticeRequested();

		/// <summary>다시 그리지 않고 화면을 옮기는 단추</summary>
		public Button AddLink(VisualElement parent, string id, string text, Action clicked, params string[] classes) =>
			screen.AddButton(parent, id, text, clicked, classes);

		private void AddTab(VisualElement row, LeagueClubTab tab, string text) =>
			tabs[tab] = screen.AddButton(row, $"tab-{tab}", text, () => Show(tab), "wm-league-club__tab");

		private void Redraw()
		{
			LeagueClubState state = club.State;
			status.text = $"{club.TeamName}, {state.Season}시즌 {LeagueText.Of(state.Competition)}, 자금 {state.Funds}";
			body.Clear();
			pages[current].Build(body.contentContainer);
		}
	}

	public interface ILeagueClubPage
	{
		void Build(VisualElement body);
	}
}
