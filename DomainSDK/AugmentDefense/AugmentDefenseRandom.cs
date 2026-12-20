namespace WitchMendokusai
{
	/// <summary>씨앗이 같으면 상점, 보상, 증강이 같은 판. 32비트 상태 하나라 저장도 숫자 하나</summary>
	public sealed class AugmentDefenseRandom
	{
		private const double RANGE = 4294967296.0;

		private uint state;

		public AugmentDefenseRandom(int seed)
		{
			state = unchecked((uint)seed);
		}

		/// <summary>0 이상 1 미만</summary>
		public double Next()
		{
			unchecked
			{
				state += 0x6D2B79F5u;
				uint mixed = (state ^ (state >> 15)) * (1u | state);
				mixed = (mixed + ((mixed ^ (mixed >> 7)) * (61u | mixed))) ^ mixed;
				return (mixed ^ (mixed >> 14)) / RANGE;
			}
		}

		public int Next(int exclusiveMaximum) => (int)(Next() * exclusiveMaximum);
	}
}
