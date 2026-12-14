using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 한 종의 기록 장 그림 위에 겹치는 3D 몸 보기. 공용 도감 미리보기 카메라의 RenderTexture 를 받아 보이고,
	/// 끌어서 돌리고, 3D 와 2D 를 누를 때마다 바꿈. 3D 몸이 없는 종은 아무것도 보이지 않고 2D 그림만 남음.
	/// 그림 칸 (스프라이트) 은 이 클래스가 모르고, 바뀌었다는 사건 (Showing3DChanged) 만 알림.
	/// </summary>
	public sealed class MonsterBodyView : VisualElement
	{
		private const string TOGGLE_TO_2D = "2D";
		private const string TOGGLE_TO_3D = "3D";

		private readonly Image image;
		private readonly Button toggle;
		private GameObject body;
		private bool prefers2D;
		private DiscoveryPreviewController previewController;

		/// <summary>3D 가 보이는지가 바뀔 때 (인자가 지금 보임 여부). 부착 전 Bind 때도 알림.</summary>
		public event Action<bool> Showing3DChanged = delegate { };

		public bool Showing3D => body != null && prefers2D == false;

		public MonsterBodyView()
		{
			AddToClassList("wm-discovery-page__body-view");
			pickingMode = PickingMode.Ignore;

			image = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Position };
			image.AddToClassList("wm-discovery-page__body-view-image");
			Add(image);

			toggle = new Button(OnToggleClicked);
			toggle.AddToClassList("wm-discovery-page__view-toggle");
			Add(toggle);

			image.RegisterCallback<PointerDownEvent>(evt =>
			{
				image.CapturePointer(evt.pointerId);
				previewController?.BeginDrag();
			});
			image.RegisterCallback<PointerMoveEvent>(evt =>
			{
				if (image.HasPointerCapture(evt.pointerId))
				{
					previewController?.DragYawDelta(evt.deltaPosition.x);
				}
			});
			image.RegisterCallback<PointerUpEvent>(evt =>
			{
				if (image.HasPointerCapture(evt.pointerId))
				{
					image.ReleasePointer(evt.pointerId);
				}
				previewController?.EndDrag();
			});
			image.RegisterCallback<WheelEvent>(evt =>
			{
				previewController?.ZoomDelta(evt.delta.y);
				evt.StopPropagation();
			});

			// 기록 장은 종마다 다시 묶이고 칸이 비워질 때 떼어짐. 카메라는 붙은 동안만 켬
			RegisterCallback<AttachToPanelEvent>(_ => Refresh());
			RegisterCallback<DetachFromPanelEvent>(_ => ReleasePreview());
		}

		/// <summary>보여 줄 3D 몸. 없으면 (null) 3D 보기와 전환 버튼이 없음.</summary>
		public void Bind(GameObject resolvedBody)
		{
			body = resolvedBody;
			Refresh();
		}

		private void OnToggleClicked()
		{
			prefers2D = prefers2D == false;
			Refresh();
		}

		private void Refresh()
		{
			bool show3D = Showing3D;
			image.style.display = show3D ? DisplayStyle.Flex : DisplayStyle.None;
			toggle.style.display = body != null ? DisplayStyle.Flex : DisplayStyle.None;
			// 버튼 글자는 누르면 바뀔 쪽
			toggle.text = show3D ? TOGGLE_TO_2D : TOGGLE_TO_3D;
			Showing3DChanged(show3D);

			if (panel == null)
			{
				return;
			}
			previewController ??= this.GetUIServices()?.DiscoveryPreview;
			if (previewController == null)
			{
				return;
			}
			if (show3D)
			{
				previewController.ShowBody(body);
				previewController.Activate();
				image.image = previewController.RenderTexture;
			}
			else
			{
				ReleasePreview();
			}
		}

		// 카메라를 끄고 모델을 치움. 드래그 중이던 포인터도 풀림
		private void ReleasePreview()
		{
			if (previewController == null)
			{
				return;
			}
			previewController.EndDrag();
			previewController.Deactivate();
			previewController.Hide();
			image.image = null;
			previewController = null;
		}
	}
}
