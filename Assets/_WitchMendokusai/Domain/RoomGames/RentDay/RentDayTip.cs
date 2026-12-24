using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>말풍선. 물건, 적, 유물의 설명과 그 자리에서 하는 일</summary>
	public sealed class RentDayTip
	{
		private const float GAP = 14f;
		private const float MARGIN = 8f;

		private readonly RentDayContent content;
		private readonly IRentDayControls controls;
		private readonly VisualElement layer;
		private readonly VisualElement box;
		private Vector2 anchor;
		private bool isBelow;

		public RentDayTip(VisualElement parent, RentDayContent content, IRentDayControls controls)
		{
			this.content = content;
			this.controls = controls;
			layer = parent;
			box = RoomHudKit.Box(parent, "rd-tip");
			box.RegisterCallback<GeometryChangedEvent>(_ => Fit());
			Hide();
		}

		public bool IsShown { get; private set; }

		/// <summary>손을 떼도 남아 있음. 다른 것을 가리켜도 안 바뀜</summary>
		public bool IsPinned { get; private set; }

		/// <summary>지금 설명하는 것. 같은 것을 또 누르면 닫는 데 씀</summary>
		public object Subject { get; private set; }

		public void Hide()
		{
			IsShown = false;
			IsPinned = false;
			Subject = null;
			RoomHudKit.Show(box, false);
		}

		public void ShowItem(RentDaySession session, RentDayPiece piece, double grown, Vector2 panelPosition, bool isPinned)
		{
			RentDayItemDefinition item = content.Item(piece.Kind);
			Open(piece, panelPosition, isPinned, false);
			Title(item.Name + (piece.Level > 1 ? $" {piece.Level}단계" : string.Empty));
			Line(item.Text);
			double factor = content.LevelFactor(piece.Level);
			if (piece.Level > 1)
				Line($"더하기 {factor:0}배, 곱하기 +{piece.Level - 1}");
			string grownText = grown > 0d ? $", 자란 만큼 +{grown:0.#}{(session.IsFight ? string.Empty : "만")}" : string.Empty;
			if (session.IsFight)
			{
				RentDayStyleDefinition style = content.Style(item.Style);
				Line($"<b>{style.Name}</b> {style.Text}");
				Line($"힘 {item.Base * factor:0.#}{grownText}");
			}
			else
			{
				Line($"기본 {item.Base * factor:0.#}만{grownText}");
			}
		}

		public void AddYesterday(RentDayCell cell, bool isFight)
		{
			VisualElement how = RoomHudKit.Box(box, "rd-tip__how");
			RoomHudKit.Text(how, "rd-tip__strong", $"어제 {RentDayText.Signed(cell.Value, isFight)}");
			RoomHudKit.Text(how, "rd-tip__small", RentDayText.How(content, cell.OwnValue, cell.Log));
		}

		public void AddPieceButtons(RentDaySession session, RentDayPiece piece)
		{
			RoomHudKit.TextButton(box, "rd-tip__button", "보관함에 넣기", () => controls.Store(piece));
			AddDiscard(DiscardText(session, piece), piece, true);
		}

		public void AddDiscard(string text, RentDayPiece piece, bool isEnabled) =>
			RoomHudKit.TextButton(box, "rd-tip__button", text, () => controls.Discard(piece)).SetEnabled(isEnabled);

		public static string DiscardText(RentDaySession session, RentDayPiece piece) =>
			session.IsFight ? $"팔기, 동전 +{session.Shop.RefundOf(piece)}" : "버리기";

		/// <summary>버튼 아래에 붙는 짧은 설명. 같은 버튼을 또 누르면 닫힘</summary>
		public void ToggleNote(object subject, string title, string text, VisualElement button)
		{
			if (Subject != null && Subject.Equals(subject))
			{
				Hide();
				return;
			}
			Open(subject, new Vector2(button.worldBound.center.x, button.worldBound.yMax), true, true);
			Title(title);
			Line(text);
		}

		private void Open(object subject, Vector2 panelPosition, bool isPinned, bool isShownBelow)
		{
			box.Clear();
			Subject = subject;
			IsShown = true;
			IsPinned = isPinned;
			isBelow = isShownBelow;
			anchor = layer.WorldToLocal(panelPosition);
			RoomHudKit.Show(box, true);
			Fit();
		}

		private void Title(string text) => RoomHudKit.Text(box, "rd-tip__title", text);
		private void Line(string text) => RoomHudKit.Text(box, "rd-tip__line", text);

		private void Fit()
		{
			Vector2 size = box.layout.size;
			if (float.IsNaN(size.x) || float.IsNaN(layer.layout.width))
				return;
			float top = isBelow ? anchor.y + MARGIN : anchor.y - size.y - GAP;
			box.style.left = Mathf.Clamp(anchor.x - (size.x / 2f), MARGIN, Mathf.Max(MARGIN, layer.layout.width - size.x - MARGIN));
			box.style.top = Mathf.Clamp(top, MARGIN, Mathf.Max(MARGIN, layer.layout.height - size.y - MARGIN));
		}
	}
}
