using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>왼쪽 아래 로그. 날마다 이어 쌓이고, 정산하는 동안 한 줄씩 붙음</summary>
	public sealed class RentDayLogPanel
	{
		private const int LINE_LIMIT = 500;
		private const int ICON_LIMIT = 3;

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly VisualElement root;
		private readonly ScrollView lines;
		private bool isFight;
		private bool isEmpty;

		public RentDayLogPanel(VisualElement parent, RoomGameContext context, RentDayContent content)
		{
			this.context = context;
			this.content = content;
			root = RoomHudKit.Panel(parent, "rd-log");
			RoomHudKit.Text(root, "rd-panel-title", "로그");
			lines = RoomHudKit.Scroll(root, "rd-log__lines");
		}

		/// <summary>하루나 밤이 도는 중. 좁은 화면에서는 이때만 보임</summary>
		public void SetLive(bool isLive) => root.EnableInClassList("rd-log--live", isLive);

		public void Load(RentDayRun run)
		{
			isFight = run.Mode == RentDayMode.Fight;
			lines.Clear();
			foreach (RentDayRecord record in run.History)
			{
				AddHead(record.Rent, record.Day);
				foreach (RentDayNote note in record.Notes)
					AddNote(note);
				AddTotal(record.Sum);
			}
			isEmpty = run.History.Count == 0;
			if (isEmpty)
				RoomHudKit.Text(lines.contentContainer, "rd-log__head", "보내고 나면 여기에 쌓인다");
		}

		public void Begin(int rent, int day)
		{
			if (isEmpty)
				lines.Clear();
			isEmpty = false;
			AddHead(rent, day);
		}

		public void AddNote(RentDayNote note)
		{
			VisualElement line = AddLine("rd-log__line");
			AddIcon(line, note.Source);
			RoomHudKit.Text(line, "rd-log__name", content.Item(note.Source).Name);
			if (note.Targets.Count > ICON_LIMIT)
			{
				RoomHudKit.Text(line, "rd-log__dim", $"→ {note.Targets.Count}개에");
			}
			else if (note.Targets.Count > 0)
			{
				RoomHudKit.Text(line, "rd-log__dim", "→");
				foreach (RentDayItemKind target in note.Targets)
					AddIcon(line, target);
			}
			Label amount = RoomHudKit.Text(line, "rd-log__amount", RentDayText.Effect(content, note.Kind, note.Amount, note.Made));
			if (note.Kind == RentDayEventKind.Bust)
				amount.AddToClassList("rd-log__amount--bad");
			if (note.After.HasValue)
				RoomHudKit.Text(line, "rd-log__after", $"= {note.After.Value:N0}");
		}

		public void AddTotal(double sum)
		{
			VisualElement line = AddLine("rd-log__total");
			RoomHudKit.Text(line, "rd-log__name", isFight ? "준 피해" : "번 돈");
			RoomHudKit.Text(line, "rd-log__amount", RentDayText.Signed(sum, isFight));
		}

		private void AddHead(int rent, int day) => RoomHudKit.Text(AddLine("rd-log__line"), "rd-log__head", RentDayText.When(rent, day));

		private VisualElement AddLine(string className)
		{
			VisualElement line = RoomHudKit.Box(lines.contentContainer, className);
			while (lines.contentContainer.childCount > LINE_LIMIT)
				lines.contentContainer.RemoveAt(0);
			// 줄의 크기가 정해진 뒤라야 끝까지 내려감
			line.RegisterCallback<GeometryChangedEvent>(_ => lines.verticalScroller.value = lines.verticalScroller.highValue);
			return line;
		}

		private void AddIcon(VisualElement line, RentDayItemKind kind) =>
			RoomHudKit.Image(line, "rd-log__icon", context.Icons.Get($"item/{content.Item(kind).Art}"));
	}
}
