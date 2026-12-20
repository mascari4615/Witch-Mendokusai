using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 게임 속 게임이 열린 동안 본편 화면을 통째로 가림. 판이 끝나면 가리기 전 상태로 되돌림.
	/// UI Toolkit 층 (HudLayer, WindowsLayer) 과 씬의 uGUI 캔버스 두 갈래를 모두 덮음
	/// </summary>
	public sealed class BaseGameUIVeil
	{
		private readonly UIRoot uiRoot;
		private readonly List<Canvas> hiddenCanvases = new();
		private StyleEnum<DisplayStyle> previousHudDisplay;
		private StyleEnum<DisplayStyle> previousWindowsDisplay;
		private bool isHidden;

		public BaseGameUIVeil(UIRoot uiRoot)
		{
			this.uiRoot = uiRoot;
		}

		/// <summary>이미 가렸으면 무시. 다시 재면 가린 상태를 원래 상태로 기억하게 됨</summary>
		public void Hide()
		{
			if (isHidden)
			{
				return;
			}
			isHidden = true;
			previousHudDisplay = uiRoot.HudLayer.style.display;
			previousWindowsDisplay = uiRoot.WindowsLayer.style.display;
			uiRoot.HudLayer.style.display = DisplayStyle.None;
			uiRoot.WindowsLayer.style.display = DisplayStyle.None;

			foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
			{
				// 중첩 캔버스는 부모가 꺼지면 같이 사라짐
				if (canvas.isRootCanvas && canvas.enabled)
				{
					canvas.enabled = false;
					hiddenCanvases.Add(canvas);
				}
			}
		}

		public void Restore()
		{
			if (isHidden == false)
			{
				return;
			}
			isHidden = false;
			uiRoot.HudLayer.style.display = previousHudDisplay;
			uiRoot.WindowsLayer.style.display = previousWindowsDisplay;
			foreach (Canvas canvas in hiddenCanvases)
			{
				// 판 도중 씬이 바뀌면 사라진 캔버스가 있을 수 있음
				if (canvas != null)
				{
					canvas.enabled = true;
				}
			}
			hiddenCanvases.Clear();
		}
	}
}
