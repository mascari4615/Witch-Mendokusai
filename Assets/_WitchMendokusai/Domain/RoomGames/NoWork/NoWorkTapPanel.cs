using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>빨리 버튼과 콤보. 연타라서 떼는 순간이 아니라 누르는 순간에 먹음</summary>
	public sealed class NoWorkTapPanel
	{
		private const string DOWN = "nw-tap__button--down";
		private const long FLASH_MILLISECONDS = 90;
		private const float PUNCH_SIZE = 0.22f;

		private readonly NoWorkSession session;
		private readonly VisualElement button;
		private readonly Label perTap;
		private readonly Label combo;
		private readonly VisualElement heat;
		private readonly Label fever;

		public NoWorkTapPanel(VisualElement parent, NoWorkSession session, INoWorkControls controls)
		{
			this.session = session;
			VisualElement root = RoomHudKit.Box(parent, "nw-tap");
			button = RoomHudKit.Panel(root, "nw-tap__button");
			RoomHudKit.Text(button, "nw-tap__name", session.Content.Texts.TapButton);
			perTap = RoomHudKit.Text(button, "nw-tap__gain");
			button.RegisterCallback<PointerDownEvent>(input =>
			{
				if (input.button != 0)
					return;
				button.AddToClassList(DOWN);
				controls.Hurry(input.position);
			});
			button.RegisterCallback<PointerUpEvent>(_ => button.RemoveFromClassList(DOWN));
			button.RegisterCallback<PointerCancelEvent>(_ => button.RemoveFromClassList(DOWN));
			button.RegisterCallback<PointerLeaveEvent>(_ => button.RemoveFromClassList(DOWN));

			VisualElement side = RoomHudKit.Box(root, "nw-combo");
			combo = RoomHudKit.Text(side, "nw-combo__count");
			heat = RoomHudKit.Box(RoomHudKit.Box(side, "nw-combo__bar"), "nw-combo__fill");
			fever = RoomHudKit.Text(side, "nw-combo__line");
		}

		public Vector2 Center => new(button.worldBound.center.x, button.worldBound.yMin);

		/// <summary>키보드로 눌렀을 때 버튼도 눌린 모습</summary>
		public void Flash()
		{
			button.AddToClassList(DOWN);
			button.schedule.Execute(() => button.RemoveFromClassList(DOWN)).StartingIn(FLASH_MILLISECONDS);
		}

		public void Tick(float punch)
		{
			perTap.text = session.Captions.PerTap;
			combo.text = session.Captions.IsComboShown ? $"{session.State.Combo}" : string.Empty;
			combo.style.scale = new Scale(Vector2.one * (1f + (punch * PUNCH_SIZE)));
			heat.style.width = Length.Percent((float)session.Formulas.FeverProgress * 100f);
			fever.text = session.Captions.Fever;
		}
	}
}
