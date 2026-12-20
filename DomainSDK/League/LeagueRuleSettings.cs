using System;

namespace WitchMendokusai
{
	/// <summary>경기 규칙 수치. 게임에서는 자산 (LeagueRulesSO) 이 채움</summary>
	[Serializable]
	public class LeagueRuleSettings
	{
		public int TeamSize = 3;
		public int MaxPlanRows = 8;
		public int MaxCharge = 3;
		public int BasicAttackCharge = 1;
		// 이 행동 수를 넘기면 무승부
		public int ActionLimit = 180;
		// 한 라운드로 묶어 세는 행동 수
		public int ActionsPerRound = 6;
		// 다음 행동까지 걸리는 시간은 이 값 나누기 속도
		public double TurnLength = 100d;
		public int StatusTurns = 2;
		public int BurnDamage = 9;
		public int PoisonDamage = 7;
		public int SlowSpeedLoss = 10;
		public double ShieldReduction = 0.5d;
		public double AdvantageMultiplier = 1.5d;
	}
}
