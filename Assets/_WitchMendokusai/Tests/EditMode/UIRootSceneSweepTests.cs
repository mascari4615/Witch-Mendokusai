using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai.Tests
{
	public sealed class UIRootSceneSweepTests
	{
		private sealed class DummyPermanentView : MonoBehaviour
		{
		}

		private sealed class DummySceneView : MonoBehaviour
		{
		}

		[Test]
		public void EvictSceneScopedUI_RemovesSceneElementsAndPreservesPersistentOnes()
		{
			GameObject host = new("UIRootSweepTestHost");
			try
			{
				UIRoot uiRoot = host.AddComponent<UIRoot>();
				VisualElement panelRoot = new();
				uiRoot.InitializeLayers(panelRoot);

				VisualElement persistentClock = new() { name = "WorldClock" };
				uiRoot.HudLayer.Add(persistentClock);
				uiRoot.MarkPersistent(persistentClock);

				VisualElement leakedHotbar = new() { name = "Hotbar" };
				VisualElement leakedSkillHud = new() { name = "RunEquipmentHud" };
				uiRoot.HudLayer.Add(leakedHotbar);
				uiRoot.HudLayer.Add(leakedSkillHud);

				VisualElement leakedModeHud = new() { name = "HomesteadHud" };
				uiRoot.ModeHudLayer.Add(leakedModeHud);

				VisualElement persistentHelp = new() { name = "KeybindHelp" };
				uiRoot.WindowsLayer.Add(persistentHelp);
				uiRoot.MarkPersistent(persistentHelp);

				VisualElement leakedInventory = new() { name = "InventoryWindow" };
				uiRoot.WindowsLayer.Add(leakedInventory);

				FullScreenFrame persistentMenu = uiRoot.CreateFullScreenFrame(uiRoot.ScreenLayer, "FullMenu", persistent: true);
				FullScreenFrame leakedShop = uiRoot.CreateFullScreenFrame(uiRoot.ScreenLayer, "UIShopToolkit");

				VisualElement leakedBanner = new() { name = "BannerFx" };
				uiRoot.OverlayLayer.Add(leakedBanner);

				VisualElement persistentTooltip = new() { name = "TooltipView" };
				uiRoot.TooltipLayer.Add(persistentTooltip);
				uiRoot.MarkPersistent(persistentTooltip);

				VisualElement leakedUnitTooltip = new() { name = "UnitTooltip" };
				uiRoot.TooltipLayer.Add(leakedUnitTooltip);

				// 대화나 모드 HUD 숨김으로 바뀐 층 인라인 스타일도 씬 전환 후 원복 대상
				uiRoot.HudLayer.style.display = DisplayStyle.None;
				uiRoot.HudLayer.style.opacity = 0f;
				uiRoot.WindowsLayer.style.display = DisplayStyle.None;

				uiRoot.EvictSceneScopedUI();

				Assert.That(persistentClock.parent, Is.SameAs(uiRoot.HudLayer));
				Assert.That(leakedHotbar.parent, Is.Null);
				Assert.That(leakedSkillHud.parent, Is.Null);
				Assert.That(leakedModeHud.parent, Is.Null);

				Assert.That(persistentHelp.parent, Is.SameAs(uiRoot.WindowsLayer));
				Assert.That(leakedInventory.parent, Is.Null);

				Assert.That(persistentMenu.Root.parent, Is.SameAs(uiRoot.ScreenLayer));
				Assert.That(leakedShop.Root.parent, Is.Null);

				Assert.That(uiRoot.HoldingOverlay.parent, Is.SameAs(uiRoot.OverlayLayer));
				Assert.That(leakedBanner.parent, Is.Null);

				Assert.That(persistentTooltip.parent, Is.SameAs(uiRoot.TooltipLayer));
				Assert.That(leakedUnitTooltip.parent, Is.Null);

				Assert.That(uiRoot.HudLayer.style.display.keyword, Is.EqualTo(StyleKeyword.Null));
				Assert.That(uiRoot.HudLayer.style.opacity.keyword, Is.EqualTo(StyleKeyword.Null));
				Assert.That(uiRoot.WindowsLayer.style.display.keyword, Is.EqualTo(StyleKeyword.Null));
			}
			finally
			{
				Object.DestroyImmediate(host);
			}
		}

		[Test]
		public void EvictSceneScopedUI_DestroysDynamicSceneComponentsAndKeepsPermanentOnes()
		{
			GameObject host = new("UIRootComponentSweepTestHost");
			try
			{
				DummyPermanentView permanentView = host.AddComponent<DummyPermanentView>();
				UIRoot uiRoot = host.AddComponent<UIRoot>();
				uiRoot.CapturePermanentComponents();

				DummySceneView leakedSceneView = host.AddComponent<DummySceneView>();

				uiRoot.EvictSceneScopedUI();

				Assert.That(permanentView != null, Is.True);
				Assert.That(leakedSceneView == null, Is.True);
			}
			finally
			{
				Object.DestroyImmediate(host);
			}
		}

		[Test]
		public void RunEquipmentHudBinder_Hide_DetachesFromHudLayer()
		{
			GameObject host = new("UIRootBinderTestHost");
			try
			{
				UIRoot uiRoot = host.AddComponent<UIRoot>();
				VisualElement panelRoot = new();
				uiRoot.InitializeLayers(panelRoot);

				RunEquipmentHudBinder binder = new();
				uiRoot.HudLayer.Add(binder.Hud);
				Assert.That(binder.Hud.parent, Is.SameAs(uiRoot.HudLayer));

				binder.Hide();
				Assert.That(binder.Hud.parent, Is.Null);
			}
			finally
			{
				Object.DestroyImmediate(host);
			}
		}
	}
}
