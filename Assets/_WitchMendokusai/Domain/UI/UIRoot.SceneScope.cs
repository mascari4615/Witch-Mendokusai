using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 씬 전환 시 전역 UIRoot 에 남은 씬 소속 VisualElement 와 동적 컴포넌트 중앙 정리
	// - 영구 뷰만 MarkPersistent(또는 CreateFullScreenFrame persistent: true) 등록
	// - 미등록 요소와 씬에서 AddComponent 한 컴포넌트는 씬 언로드 때 자동 분리 및 파괴
	public partial class UIRoot
	{
		private readonly HashSet<VisualElement> persistentElements = new();
		private readonly HashSet<Component> permanentComponents = new();

		public void MarkPersistent(VisualElement element)
		{
			if (element != null)
				persistentElements.Add(element);
		}

		public bool IsPersistent(VisualElement element)
			=> element != null && persistentElements.Contains(element);

		public void CapturePermanentComponents()
		{
			foreach (Component component in GetComponents<Component>())
			{
				if (component != null)
					permanentComponents.Add(component);
			}
		}

		private void OnSceneUnloaded(Scene scene) => EvictSceneScopedUI();

		public void EvictSceneScopedUI()
		{
			EvictDynamicSceneComponents();

			SweepLayer(HudLayer);
			SweepLayer(ModeHudLayer);
			SweepLayer(WindowsLayer);
			SweepLayer(ScreenLayer);
			SweepLayer(OverlayLayer);
			SweepLayer(TooltipLayer);

			ResetLayerOverrides(HudLayer);
			ResetLayerOverrides(ModeHudLayer);
			ResetLayerOverrides(WindowsLayer);

			persistentElements.RemoveWhere(element => element == null || element.parent == null);

			windowManager?.SetNavigating(false);
			holdingManager?.ReturnHeld(null);
			MenuConfirmView?.Dismiss();
			SettingView?.CloseForSceneUnload();
			FullMenuView?.Close();
			MagicBookView?.Close();
			MultiplayerLobbyController.Instance?.Close();
			KeybindHelpView?.CloseIfAutoOpened();
		}

		private void EvictDynamicSceneComponents()
		{
			if (permanentComponents.Count == 0)
				return;

			Component[] currentComponents = GetComponents<Component>();
			for (int i = currentComponents.Length - 1; i >= 0; i--)
			{
				Component component = currentComponents[i];
				if (component == null || component == this || component is Transform || component is UIDocument)
					continue;
				if (permanentComponents.Contains(component))
					continue;

				if (Application.isPlaying)
					Destroy(component);
				else
					DestroyImmediate(component);
			}
		}

		private void SweepLayer(VisualElement layer)
		{
			if (layer == null)
				return;

			for (int i = layer.childCount - 1; i >= 0; i--)
			{
				VisualElement child = layer[i];
				if (persistentElements.Contains(child))
					continue;

				UnregisterBleedSubtree(child);
				child.RemoveFromHierarchy();
			}
		}

		private void UnregisterBleedSubtree(VisualElement element)
		{
			if (element == null)
				return;

			fullBleedElements.Remove(element);
			horizontalOnlyBleed.Remove(element);
			frameContents.Remove(element);

			int count = element.childCount;
			for (int i = 0; i < count; i++)
				UnregisterBleedSubtree(element[i]);
		}

		private static void ResetLayerOverrides(VisualElement layer)
		{
			if (layer == null)
				return;

			layer.style.display = StyleKeyword.Null;
			layer.style.opacity = StyleKeyword.Null;
		}
	}
}
