using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>왼쪽 위. 집 이름, 남은 날, 이사 막대와 이사 버튼</summary>
	public sealed class NoWorkStatusPanel
	{
		private readonly NoWorkSession session;
		private readonly Label home;
		private readonly Label days;
		private readonly VisualElement fill;
		private readonly Label goal;
		private readonly Button move;

		public NoWorkStatusPanel(VisualElement parent, NoWorkSession session, INoWorkControls controls)
		{
			this.session = session;
			VisualElement root = RoomHudKit.Box(parent, "nw-status");
			home = RoomHudKit.Text(root, "nw-status__home");
			days = RoomHudKit.Text(root, "nw-status__days");
			fill = RoomHudKit.Box(RoomHudKit.Box(root, "nw-status__bar"), "nw-status__fill");
			goal = RoomHudKit.Text(root, "nw-status__goal");
			move = RoomHudKit.TextButton(root, "nw-status__move", session.Content.Texts.MoveButton, controls.StartMove);
		}

		public void Tick(float clock)
		{
			NoWorkFormulas formulas = session.Formulas;
			home.text = session.Captions.Home;
			days.text = session.Captions.Days;
			days.EnableInClassList("nw-status__days--low", formulas.IsLow);
			fill.style.width = Length.Percent((float)formulas.MoveProgress * 100f);
			goal.text = session.Captions.Goal;
			RoomHudKit.Show(goal, formulas.CanMove == false);
			RoomHudKit.Show(move, formulas.CanMove);
			// 0.7 초마다 커졌다 작아짐
			move.style.scale = new Scale(Vector2.one * (1f + (Mathf.PingPong(clock / 0.7f, 1f) * 0.07f)));
		}
	}
}
