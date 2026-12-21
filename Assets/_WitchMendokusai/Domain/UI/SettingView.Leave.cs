using System;
using UnityEngine;

namespace WitchMendokusai
{
	// SettingView.cs 의 Leave 조각. 같은 클래스의 partial. 상태(필드)는 원본 파일에.
	// 전체 메뉴의 던전 포기, 로비로, 게임 종료와 설정창의 끼임 탈출
	// 확인은 메뉴 위에 따로 뜨는 팝업 (MenuConfirmView). 설정창은 열지 않음 (2026-11-23 전에는 설정창의 확인 자리를 빌려 설정창이 같이 열렸음)
	// 취소하면 팝업만 닫혀 메뉴가 그대로, 수락하면 closeMenu 로 메뉴를 닫고 동작
	public partial class SettingView
	{
		/// <summary> 전체 메뉴와 같은 버튼에 붙는 툴팁. 버튼 글자는 짧게 </summary>
		public const string LOBBY_TOOLTIP = "저장하고 로비 (시작 화면) 로 갑니다";

		/// <summary> 전체 메뉴의 던전 포기. 이번 판을 패배로 끝낼지 묻는 창 </summary>
		public void RequestDungeonExit(Action closeMenu)
			=> OpenConfirmFromMenu(closeMenu, "던전을 포기할까요?", "이번 판은 패배로 끝납니다.", "포기", OnDungeonExit);

		/// <summary> 전체 메뉴의 던전 즉석 재시작. 마을을 거치지 않고 현재 던전을 즉시 재도전 </summary>
		public void RequestDungeonQuickRetry(Action closeMenu)
			=> OpenConfirmFromMenu(closeMenu, "던전을 바로 재시작할까요?", "진행 중인 판을 접고 같은 던전을 즉시 다시 시작합니다.", "재시작", OnDungeonQuickRetry);

		private static void OnDungeonQuickRetry()
		{
			if (DungeonManager.TryGetExistingInstance(out DungeonManager mgr))
				mgr.QuickRetryDuringRun();
		}

		/// <summary> 전체 메뉴의 게임 종료 </summary>
		public void OpenQuitConfirm(Action closeMenu)
			=> OpenConfirmFromMenu(closeMenu, "게임을 종료할까요?", "진행 중인 내용은 저장 시점까지만 남습니다.", "종료", OnQuit);

		/// <summary>
		/// 전체 메뉴의 로비로. 던전 판이 진행 중이면 포기 확인 창을 띄움. 마을에서는 확인 없이 바로 이동
		/// </summary>
		public void RequestReturnToLobby(Action closeMenu)
		{
			if (LobbyManager.IsRunInProgress == false)
			{
				closeMenu();
				ReturnToLobby();
				return;
			}
			OpenConfirmFromMenu(closeMenu, "로비로 갈까요?", "진행 중인 던전은 포기합니다. 판에서 주운 것은 남고 끝날 때 받는 정산은 없습니다.", "포기하고 로비로", ReturnToLobby);
		}

		private void OpenConfirmFromMenu(Action closeMenu, string title, string description, string acceptLabel, Action action)
			=> uiRoot.MenuConfirmView.Ask(title, description, acceptLabel, () =>
			{
				closeMenu();
				action();
			});

		private void OnDungeonExit()
		{
			if (playerObject == null)
				return;
			playerObject.ReceiveDamage(new DamageInfo
			{
				damage = 9999,
				type = DamageType.Critical,
				damageSource = playerObject,
				equipmentDataId = DamageInfo.NO_DATA_ID,
				skillDataId = DamageInfo.NO_DATA_ID,
				ignoreInvincible = true,
			});
		}

		// 설정창의 끼임 탈출. 확인 뒤 설정창을 닫고 (전체 메뉴로 돌아가지 않음) 지금 스테이지에 들어선 자리로
		private void AskUnstuck() => AskConfirmWithSound(
			WMLoc.UI("setting.general.unstuck_confirm_title"),
			WMLoc.UI("setting.general.unstuck_confirm_desc"),
			WMLoc.UI("setting.general.unstuck_confirm_accept"),
			OnUnstuck);

		private void OnUnstuck()
		{
			if (CanUnstuck(out StageManager stageManager) == false)
				return;
			Close(false);
			stageManager.ReturnToEntry();
		}

		// 스테이지 안에서만. 시작 화면에서는 버튼을 잠금
		private static bool CanUnstuck(out StageManager stageManager)
			=> StageManager.TryGetExistingInstance(out stageManager) && stageManager.CurStageObject != null;

		private void SyncUnstuck()
		{
			bool canUnstuck = CanUnstuck(out StageManager _);
			unstuckButton.SetEnabled(canUnstuck);
			unstuckButton.text = WMLoc.UI(canUnstuck ? "setting.general.unstuck" : "setting.general.unstuck_blocked");
		}

		private void OnQuit() => Application.Quit();

		private void ReturnToLobby()
		{
			LobbyManager.ReturnFromWorld(dataManager, inputManager);
		}

		// 씬 전환 시 전체 메뉴 재오픈 없이 설정창만 즉시 정리 (SettingView.cs 줄 수 상한 분리)
		public void CloseForSceneUnload()
		{
			if (IsOpen == false)
				return;
			if (IsConfirmOpen)
				CancelConfirm();
			Close(false);
		}

		// 확인 창이 뜬 사이 씬이 바뀔 수 있어 실행할 때 다시 봄
		private void OnClearData()
		{
			SyncClearData();
			if (CanClearData == false)
			{
				Debug.LogWarning($"[{nameof(SettingView)}] 시작 화면이 아니라 세이브 초기화 생략");
				return;
			}
			dataManager.CreateNewGameData();
		}

		// 로비에서, 데이터를 다 읽은 뒤에만. 월드의 화면과 판은 옛 데이터를 들고 있어 거기서 지우면 던전 퀘스트가 빠짐
		private bool CanClearData => LobbyManager.Instance != null && dataManager.IsDataLoaded;

		private void SyncClearData()
		{
			clearDataButton.SetEnabled(CanClearData);
			clearDataButton.text = WMLoc.UI(CanClearData ? "setting.general.clear_data" : "setting.general.clear_data_blocked");
		}
	}
}
