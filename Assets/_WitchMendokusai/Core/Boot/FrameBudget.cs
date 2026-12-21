using System.Diagnostics;
using UnityEngine;

namespace WitchMendokusai
{
	// 여러 프레임에 나눠 하는 일이 이번 프레임 몫을 다 썼는지 알려 줌. 프레임이 바뀌면 스스로 새로 잼
	public sealed class FrameBudget
	{
		private readonly float limitMilliseconds;
		private readonly Stopwatch watch = new();
		private int frame = -1;

		public FrameBudget(float limitMilliseconds)
		{
			this.limitMilliseconds = limitMilliseconds;
		}

		public bool IsSpent
		{
			get
			{
				if (frame != Time.frameCount)
				{
					frame = Time.frameCount;
					watch.Restart();
					return false;
				}
				return watch.Elapsed.TotalMilliseconds >= limitMilliseconds;
			}
		}
	}
}
