using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>아래 줄. AI 마다 카드 한 장</summary>
	public sealed class NoWorkJobCards
	{
		private readonly NoWorkSession session;
		private readonly RoomIcons icons;
		private readonly INoWorkControls controls;
		private readonly VisualElement root;
		private readonly List<NoWorkJobCard> cards = new();

		public NoWorkJobCards(VisualElement parent, NoWorkSession session, RoomIcons icons, INoWorkControls controls)
		{
			this.session = session;
			this.icons = icons;
			this.controls = controls;
			root = RoomHudKit.Box(parent, "nw-cards");
		}

		public void Tick(float clock)
		{
			int count = session.Formulas.Slots;
			while (cards.Count < count)
				cards.Add(new NoWorkJobCard(root, session, icons, controls, cards.Count));
			root.EnableInClassList("nw-cards--many", count > 1);
			for (int i = 0; i < cards.Count; i++)
			{
				cards[i].Show(i < count);
				if (i < session.State.Jobs.Count)
					cards[i].Tick(session.State.Jobs[i], clock);
			}
		}
	}

	/// <summary>AI 하나가 만드는 게임. 아래 칸은 만드는 중, 고르는 중, 결과 셋 중 하나</summary>
	public sealed class NoWorkJobCard
	{
		private const float REEL_FACES_PER_SECOND = 30f;

		private readonly NoWorkSession session;
		private readonly RoomIcons icons;
		private readonly int slot;
		private readonly VisualElement root;
		private readonly VisualElement face;
		private readonly Label title;
		private readonly Label line;
		private readonly VisualElement progress;
		private readonly VisualElement progressFill;
		private readonly VisualElement choices;
		private readonly Label estimate;
		private readonly Label risk;
		private readonly Label result;
		private readonly VisualElement polish;
		private string shownFace = string.Empty;
		private int shownReel;

		public NoWorkJobCard(VisualElement parent, NoWorkSession session, RoomIcons icons, INoWorkControls controls, int slot)
		{
			this.session = session;
			this.icons = icons;
			this.slot = slot;
			NoWorkTexts texts = session.Content.Texts;
			root = RoomHudKit.Panel(parent, "nw-card");
			VisualElement head = RoomHudKit.Box(root, "nw-card__head");
			face = RoomHudKit.Box(head, "nw-card__face");
			VisualElement words = RoomHudKit.Box(head, "nw-card__words");
			title = RoomHudKit.Text(words, "nw-card__title");
			line = RoomHudKit.Text(words, "nw-card__line");

			VisualElement foot = RoomHudKit.Box(root, "nw-card__foot");
			progress = RoomHudKit.Box(foot, "nw-card__bar");
			progressFill = RoomHudKit.Box(progress, "nw-card__fill");
			choices = RoomHudKit.Box(foot, "nw-card__choices");
			Button release = RoomHudKit.TextButton(choices, "nw-card__release", texts.ReleaseButton, () => controls.Release(slot));
			estimate = RoomHudKit.Text(release, "nw-card__small");
			Button retry = RoomHudKit.TextButton(choices, "nw-card__retry", texts.RetryButton, () => controls.Polish(slot));
			risk = RoomHudKit.Text(retry, "nw-card__small");
			result = RoomHudKit.Text(foot, "nw-card__result");
			polish = RoomHudKit.Box(RoomHudKit.Box(root, "nw-card__polish"), "nw-card__polish-fill");
		}

		public void Show(bool isShown) => RoomHudKit.Show(root, isShown);

		public void Tick(NoWorkJob job, float clock)
		{
			bool isWorking = job.Phase == NoWorkJobPhase.Working;
			bool isReady = job.Phase == NoWorkJobPhase.Ready;
			root.EnableInClassList("nw-card--working", isWorking);
			root.EnableInClassList("nw-card--ready", isReady);
			root.EnableInClassList("nw-card--lost", job.Phase == NoWorkJobPhase.Lost);
			title.text = job.Title;
			line.text = job.Line;
			ShowFace(NoWorkArt.Maker("face", slot, job.Phase, clock));

			RoomHudKit.Show(progress, isWorking);
			RoomHudKit.Show(choices, isReady);
			RoomHudKit.Show(result, isWorking == false && isReady == false);
			polish.style.width = Length.Percent(isReady ? (float)session.Formulas.PolishProgress(job) * 100f : 0f);
			if (isWorking)
			{
				progressFill.style.width = Length.Percent((float)session.Formulas.WorkProgress(job) * 100f);
			}
			else if (isReady)
			{
				estimate.text = session.Captions.Estimate(job);
				risk.text = session.Captions.RetryRisk(job);
			}
			else if (job.Phase == NoWorkJobPhase.Retrying)
			{
				Roll(job, clock);
			}
			else
			{
				result.text = session.Captions.Result(job);
			}
		}

		private void Roll(NoWorkJob job, float clock)
		{
			int reel = (int)(clock * REEL_FACES_PER_SECOND);
			if (reel == shownReel)
				return;
			shownReel = reel;
			result.text = session.Captions.RetryFace(job, NoWorkRig.Pick(session.Content.Rules.Retry.ReelFaces));
		}

		private void ShowFace(string name)
		{
			if (name == shownFace)
				return;
			shownFace = name;
			face.style.backgroundImage = new StyleBackground(icons.Get(name));
		}
	}
}
