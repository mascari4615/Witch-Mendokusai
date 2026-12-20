using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>판을 멈추고 묻는 창들. 증강 선택, 보상, 메뉴, 결과. 어느 창이 떠야 하는지는 판의 단계가 정함</summary>
	public sealed class AugmentDefenseDialogs
	{
		private const float FOOTPRINT_CELL = 10f;

		private enum Kind
		{
			None = 0,
			Augment = 1,
			Reward = 2,
			Menu = 3,
			Result = 4,
		}

		private readonly AugmentDefenseHudContext context;
		private readonly VisualElement root;
		private readonly VisualElement window;
		private Kind open;
		private bool isMenuOpen;
		private bool wasPaused;

		public AugmentDefenseDialogs(FullScreenFrame frame, AugmentDefenseHudContext context)
		{
			this.context = context;
			root = frame.Root;
			root.AddToClassList("ad-backdrop");
			window = AugmentDefenseHudKit.Panel(AugmentDefenseHudKit.Box(frame.Content, "ad-dialog-row"), "ad-dialog");
			AugmentDefenseHudKit.Show(root, false);
		}

		public bool IsOpen => open != Kind.None;
		public bool IsMenuOpen => isMenuOpen;

		public void OpenMenu()
		{
			if (isMenuOpen || context.Run.IsOver)
				return;
			isMenuOpen = true;
			wasPaused = context.Session.IsPaused;
			context.Session.SetPaused(true);
			UiSfx.Play(UiSfxEvent.WindowOpen);
			Refresh();
		}

		public void CloseMenu()
		{
			if (isMenuOpen == false)
				return;
			isMenuOpen = false;
			context.Session.SetPaused(wasPaused);
			UiSfx.Play(UiSfxEvent.WindowClose);
			Refresh();
		}

		public void Refresh()
		{
			Kind wanted = Wanted();
			if (wanted == open)
				return;
			open = wanted;
			context.Card.Hide();
			window.Clear();
			AugmentDefenseHudKit.Show(root, wanted != Kind.None);
			switch (wanted)
			{
				case Kind.Augment:
					BuildAugments();
					break;
				case Kind.Reward:
					BuildRewards();
					break;
				case Kind.Menu:
					BuildMenu();
					break;
				case Kind.Result:
					BuildResult();
					break;
			}
		}

		private Kind Wanted()
		{
			if (isMenuOpen)
				return Kind.Menu;
			if (context.Run.IsOver)
				return Kind.Result;
			return context.Run.Phase switch
			{
				AugmentDefensePhase.Augment => Kind.Augment,
				AugmentDefensePhase.Reward => Kind.Reward,
				_ => Kind.None,
			};
		}

		private void BuildAugments()
		{
			AugmentDefenseHudKit.Text(window, "ad-dialog__title", "증강 선택");
			AddRoundSummary();
			IReadOnlyList<AugmentDefenseAugmentDefinition> choices = context.Run.AugmentChoices;
			AddChoices(choices.Count, "선택", (card, index) =>
			{
				AugmentDefenseHudKit.AugmentArt(card, choices[index].Kind);
				AugmentDefenseHudKit.Text(card, "ad-choice__name", choices[index].Name);
			},
			index => (choices[index].Tag, choices[index].Description),
			index => context.Session.TryChooseAugment(choices[index].Kind));
		}

		private void BuildRewards()
		{
			AugmentDefenseHudKit.Text(window, "ad-dialog__title", "라운드 보상");
			AddRoundSummary();
			IReadOnlyList<AugmentDefenseReward> rewards = context.Run.Rewards;
			AddChoices(rewards.Count, "받기", (card, index) =>
			{
				AugmentDefenseUnitDefinition unit = rewards[index].Unit;
				if (unit == null)
				{
					AugmentDefenseHudKit.Icon(card, "coin").AddToClassList("ad-choice__coin");
					AugmentDefenseHudKit.Text(card, "ad-choice__name", $"{rewards[index].Gold} 골드");
					return;
				}
				VisualElement portrait = AugmentDefenseHudKit.Box(card, "ad-choice__portrait");
				portrait.style.backgroundImage = new StyleBackground(context.Settings.UnitSprite(unit.Id));
				// 받으면 바로 놓아야 하니 고르기 전에 자리 모양이 보여야 함
				AugmentDefenseHudKit.DrawFootprint(AugmentDefenseHudKit.Box(card, "ad-choice__footprint"), unit.Cells, context.Settings.Family(unit.Family), FOOTPRINT_CELL);
				VisualElement name = AugmentDefenseHudKit.Box(card, "ad-choice__row");
				VisualElement family = AugmentDefenseHudKit.Icon(name, AugmentDefenseHudKit.FamilyIcon(unit.Family));
				family.AddToClassList("ad-icon--small");
				family.style.unityBackgroundImageTintColor = context.Settings.Family(unit.Family);
				AugmentDefenseHudKit.Text(name, "ad-choice__name", unit.Name);
			},
			index => rewards[index].Unit == null
				? ("", "상점에서 쓸 골드")
				: (rewards[index].Unit.Skill.Role, rewards[index].Unit.Skill.Description),
			index => context.Session.TryChooseReward(index));
		}

		// 카드를 고르면 아래에 설명, 확정은 따로. 잘못 눌러 바로 정해지지 않게
		private void AddChoices(int count, string confirmLabel, Action<VisualElement, int> fill, Func<int, (string Tag, string Text)> describe, Action<int> choose)
		{
			VisualElement row = AugmentDefenseHudKit.Box(window, "ad-choices");
			VisualElement detail = AugmentDefenseHudKit.Box(window, "ad-dialog__detail");
			Label tag = AugmentDefenseHudKit.Text(detail, "ad-dialog__tag");
			Label text = AugmentDefenseHudKit.Text(detail, "ad-dialog__text");
			List<Button> cards = new();
			int selected = 0;

			void Select(int index)
			{
				selected = index;
				for (int i = 0; i < cards.Count; i++)
					cards[i].EnableInClassList("ad-choice--on", i == index);
				(tag.text, text.text) = describe(index);
			}

			for (int i = 0; i < count; i++)
			{
				int index = i;
				Button card = AugmentDefenseHudKit.Button(row, "ad-choice", () =>
				{
					Select(index);
					UiSfx.Play(UiSfxEvent.FocusMove);
				});
				card.focusable = true;
				card.RegisterCallback<FocusInEvent>(_ => Select(index));
				fill(card, index);
				cards.Add(card);
			}
			VisualElement actions = AugmentDefenseHudKit.Box(window, "ad-dialog__actions");
			AugmentDefenseHudKit.TextButton(actions, confirmLabel, true, () => choose(selected));
			Select(0);
		}

		private void AddRoundSummary()
		{
			AugmentDefenseRoundResult round = context.Run.LastRound;
			VisualElement row = AugmentDefenseHudKit.Box(window, "ad-summary");
			AugmentDefenseHudKit.Text(row, "ad-summary__item", $"{round.Wave}라운드 처치 {round.Kills}");
			if (round.LivesLost > 0)
				AugmentDefenseHudKit.Text(row, "ad-summary__item", $"놓친 적 {round.Leaks}, 결계 -{round.LivesLost}").AddToClassList("ad-summary__item--bad");
			AugmentDefenseUnitResult best = null;
			foreach (AugmentDefenseUnitResult unit in round.Units)
			{
				if (best == null || unit.Damage > best.Damage)
					best = unit;
			}
			if (best != null && best.Damage > 0)
				AugmentDefenseHudKit.Text(row, "ad-summary__item", $"활약 {best.Unit.Name}, 피해 {Mathf.RoundToInt((float)best.Damage)}");
		}

		private void BuildMenu()
		{
			AugmentDefenseHudKit.Text(window, "ad-dialog__title", "잠시 멈춤");
			VisualElement actions = AugmentDefenseHudKit.Box(window, "ad-dialog__column");
			AugmentDefenseHudKit.TextButton(actions, "계속하기", true, CloseMenu).Focus();
			AugmentDefenseHudKit.TextButton(actions, "처음부터 다시", false, context.Restart);
			AugmentDefenseHudKit.TextButton(actions, "나가기", false, context.Exit);
		}

		private void BuildResult()
		{
			AugmentDefenseRun run = context.Run;
			bool isWon = run.Phase == AugmentDefensePhase.Won;
			AugmentDefenseHudKit.Text(window, "ad-dialog__title", isWon ? "방어 성공" : "결계가 무너짐");
			VisualElement row = AugmentDefenseHudKit.Box(window, "ad-summary");
			AugmentDefenseHudKit.Text(row, "ad-summary__item", $"라운드 {run.Wave} / {run.FinalWave}");
			AugmentDefenseHudKit.Text(row, "ad-summary__item", $"처치 {run.Kills}");
			if (isWon)
				AugmentDefenseHudKit.Text(row, "ad-summary__item", $"남은 결계 {run.Lives}");
			AugmentDefenseHudKit.Text(row, "ad-summary__item", $"최고 {context.BestWave}라운드");

			VisualElement units = AugmentDefenseHudKit.Box(window, "ad-result__units");
			foreach (AugmentDefenseUnit unit in run.Board.Units)
			{
				VisualElement portrait = AugmentDefenseHudKit.Box(units, "ad-result__unit");
				portrait.style.backgroundImage = new StyleBackground(context.Settings.UnitSprite(unit.Definition.Id));
				portrait.style.borderBottomColor = context.Settings.Family(unit.Definition.Family);
			}
			VisualElement augments = AugmentDefenseHudKit.Box(window, "ad-result__augments");
			foreach (AugmentDefenseAugmentDefinition augment in run.Augments)
				AugmentDefenseHudKit.AugmentArt(augments, augment.Kind);

			VisualElement actions = AugmentDefenseHudKit.Box(window, "ad-dialog__actions");
			AugmentDefenseHudKit.TextButton(actions, "나가기", false, context.Exit);
			AugmentDefenseHudKit.TextButton(actions, "다시 도전", true, context.Restart).Focus();
		}
	}
}
