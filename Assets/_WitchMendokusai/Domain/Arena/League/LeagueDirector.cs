using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 마계 투기장 리그의 진행. 팀 운영, 관전, 복기 중 한 화면만 띄움.
	/// 공식 경기는 시작할 때 결과까지 정해져 바로 세이브에 반영. 관전 중에 나가도 결과는 그대로
	/// </summary>
	public sealed class LeagueDirector : MonoBehaviour
	{
		/// <summary>지금 보고 있는 경기. 다시 보기와 복기가 같은 기록을 씀</summary>
		private sealed class Broadcast
		{
			public LeagueMatchRecord Record;
			public List<LeagueFighterSO> Sources;
			public string OpponentName;
			public string ResultNote;
			public LeagueClubTab ReturnTab;
		}

		[SerializeField] private LeagueSettingsSO settings;
		[SerializeField] private LeagueStage stage;

		private FullScreenFrame? frame;
		private UIRoot uiRoot;
		private DataManager dataManager;
		private BaseGameUIVeil baseGameUI;
		private LeagueClub club;
		private Broadcast broadcast;
		private LeaguePortraitStudio portraits;
		private LeagueClubView clubView;
		private LeagueHudView hud;
		private LeagueReviewView review;

		public bool IsOpen => clubView != null || hud != null || review != null;

		public event Action LeaveRequested = delegate { };

		public void Construct(UIRoot root, DataManager data, ObjectPoolManager pool)
		{
			uiRoot = root;
			dataManager = data;
			stage.Construct(pool);
			baseGameUI = new BaseGameUIVeil(root);
		}

		public void Open()
		{
			frame ??= LeagueScreen.CreateFrame(uiRoot, settings.Hud);
			baseGameUI.Hide();
			portraits = LeaguePortraitStudio.Create(transform, settings.Fighters, settings.Portrait);
			club = LoadClub(out string notice);
			ShowClub(LeagueClubTab.Home, notice);
		}

		public void Close()
		{
			CloseScreens();
			stage.Clear();
			Destroy(portraits.gameObject);
			baseGameUI.Restore();
			AudioManager.RequestMusic(MusicState.World);
			dataManager.SaveManager.SaveData();
		}

		/// <summary>취소 키. 관전과 복기에서는 팀으로, 팀 화면에서는 리그를 나감</summary>
		public void Back()
		{
			if (clubView != null)
			{
				LeaveRequested();
				return;
			}
			ShowClub(broadcast.ReturnTab);
		}

		/// <param name="notice">팀 화면에 한 번 띄울 알림. 없으면 빈 글</param>
		private LeagueClub LoadClub(out string notice)
		{
			LeagueCatalog catalog = settings.CreateCatalog();
			LeagueSave save = dataManager.FeatureSave<ArenaSaveSlice>().League;
			notice = string.Empty;
			if (save.Club != null && LeagueClub.CanLoad(catalog, save.Club) == false)
			{
				Debug.LogWarning("저장된 리그 팀이 지금 명부와 맞지 않아 따로 보관하고 새 팀으로 시작함", this);
				notice = "선수 명부가 바뀌어 예전 팀은 따로 보관하고 새 팀으로 시작합니다";
				save.SetAsideClubs.Add(save.Club);
				save.Club = null;
			}
			save.Club ??= LeagueClub.CreateState(catalog);
			return new LeagueClub(catalog, save.Club, settings.StartingTeam.TeamName);
		}

		private void ShowClub(LeagueClubTab tab, string notice = "")
		{
			CloseScreens();
			stage.Clear();
			AudioManager.RequestMusic(MusicState.World);
			clubView = new LeagueClubView(frame.Value, settings.Hud, club, portraits, tab, notice);
			clubView.MatchRequested += PlayOfficialMatch;
			clubView.PracticeRequested += PlayPractice;
			clubView.LeaveRequested += Back;
		}

		private void PlayOfficialMatch()
		{
			broadcast = CreateBroadcast(LeagueClubTab.Home);
			LeagueResultSummary summary = club.Settle(broadcast.Record.Outcome);
			broadcast.ResultNote = $"보상 {summary.Reward}";
			dataManager.SaveManager.SaveData();
			ShowMatch();
		}

		private void PlayPractice()
		{
			broadcast = CreateBroadcast(LeagueClubTab.Squad);
			broadcast.ResultNote = "연습 경기라 기록과 보상 없음";
			ShowMatch();
		}

		// 결과를 반영하기 전에 부름. 반영하면 다음 상대와 성장이 바뀜
		private Broadcast CreateBroadcast(LeagueClubTab returnTab)
		{
			LeagueOpponent opponent = club.NextOpponent;
			return new Broadcast
			{
				Record = LeagueSimulator.Run(club.CreateMatch()),
				Sources = club.State.Lineup.Concat(opponent.Lineup).Select(slot => settings.FindFighter(slot.FighterKey)).ToList(),
				OpponentName = opponent.Name,
				ReturnTab = returnTab,
			};
		}

		private void ShowMatch()
		{
			CloseScreens();
			AudioManager.RequestMusic(MusicState.Dungeon);
			stage.Begin(broadcast.Record, broadcast.Sources, settings.Stage);
			hud = new LeagueHudView(frame.Value, settings.Hud, stage, broadcast.Record, club.TeamName, broadcast.OpponentName, broadcast.ResultNote);
			hud.ReplayRequested += ShowMatch;
			hud.ReviewRequested += ShowReview;
			hud.LeaveRequested += Back;
		}

		private void ShowReview()
		{
			CloseScreens();
			review = new LeagueReviewView(frame.Value, settings.Hud, broadcast.Record);
			review.ReplayRequested += ShowMatch;
			review.LeaveRequested += Back;
		}

		private void CloseScreens()
		{
			clubView?.Dispose();
			hud?.Dispose();
			review?.Dispose();
			clubView = null;
			hud = null;
			review = null;
		}

		private void LateUpdate()
		{
			Camera viewCamera = ViewCameraResolver.Current;
			if (hud != null && viewCamera != null)
			{
				hud.FollowFighters(viewCamera);
			}
		}
	}
}
