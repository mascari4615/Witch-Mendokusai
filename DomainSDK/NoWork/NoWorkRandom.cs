using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>최소표준 LCG. 원본 대조와 같은 수열. State 를 씨앗으로 다시 넣으면 이어짐</summary>
	public sealed class NoWorkRandom
	{
		private const long MULTIPLIER = 16807;
		private const long MODULUS = 2147483647;

		private long state;

		public NoWorkRandom(int seed)
		{
			// 0 은 영원히 0 인 수열
			state = seed % MODULUS;
			if (state <= 0)
				state += MODULUS - 1;
		}

		public int State => (int)state;

		/// <summary>0 초과 1 미만</summary>
		public double Next()
		{
			state = state * MULTIPLIER % MODULUS;
			return state / (double)MODULUS;
		}

		public int Next(int exclusiveMaximum) => (int)(Next() * exclusiveMaximum);

		public T Pick<T>(IReadOnlyList<T> items) => items[Next(items.Count)];
	}
}
