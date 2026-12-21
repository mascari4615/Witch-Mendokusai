using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 강화 카드를 World Space 패널로 3D 에 세워 원근 카메라로 찍고, 그 그림을 화면의 바탕과 글자 사이에 깖.
	// 화면 안의 원래 카드 (proxy) 는 투명하게 남아 눌림, 가리킴, 포커스를 받고, 3D 카드는 그 자리와 상태를 따라감.
	// 만드는 법: memo/wm/systems/ui-world-space-3d.md
	public sealed class CardTiltStage : IDisposable
	{
		private const string WORLD_CLASS = "wm-cardtip--world";
		private const string LIT_CLASS = "wm-cardtip--lit";
		private const string BANNING_CLASS = "wm-cardchoice--banning";
		private const int DEPTH_BITS = 24;

		private sealed class Card
		{
			public CardTooltipElement Proxy;
			public CardTooltipElement Mirror;
			public GameObject Panel;
			public VisualElement Root;
		}

		private readonly CardTiltSettings settings;
		private readonly VisualElement screen;
		private readonly VisualElement view;
		private readonly List<Card> cards = new();
		private GameObject stage;
		private Camera camera;
		private RenderTexture texture;

		public CardTiltStage(CardTiltSettings settings, VisualElement screen)
		{
			this.settings = settings;
			this.screen = screen;
			view = new VisualElement { pickingMode = PickingMode.Ignore };
			view.style.position = Position.Absolute;
			view.style.left = 0;
			view.style.right = 0;
			view.style.top = 0;
			view.style.bottom = 0;
			screen.Insert(0, view);
			view.schedule.Execute(Tick).Every(0);
		}

		public void Add(CardTooltipElement proxy, CardTooltipModel model, Sprite sprite)
		{
			EnsureStage();

			CardTooltipElement mirror = new() { focusable = false, pickingMode = PickingMode.Ignore };
			mirror.AddToClassList(WORLD_CLASS);
			mirror.Bind(model, sprite);
			mirror.style.visibility = Visibility.Hidden;

			// PanelSettings 를 먼저 넣고 켜야 처음부터 월드 패널로 만들어짐
			GameObject panel = new("CardTiltPanel");
			panel.SetActive(false);
			panel.transform.SetParent(stage.transform, false);
			PanelRenderer renderer = panel.AddComponent<PanelRenderer>();
			renderer.panelSettings = settings.PanelSettings;
			// 고정 크기 (1920x1080) 면 카드가 왼쪽 위에 놓임
			renderer.worldSpaceSizeMode = WorldSpaceSizeMode.Dynamic;
			renderer.pivotReferenceSize = PivotReferenceSize.Layout;

			Card card = new() { Proxy = proxy, Mirror = mirror, Panel = panel };
			// PanelRenderer 의 뿌리는 UI 를 읽은 뒤에 알림으로만 받음
			renderer.RegisterUIReloadCallback((_, root, _) =>
			{
				card.Root = root;
				root.Clear();
				root.pickingMode = PickingMode.Ignore;
				CopyStyleSheets(proxy, root);
				root.Add(mirror);
			});
			panel.SetActive(true);

			proxy.Face.style.opacity = 0f;
			cards.Add(card);
		}

		public void Clear()
		{
			foreach (Card card in cards)
				UnityEngine.Object.Destroy(card.Panel);
			cards.Clear();
			if (camera != null)
				camera.enabled = false;
			view.style.backgroundImage = new StyleBackground(StyleKeyword.None);
		}

		public void Dispose()
		{
			Clear();
			ReleaseTexture();
			if (stage != null)
				UnityEngine.Object.Destroy(stage);
		}

		private void EnsureStage()
		{
			if (stage == null)
			{
				stage = new GameObject("CardTiltStage");
				stage.transform.position = settings.StagePosition;
				GameObject cameraObject = new("CardTiltCamera");
				cameraObject.transform.SetParent(stage.transform, false);
				camera = cameraObject.AddComponent<Camera>();
				camera.clearFlags = CameraClearFlags.SolidColor;
				camera.backgroundColor = Color.clear;
				camera.allowHDR = false;

				// 게임 화면의 후처리와 볼륨이 카드 색을 바꾸지 않게
				UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
				cameraData.renderPostProcessing = false;
				cameraData.volumeLayerMask = 0;
				cameraData.requiresColorOption = CameraOverrideOption.Off;
				cameraData.requiresDepthOption = CameraOverrideOption.Off;
				camera.enabled = false;
			}
		}

		private void Tick()
		{
			Rect area = view.worldBound;
			if (cards.Count == 0 || area.width > 0f == false || area.height > 0f == false)
				return;

			EnsureTexture();
			// 패널 1 단위가 기울지 않은 카드 평면에서 화면 1 단위가 되는 거리
			float viewHeight = area.height / settings.PixelsPerUnit;
			float distance = viewHeight * 0.5f / Mathf.Tan(settings.FieldOfView * 0.5f * Mathf.Deg2Rad);
			camera.fieldOfView = settings.FieldOfView;
			camera.farClipPlane = distance * 2f;
			camera.transform.localPosition = new Vector3(0f, 0f, -distance);
			camera.enabled = true;
			view.style.backgroundImage = Background.FromRenderTexture(texture);

			float blend = settings.SmoothSeconds > 0f ? 1f - Mathf.Exp(-Time.unscaledDeltaTime / settings.SmoothSeconds) : 1f;
			bool banning = screen.ClassListContains(BANNING_CLASS);
			foreach (Card card in cards)
				Follow(card, area, banning, blend);
		}

		private void Follow(Card card, Rect area, bool banning, float blend)
		{
			CardTooltipElement proxy = card.Proxy;
			Rect bound = proxy.worldBound;
			if (card.Root == null || proxy.layout.width > 0f == false || bound.width > 0f == false)
				return;

			card.Root.EnableInClassList(BANNING_CLASS, banning);
			card.Mirror.EnableInClassList(LIT_CLASS, proxy.IsPointed || proxy.focusController?.focusedElement == proxy);
			card.Mirror.style.visibility = Visibility.Visible;
			card.Mirror.style.opacity = proxy.resolvedStyle.opacity;

			Vector2 offset = bound.center - area.center;
			Transform panel = card.Panel.transform;
			panel.localPosition = new Vector3(offset.x, -offset.y, 0f) / settings.PixelsPerUnit;
			float scale = bound.width / proxy.layout.width;
			panel.localScale = new Vector3(scale, scale, 1f);

			// 가리키는 쪽이 눌려 들어감
			Vector2 pointer = proxy.PointerOffset;
			float degrees = proxy.TiltDegrees;
			Quaternion target = Quaternion.Euler(-pointer.y * degrees, -pointer.x * degrees, 0f);
			panel.localRotation = Quaternion.Slerp(panel.localRotation, target, blend);
		}

		private void EnsureTexture()
		{
			if (texture != null && texture.width == Screen.width && texture.height == Screen.height)
				return;
			ReleaseTexture();
			texture = new RenderTexture(Screen.width, Screen.height, DEPTH_BITS, RenderTextureFormat.ARGB32)
			{
				name = "CardTiltRT",
				antiAliasing = settings.AntiAliasing,
			};
			texture.Create();
			camera.targetTexture = texture;
		}

		private void ReleaseTexture()
		{
			if (texture == null)
				return;
			if (camera != null)
				camera.targetTexture = null;
			texture.Release();
			UnityEngine.Object.Destroy(texture);
			texture = null;
		}

		// 화면 안 카드에 걸린 스타일시트를 바깥 것부터 같은 순서로
		private static void CopyStyleSheets(VisualElement from, VisualElement to)
		{
			Stack<VisualElement> chain = new();
			for (VisualElement element = from.parent; element != null; element = element.parent)
				chain.Push(element);
			foreach (VisualElement element in chain)
				for (int i = 0; i < element.styleSheets.count; i++)
					if (to.styleSheets.Contains(element.styleSheets[i]) == false)
						to.styleSheets.Add(element.styleSheets[i]);
		}
	}
}
