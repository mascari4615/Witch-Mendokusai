namespace WitchMendokusai
{
	/// <summary>끝난 판의 수들. 결과 화면이 표로 보임. 씨앗은 같은 판을 다시 건네는 번호</summary>
	public readonly struct TowerDefenseMatchSummary
	{
		public readonly int Seed;
		public readonly int Built;
		public readonly int Lost;
		public readonly int Killed;
		public readonly int Leaked;
		public readonly int PeakEnemies;
		/// <summary>시간이 올린 마수 강도 배수</summary>
		public readonly float Pressure;

		public TowerDefenseMatchSummary(int seed, int built, int lost, int killed, int leaked, int peakEnemies, float pressure)
		{
			Seed = seed;
			Built = built;
			Lost = lost;
			Killed = killed;
			Leaked = leaked;
			PeakEnemies = peakEnemies;
			Pressure = pressure;
		}
	}
}
