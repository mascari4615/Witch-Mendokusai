using System;

namespace WitchMendokusai
{
	/// <summary>HUD 조각이 공통으로 받는 것. 판의 명령은 Session 에 바로, 모드의 일은 아래 손잡이로</summary>
	public sealed class AugmentDefenseHudContext
	{
		public AugmentDefenseSettings Settings { get; set; }
		public AugmentDefenseSession Session { get; set; }
		public AugmentDefensePortraits Portraits { get; set; }
		public AugmentDefenseInfoCard Card { get; set; }
		public Func<bool> IsTouch { get; set; }
		public Action Restart { get; set; }
		public Action Exit { get; set; }
		public Action OpenMenu { get; set; }
		public Action<float> Zoom { get; set; }
		public Action Fit { get; set; }
		public int BestWave { get; set; }

		public AugmentDefenseRun Run => Session.Run;
	}
}
