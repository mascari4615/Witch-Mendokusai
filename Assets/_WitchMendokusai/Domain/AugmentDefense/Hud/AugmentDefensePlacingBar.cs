using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>자리를 고르는 동안의 아래쪽 줄과 오른쪽 아래의 시점 버튼</summary>
	public sealed class AugmentDefensePlacingBar
	{
		private readonly AugmentDefenseHudContext context;
		private readonly VisualElement root;
		private readonly Label title;
		private readonly Label hint;
		private readonly Button confirm;
		private readonly Button edit;

		public AugmentDefensePlacingBar(VisualElement parent, AugmentDefenseHudContext context)
		{
			this.context = context;
			root = AugmentDefenseHudKit.Panel(AugmentDefenseHudKit.Box(parent, "ad-placing-row"), "ad-placing");
			VisualElement words = AugmentDefenseHudKit.Box(root, "ad-placing__words");
			title = AugmentDefenseHudKit.Text(words, "ad-placing__title");
			hint = AugmentDefenseHudKit.Text(words, "ad-placing__hint");
			Button rotate = AugmentDefenseHudKit.IconButton(root, "rotate", () => context.Session.Rotate());
			context.Card.Attach(rotate, () => new AugmentDefenseInfoCard.Content { Title = "돌리기 (R)" });
			confirm = AugmentDefenseHudKit.Button(root, "ad-button--start", () => context.Session.TryDrop());
			AugmentDefenseHudKit.Icon(confirm, "check");
			Button cancel = AugmentDefenseHudKit.IconButton(root, "close", () => context.Session.TryStepBack());
			context.Card.Attach(cancel, () => new AugmentDefenseInfoCard.Content { Title = "취소 (오른쪽 누르기)" });

			VisualElement view = AugmentDefenseHudKit.Panel(parent, "ad-view");
			edit = AugmentDefenseHudKit.IconButton(view, "move", () => context.Session.ToggleEditing());
			context.Card.Attach(edit, () => new AugmentDefenseInfoCard.Content { Title = "배치 고치기 (M)", Description = "위에서 내려다보며 유닛을 골라 옮김" });
			AugmentDefenseHudKit.IconButton(view, "plus", () => context.Zoom(1f));
			AugmentDefenseHudKit.IconButton(view, "fit", context.Fit);
			AugmentDefenseHudKit.IconButton(view, "minus", () => context.Zoom(-1f));
		}

		public void Refresh()
		{
			AugmentDefenseSession session = context.Session;
			AugmentDefenseHudKit.Show(root, session.IsHolding);
			AugmentDefenseHudKit.Show(confirm, context.IsTouch());
			AugmentDefenseHudKit.Show(edit, context.Run.Phase == AugmentDefensePhase.Build);
			edit.EnableInClassList("ad-button--on", session.IsEditing);
			if (session.IsHolding == false)
				return;
			title.text = session.HeldUnit?.Definition.Name ?? session.HeldTerrain.Name;
			hint.text = Hint(session);
			hint.EnableInClassList("ad-placing__hint--bad", session.Plan != null && session.CanDrop == false);
			confirm.EnableInClassList("ad-button--off", session.CanDrop == false);
		}

		private static string Hint(AugmentDefenseSession session)
		{
			if (session.Plan == null)
				return "놓을 자리를 고르세요";
			if (session.MergeTarget != null)
				return "합쳐서 2성으로";
			return session.Failure switch
			{
				AugmentDefensePlacementFailure.None => "여기에 놓기",
				AugmentDefensePlacementFailure.OutsideField => "전장 밖",
				AugmentDefensePlacementFailure.OnRoad => "적이 다니는 길",
				AugmentDefensePlacementFailure.OnObstacle => "바위가 막고 있음",
				AugmentDefensePlacementFailure.OnPond => "연못 위에는 설 수 없음",
				AugmentDefensePlacementFailure.UnevenGround => "바닥 높이가 서로 다름",
				AugmentDefensePlacementFailure.OverlapsUnit => "다른 유닛과 겹침",
				AugmentDefensePlacementFailure.OverlapsTerrain => "다른 지형과 겹침",
				AugmentDefensePlacementFailure.PondUnderUnit => "유닛 아래에는 연못을 둘 수 없음",
				AugmentDefensePlacementFailure.RepositionUsed => "이번 라운드에는 이미 옮김",
				_ => "지금은 놓을 수 없음",
			};
		}
	}
}
