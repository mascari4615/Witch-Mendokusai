using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 설명 한 장. 평소 화면에는 그림과 숫자만 두고, 자세한 글은 여기서.
	/// 마우스는 올리면, 손가락은 누르면 대상 옆에 뜸
	/// </summary>
	public sealed class AugmentDefenseInfoCard
	{
		public sealed class Content
		{
			public string Title { get; set; }
			public string Note { get; set; } = "";
			public string Description { get; set; } = "";
			/// <summary>손가락일 때만 붙는 실행 버튼</summary>
			public string ActionLabel { get; set; }
			public Action Action { get; set; }
		}

		private readonly VisualElement layer;
		private readonly VisualElement root;
		private readonly Label title;
		private readonly Label note;
		private readonly Label description;
		private readonly VisualElement actionSlot;
		private readonly Func<bool> isTouch;
		private VisualElement target;

		public AugmentDefenseInfoCard(VisualElement layer, Func<bool> isTouch)
		{
			this.layer = layer;
			this.isTouch = isTouch;
			root = AugmentDefenseHudKit.Box(layer, "ad-card");
			VisualElement head = AugmentDefenseHudKit.Box(root, "ad-card__head");
			title = AugmentDefenseHudKit.Text(head, "ad-card__title");
			note = AugmentDefenseHudKit.Text(head, "ad-card__note");
			description = AugmentDefenseHudKit.Text(root, "ad-card__description");
			actionSlot = AugmentDefenseHudKit.Box(root, "ad-card__action");
			root.RegisterCallback<GeometryChangedEvent>(_ => Place());
			Hide();
		}

		/// <summary>대상에 설명을 검. 내용은 뜰 때마다 새로 물음</summary>
		public void Attach(VisualElement element, Func<Content> describe)
		{
			element.pickingMode = PickingMode.Position;
			element.RegisterCallback<PointerEnterEvent>(_ =>
			{
				if (isTouch() == false)
					Show(element, describe());
			});
			element.RegisterCallback<PointerLeaveEvent>(_ =>
			{
				if (isTouch() == false)
					Hide();
			});
			element.RegisterCallback<ClickEvent>(_ =>
			{
				if (isTouch() == false)
					return;
				if (target == element)
					Hide();
				else
					Show(element, describe());
			});
			element.RegisterCallback<DetachFromPanelEvent>(_ =>
			{
				if (target == element)
					Hide();
			});
		}

		public void Hide()
		{
			target = null;
			AugmentDefenseHudKit.Show(root, false);
		}

		private void Show(VisualElement element, Content content)
		{
			if (content == null)
			{
				Hide();
				return;
			}
			target = element;
			title.text = content.Title;
			note.text = content.Note;
			description.text = content.Description;
			AugmentDefenseHudKit.Show(description, string.IsNullOrEmpty(content.Description) == false);
			actionSlot.Clear();
			if (isTouch() && content.Action != null)
			{
				AugmentDefenseHudKit.TextButton(actionSlot, content.ActionLabel, true, () =>
				{
					Hide();
					content.Action();
				});
			}
			AugmentDefenseHudKit.Show(root, true);
			root.BringToFront();
			Place();
		}

		// 대상의 위쪽이 비면 위, 아니면 아래. 화면 밖으로 나가지 않게 옆으로 밂
		private void Place()
		{
			if (target == null || target.panel == null)
				return;
			const float GAP = 10f;
			Rect anchor = layer.WorldToLocal(target.worldBound);
			Vector2 size = root.layout.size;
			Vector2 space = layer.layout.size;
			if (float.IsNaN(size.x) || float.IsNaN(space.x))
				return;
			float left = Mathf.Clamp(anchor.center.x - (size.x / 2f), GAP, Mathf.Max(GAP, space.x - size.x - GAP));
			float above = anchor.yMin - size.y - GAP;
			root.style.left = left;
			root.style.top = above >= GAP ? above : anchor.yMax + GAP;
		}
	}
}
