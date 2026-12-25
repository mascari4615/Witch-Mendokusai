using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 패널 묶음 (UINPC) 이 여닫는 전체 화면 창. UIManager.CreateToolkitPanel 로 만듦.
	/// 창을 닫으면 (닫기 버튼, 취소 키, 다른 창 열림) 묶음의 현재 패널도 비움
	/// </summary>
	public abstract class MenuWindowPanel : MonoBehaviour, IUIPanel
	{
		public abstract string Name { get; }
		/// <summary>창 구분용. 화면에는 안 보임</summary>
		protected abstract string WindowId { get; }
		public virtual Sprite PanelIcon => null;
		public bool IsFullscreen => true;

		// 자식이 자기 Construct 를 가지므로 필드 주입 (UIToolkitPanel 과 같은 이유)
		[Inject] internal UIRoot uiRoot;

		protected MenuWindow Window { get; private set; }

		/// <summary>창 안을 만듦 (한 번). 닫기 버튼도 여기서, 겹치는 칸보다 뒤에</summary>
		protected abstract void Build();

		public abstract void UpdateUI();

		public virtual void SetNPC(NPCObject npc) { }

		public void Init(IUIPanelGroup group)
		{
			Window = new MenuWindow(uiRoot, WindowId);
			Build();
			Window.OnClosed += group.ClosePanel;
		}

		public void SetActive(bool newActive)
		{
			if (newActive == Window.IsOpen)
				return;
			if (newActive)
				Window.Open();
			else
				Window.Close();
		}

		protected virtual void OnDestroy() => Window?.RemoveFromHierarchy();
	}
}
