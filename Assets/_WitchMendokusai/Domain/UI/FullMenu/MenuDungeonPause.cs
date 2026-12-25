using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 전체 화면 창이 던전에서 열려 있는 동안 게임을 멈춤. 창이 전투를 다 가리기 때문.
	/// 마을에서는 작업이 흘러야 해서 멈추지 않음
	/// </summary>
	public class MenuDungeonPause
	{
		private readonly MenuWindow window;
		private readonly TimeManager timeManager;
		// UIRoot 오브젝트를 정지 열쇠로 쓰면 다른 화면의 정지를 풀어 버림
		private readonly GameObject pauseKey;
		private bool isPausing;

		public MenuDungeonPause(MenuWindow window, TimeManager timeManager, Transform parent)
		{
			this.window = window;
			this.timeManager = timeManager;
			pauseKey = new GameObject(window.WindowId + "PauseKey");
			pauseKey.transform.SetParent(parent, false);
			window.OnOpened += Pause;
			window.OnClosed += Resume;
		}

		/// <summary>단축키로 여닫기. 레벨업 카드처럼 다른 화면이 게임을 멈춘 동안에는 그 위에 열지 않음</summary>
		public void ToggleWindow()
		{
			if (window.IsOpen == false && timeManager.IsPaused)
				return;
			window.Toggle();
		}

		/// <summary>창을 만든 쪽이 사라질 때. 열린 채 씬이 바뀌면 OnClosed 가 안 옴</summary>
		public void Dispose()
		{
			Resume();
			Object.Destroy(pauseKey);
		}

		private void Pause()
		{
			if (isPausing || DungeonManagerBridge.IsDungeon == false)
				return;
			isPausing = true;
			timeManager.Pause(pauseKey);
		}

		private void Resume()
		{
			if (isPausing == false)
				return;
			isPausing = false;
			if (TimeManager.TryGetExistingInstance(out TimeManager existingTimeManager))
				existingTimeManager.Resume(pauseKey);
		}
	}
}
