using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>마계 투기장 리그의 진행. 열면 경기를 계산해 무대와 화면에 잇고, 닫으면 본편 상태로 되돌림</summary>
	public sealed class LeagueDirector : MonoBehaviour
	{
		[SerializeField] private LeagueSettingsSO settings;
		[SerializeField] private LeagueStage stage;

		private UIRoot uiRoot;
		private BaseGameUIVeil baseGameUI;
		private LeagueHudView hud;

		public bool IsMatchRunning => stage.IsRunning;

		public event Action LeaveRequested = delegate { };

		public void Construct(UIRoot root)
		{
			uiRoot = root;
			baseGameUI = new BaseGameUIVeil(root);
		}

		public void Open()
		{
			baseGameUI.Hide();
			StartMatch();
		}

		public void Close()
		{
			CloseHud();
			stage.Clear();
			baseGameUI.Restore();
		}

		/// <summary>취소 키. 열린 창이 없으면 리그를 나감</summary>
		public void Back() => LeaveRequested();

		private void StartMatch()
		{
			CloseHud();
			LeagueMatchRecord record = LeagueSimulator.Run(settings.CreateSetup());
			List<LeagueFighterSO> sources = settings.Home.Members.Concat(settings.Away.Members).Select(member => member.Source).ToList();
			stage.Begin(record, sources, settings.Stage);
			hud = new LeagueHudView(uiRoot, settings.Hud, stage, record, settings.Home.TeamName, settings.Away.TeamName);
			hud.ReplayRequested += StartMatch;
			hud.LeaveRequested += Back;
		}

		private void CloseHud()
		{
			hud?.Dispose();
			hud = null;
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
