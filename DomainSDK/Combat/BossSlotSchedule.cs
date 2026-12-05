using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	// 예산 방식 던전의 보스 슬롯 시각표. 슬롯마다 나올 시각 (초) 이 있고, 예고는 5초 전 같은 리드 앞서 한 번, 등장은 시각에 한 번
	// 시각과 경과만으로 판정하는 순수 클래스. 무엇이 나올지는 밖이 정함
	public sealed class BossSlotSchedule
	{
		public const int NONE = -1;

		private readonly float[] slotSeconds;
		private readonly bool[] announced;
		private readonly bool[] spawned;

		public BossSlotSchedule(IReadOnlyList<float> slotSeconds)
		{
			this.slotSeconds = new float[slotSeconds.Count];
			for (int index = 0; index < slotSeconds.Count; index++)
			{
				if (slotSeconds[index] < 0f)
				{
					throw new ArgumentOutOfRangeException(nameof(slotSeconds), $"슬롯 {index} 의 시각 {slotSeconds[index]} 이 0 보다 작음");
				}
				this.slotSeconds[index] = slotSeconds[index];
			}
			announced = new bool[slotSeconds.Count];
			spawned = new bool[slotSeconds.Count];
		}

		public int Count => slotSeconds.Length;

		public float SecondsOf(int slotIndex) => slotSeconds[slotIndex];

		// 지금 예고할 슬롯의 번호. 없으면 NONE. 한 번 내면 다시 안 냄
		// 판 시작과 함께 나오는 슬롯 (예고할 틈이 없는 것) 과 이미 시각이 지난 슬롯은 예고 없이 넘김
		public int NextAnnounce(float elapsedSeconds, float leadSeconds)
		{
			for (int index = 0; index < slotSeconds.Length; index++)
			{
				if (announced[index] || elapsedSeconds < slotSeconds[index] - leadSeconds)
				{
					continue;
				}
				announced[index] = true;
				if (slotSeconds[index] - elapsedSeconds > 0f)
				{
					return index;
				}
			}
			return NONE;
		}

		// 지금 내보낼 슬롯의 번호. 없으면 NONE. 한 번 내면 다시 안 냄. 놓친 슬롯도 다음 틱에 나옴
		public int NextSpawn(float elapsedSeconds)
		{
			for (int index = 0; index < slotSeconds.Length; index++)
			{
				if (spawned[index] || elapsedSeconds < slotSeconds[index])
				{
					continue;
				}
				spawned[index] = true;
				return index;
			}
			return NONE;
		}
	}
}
