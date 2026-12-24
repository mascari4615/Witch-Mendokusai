using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>택배에서 나온 룰렛. 결과는 규칙이 이미 정했고 여기는 도는 척만</summary>
	public sealed class NoWorkRoulettePanel
	{
		private const int FACES = 18;
		private const float REEL_SECONDS = 0.95f;
		private const float SLOWING = 2.2f;
		private const float HIT_SECONDS = 0.35f;
		private const int UNKNOWN = -1;

		private static readonly int[] PRIZE_LOOKS = { 0, 5, 35 };

		private readonly NoWorkSession session;
		private readonly VisualElement root;
		private readonly VisualElement box;
		private readonly Label upper;
		private readonly Label center;
		private readonly Label lower;
		private readonly Label pot;
		private readonly Label risk;
		private readonly Button spin;
		private readonly Button take;
		private int seen = UNKNOWN;
		private int shownFace = UNKNOWN;

		public NoWorkRoulettePanel(VisualElement parent, NoWorkSession session, INoWorkControls controls)
		{
			this.session = session;
			NoWorkTexts texts = session.Content.Texts;
			root = RoomHudKit.Box(parent, "nw-roulette");
			box = RoomHudKit.Panel(RoomHudKit.Panel(root, "nw-roulette__shade"), "nw-roulette__box");
			VisualElement reel = RoomHudKit.Box(box, "nw-roulette__reel");
			upper = RoomHudKit.Text(reel, "nw-roulette__side");
			center = RoomHudKit.Text(reel, "nw-roulette__center");
			lower = RoomHudKit.Text(reel, "nw-roulette__side");
			RoomHudKit.Box(reel, "nw-roulette__dim").AddToClassList("nw-roulette__dim--top");
			RoomHudKit.Box(reel, "nw-roulette__dim").AddToClassList("nw-roulette__dim--bottom");
			pot = RoomHudKit.Text(box, "nw-roulette__pot");
			VisualElement buttons = RoomHudKit.Box(box, "nw-roulette__buttons");
			spin = RoomHudKit.TextButton(buttons, "nw-roulette__spin", texts.RouletteSpin, controls.Spin);
			risk = RoomHudKit.Text(spin, "nw-card__small");
			take = RoomHudKit.TextButton(buttons, "nw-roulette__take", texts.RouletteTake, controls.TakePot);
			Open();
		}

		public void BringToFront() => root.BringToFront();

		/// <summary>새 상자. 아직 아무것도 안 나옴</summary>
		public void Open()
		{
			NoWorkRoulette roulette = session.State.Roulette;
			seen = roulette == null || roulette.Spins == 0 ? UNKNOWN : roulette.Result;
			shownFace = UNKNOWN;
			upper.text = string.Empty;
			lower.text = string.Empty;
		}

		public void Tick()
		{
			NoWorkRoulette roulette = session.State.Roulette;
			RoomHudKit.Show(root, roulette != null);
			if (roulette == null)
				return;
			if (roulette.Phase == NoWorkRoulettePhase.Spinning)
				Turn(roulette);
			else
				shownFace = UNKNOWN;

			center.text = seen == UNKNOWN ? session.Content.Texts.RouletteUnknown : session.Captions.RouletteFace(seen);
			foreach (int prize in PRIZE_LOOKS)
				center.EnableInClassList($"nw-roulette__center--{prize}", seen == prize);
			center.style.scale = new Scale(Vector2.one * HitSize(roulette));
			pot.text = session.Captions.RoulettePot(roulette);
			risk.text = session.Captions.RouletteRisk(roulette);
			spin.SetEnabled(session.CanSpin);
			take.SetEnabled(session.CanSpin);
		}

		/// <summary>빠르게 돌다 느려져 마지막 칸이 결과</summary>
		private void Turn(NoWorkRoulette roulette)
		{
			NoWorkRouletteRules rules = session.Content.Rules.Roulette;
			float left = 1f - Mathf.Min(1f, (float)roulette.Time / REEL_SECONDS);
			int face = (int)(FACES * (1f - Mathf.Pow(left, SLOWING)));
			if (face == shownFace)
				return;
			shownFace = face;
			seen = face >= FACES ? roulette.Result : NoWorkRig.Pick(rules.ReelFaces);
			upper.text = session.Captions.RouletteFace(NoWorkRig.Pick(rules.UpperFaces));
			lower.text = session.Captions.RouletteFace(NoWorkRig.Pick(rules.LowerFaces));
		}

		/// <summary>멈춘 순간 한 번 커졌다 돌아옴</summary>
		private static float HitSize(NoWorkRoulette roulette)
		{
			bool hasStopped = roulette.Phase == NoWorkRoulettePhase.Bust || (roulette.Phase == NoWorkRoulettePhase.Waiting && roulette.Spins > 0);
			float progress = (float)roulette.Time / HIT_SECONDS;
			if (hasStopped == false || progress >= 1f)
				return 1f;
			return progress < 0.6f ? Mathf.Lerp(1.7f, 0.9f, progress / 0.6f) : Mathf.Lerp(0.9f, 1f, (progress - 0.6f) / 0.4f);
		}
	}
}
