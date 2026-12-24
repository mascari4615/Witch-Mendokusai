using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>밤 하나의 진행. 먼저 힘 계산을 다 보여 주고, 끝나면 싸움</summary>
	public sealed class RentDayNight
	{
		private const float FAST = 3f;
		private const float LONGEST_STEP = 0.04f;
		private const float CHAIN_GAP = 0.34f;
		private const float WAIT_SECONDS = 0.9f;

		private readonly RentDayBattleView view;
		private readonly RentDayChain chain;
		private readonly RentDayHud hud;
		private RentDayBattle battle;
		private bool hasSettled;
		private bool hasShownPower;
		private float wait;

		public RentDayNight(RentDayBattleView view, RentDayChain chain, RentDayHud hud)
		{
			this.view = view;
			this.chain = chain;
			this.hud = hud;
		}

		public bool IsDone => battle.IsWon.HasValue;
		public int FoesLeft => battle.Foes.Count(foe => foe.IsDead == false);

		public void Begin(RentDayBattle started)
		{
			battle = started;
			hasSettled = false;
			hasShownPower = false;
			wait = WAIT_SECONDS;
			view.Show(started);
		}

		public void Tick(float seconds, bool isFast)
		{
			float left = seconds * (isFast ? FAST : 1f);
			if (hasSettled == false)
			{
				// 첫 걸음은 정산뿐. 싸움은 다 보여 준 뒤
				Step(LONGEST_STEP);
				hasSettled = true;
				chain.Begin(battle.Settlement, CHAIN_GAP);
				chain.ShowStart();
				return;
			}
			if (hasShownPower == false)
			{
				chain.Tick(left, isFast);
				if (chain.IsDone == false)
					return;
				chain.ShowFinal();
				hasShownPower = true;
				return;
			}
			if (wait > 0f)
			{
				wait -= left;
				if (wait <= 0f)
				{
					hud.Banner.Announce("싸운다");
					CombatSfx.Play(CombatSfxEvent.Warning);
				}
				return;
			}
			while (left > 0f && IsDone == false)
			{
				float step = Mathf.Min(LONGEST_STEP, left);
				Step(step);
				left -= step;
			}
		}

		private void Step(float seconds)
		{
			battle.Step(seconds);
			foreach (RentDayBattleEvent happened in battle.TakeEvents())
				view.Draw(happened);
		}
	}
}
