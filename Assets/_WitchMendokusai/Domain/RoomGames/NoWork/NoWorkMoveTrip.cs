using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>이사 연출의 시간. 옛 방이 날아오르고 새 방이 아래에서 올라옴</summary>
	public sealed class NoWorkMoveTrip
	{
		private const float GONE = 0.9f;
		private const float COMING = 1.1f;
		private const float ARRIVED = 1.8f;
		private const float SETTLED = 2.1f;
		private const float DONE = 2.6f;
		private const float BELOW = -21f;

		private float age;

		public NoWorkMoveTrip(NoWorkPerkKind perk) => Perk = perk;

		public NoWorkPerkKind Perk { get; }

		/// <summary>옛 방이 다 날아간 뒤. 이때부터 새 집</summary>
		public bool IsOldRoomGone => age >= GONE;
		public bool HasMoved { get; set; }
		public bool IsDone => age >= DONE;

		/// <summary>방이 떠오른 높이 (m)</summary>
		public float Lift
		{
			get
			{
				if (age < GONE)
					return age * age * 26f;
				if (age < COMING)
					return BELOW;
				if (age < ARRIVED)
				{
					float left = 1f - ((age - COMING) / (ARRIVED - COMING));
					return BELOW * left * left;
				}
				return Mathf.Sin(Mathf.Min(1f, (age - ARRIVED) / (SETTLED - ARRIVED)) * Mathf.PI) * 0.35f;
			}
		}

		public void Tick(float seconds) => age += seconds;
	}
}
