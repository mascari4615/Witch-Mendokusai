namespace WitchMendokusai
{
	/// <summary>씨앗이 같으면 같은 판. 상태가 숫자 하나라 저장도 숫자 하나</summary>
	public sealed class RentDayRandom
	{
		private const long MULTIPLIER = 16807;
		private const long MODULUS = 2147483647;

		private long state;

		public RentDayRandom(int seed)
		{
			state = seed % MODULUS;
			if (state <= 0)
				state += MODULUS - 1;
		}

		/// <summary>0 이상 1 미만</summary>
		public double Next()
		{
			state = state * MULTIPLIER % MODULUS;
			return state / (double)MODULUS;
		}

		public int Next(int exclusiveMaximum) => (int)(Next() * exclusiveMaximum);
	}
}
