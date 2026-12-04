using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 걸음 주기의 순수 수학. 모든 다리가 한 시계를 공유하고 다리마다 위상 (0..1) 만 다름
	/// - 위상이 걸음 창 안일 때만 발을 뗄 수 있어 다리들이 물결 (지네) 이나 번갈아 (거미 네 다리 번갈이) 로 걸음
	/// - 시계 진행, 트랜스폼은 MonsterLegStepper 몫
	/// </summary>
	public static class GaitMath
	{
		/// <summary> 한 주기에 걸리는 시간. 한 주기에 몸이 strideLength 만큼 가는 속도로 맞춤. 멈춰 있으면 maxSeconds </summary>
		public static float CyclePeriod(float speed, float strideLength, float minSeconds, float maxSeconds)
		{
			if (speed <= 0f)
				return maxSeconds;
			return Mathf.Clamp(strideLength / speed, minSeconds, maxSeconds);
		}

		/// <summary> 시계 clock (주기 단위, 무한히 커짐) 에 다리 위상 offset 을 더한 0..1 위상 </summary>
		public static float Phase(float clock, float offset) => Mathf.Repeat(clock + offset, 1f);

		/// <summary> 위상이 걸음 창 (한 주기의 앞 1 - dutyFactor) 안인가. dutyFactor 는 발이 땅에 붙어 있는 비율 </summary>
		public static bool InSwingWindow(float phase, float dutyFactor) => phase < 1f - dutyFactor;
	}
}
