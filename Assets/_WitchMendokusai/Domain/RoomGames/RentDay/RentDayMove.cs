namespace WitchMendokusai
{
	/// <summary>이사 연출. 방이 떠올라 사라지고 새 집이 밑에서 올라옴</summary>
	public sealed class RentDayMove
	{
		private const float SWAP = 0.9f;
		private const float ARRIVE = 1.1f;
		private const float ARRIVE_SECONDS = 0.7f;
		private const float END = 2.7f;
		private const float RISE = 26f;
		private const float DEPTH = -21f;

		private float clock = END;
		private bool hasSwapped;

		public bool IsRunning => clock < END;

		/// <summary>방이 떠 있는 높이 (m)</summary>
		public float Lift
		{
			get
			{
				if (IsRunning == false)
					return 0f;
				if (clock < SWAP)
					return clock * clock * RISE;
				if (clock < ARRIVE)
					return DEPTH;
				float left = 1f - ((clock - ARRIVE) / ARRIVE_SECONDS);
				return left > 0f ? DEPTH * left * left : 0f;
			}
		}

		public void Begin()
		{
			clock = 0f;
			hasSwapped = false;
		}

		public void Stop() => clock = END;

		/// <summary>옛집이 다 사라진 순간 한 번만 참</summary>
		public bool Tick(float seconds)
		{
			clock += seconds;
			if (hasSwapped || clock < SWAP)
				return false;
			hasSwapped = true;
			return true;
		}
	}
}
