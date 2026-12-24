using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>정산을 한 일씩 보여 줌. 셈은 이미 끝나 있고 여기는 차례와 그림만</summary>
	public sealed class RentDayChain
	{
		private const float FLOAT_SECONDS = 0.8f;
		private const float FAST_FLOAT_SECONDS = 0.25f;

		private readonly RentDayContent content;
		private readonly RentDayStage stage;
		private readonly RentDayHud hud;
		private readonly Dictionary<RentDayCell, RentDayActor> actors = new();
		private RentDaySettlement settlement;
		private float clock;
		private float gap;
		private int next;

		public RentDayChain(RentDayContent content, RentDayStage stage, RentDayHud hud)
		{
			this.content = content;
			this.stage = stage;
			this.hud = hud;
		}

		public bool IsDone => next >= settlement.Events.Count;

		/// <summary>longest 는 일 하나 사이의 가장 긴 틈. 일이 많으면 더 촘촘해짐</summary>
		public void Begin(RentDaySettlement shown, float longest)
		{
			settlement = shown;
			actors.Clear();
			foreach (RentDayCell cell in shown.Cells)
			{
				RentDayActor actor = stage.ActorOf(cell.Piece);
				if (actor == null)
					continue;
				actor.Settled = cell;
				actors.Add(cell, actor);
			}
			next = 0;
			clock = 0f;
			gap = Mathf.Min(longest, 3f / Mathf.Max(1, shown.Events.Count));
		}

		public void ShowStart()
		{
			for (int i = 0; i < settlement.Cells.Count; i++)
			{
				if (TryGetActor(settlement.Cells[i], out RentDayActor actor))
					stage.SetValue(actor, settlement.StartValues[i]);
			}
		}

		public void ShowFinal()
		{
			foreach (RentDayCell cell in settlement.Cells)
			{
				if (cell.IsGone == false && TryGetActor(cell, out RentDayActor actor) && actor.IsLying == false)
					stage.SetValue(actor, cell.Value);
			}
		}

		public void Tick(float seconds, bool isFast)
		{
			clock += seconds;
			while (IsDone == false && clock >= gap)
			{
				clock -= gap;
				Fire(settlement.Events[next++], isFast ? FAST_FLOAT_SECONDS : FLOAT_SECONDS);
			}
		}

		// 먹힌 것과 열린 것은 몸이 먼저 사라짐
		private bool TryGetActor(RentDayCell cell, out RentDayActor actor) =>
			actors.TryGetValue(cell, out actor) && actor.IsLeaving == false && actor.IsGone == false;

		private void Fire(RentDayEvent happened, float floatSeconds)
		{
			hud.Log.AddNote(happened.ToNote());
			string text = RentDayText.Effect(content, happened.Kind, happened.Amount, happened.Made);
			if (TryGetActor(happened.Source, out RentDayActor source))
			{
				source.Hop = 1f;
				ShowSource(happened, source, text, floatSeconds);
			}

			string look = LookOf(happened);
			for (int i = 0; i < happened.Targets.Count; i++)
			{
				if (TryGetActor(happened.Targets[i], out RentDayActor target) == false)
					continue;
				target.Squash = 1f;
				if (happened.Kind != RentDayEventKind.Give)
					stage.SetValue(target, happened.Values[i]);
				stage.Float(target, text, floatSeconds, look);
				if (happened.Kind == RentDayEventKind.Jackpot)
					stage.Bits.Burst(target.Position, 130);
				else if (RentDayText.IsTimes(happened.Kind))
					stage.Bits.Burst(target.Position, 7, RoomBits.RED);
			}
			Sound(happened);
		}

		private void ShowSource(RentDayEvent happened, RentDayActor source, string text, float floatSeconds)
		{
			bool isEaten = happened.Kind == RentDayEventKind.Eat || happened.Kind == RentDayEventKind.Drink;
			if (isEaten && TryGetActor(happened.Targets[0], out RentDayActor eater))
			{
				stage.DropLabel(source);
				source.SwallowInto(eater);
			}
			else if (happened.Kind == RentDayEventKind.Open)
			{
				stage.Bits.Burst(source.Position, 26);
				stage.Float(source, text, floatSeconds, "gold");
				stage.Leave(source);
				stage.Shake = 0.2f;
			}
		}

		private void Sound(RentDayEvent happened)
		{
			switch (happened.Kind)
			{
				case RentDayEventKind.Jackpot:
					stage.Shake = 0.8f;
					hud.Banner.Announce($"{happened.Amount:0}배");
					UiSfx.Play(UiSfxEvent.Evolve);
					break;
				case RentDayEventKind.Bust:
					UiSfx.Play(UiSfxEvent.Blocked);
					break;
				case RentDayEventKind.Multiply:
				case RentDayEventKind.Drink:
					UiSfx.Play(UiSfxEvent.CardSelect);
					break;
				default:
					UiSfx.Play(UiSfxEvent.Slider);
					break;
			}
		}

		private static string LookOf(RentDayEvent happened)
		{
			if (happened.Kind == RentDayEventKind.Bust || happened.Made == RentDayItemKind.Bug)
				return "bad";
			if (happened.Kind == RentDayEventKind.Jackpot)
				return "jack";
			return RentDayText.IsTimes(happened.Kind) ? "hot" : string.Empty;
		}
	}
}
