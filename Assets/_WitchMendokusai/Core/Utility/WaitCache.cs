using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 밀리초 양자화 공용 WaitForSeconds 캐시
	public static class WaitCache
	{
		private static readonly Dictionary<int, WaitForSeconds> cache = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStaticState()
		{
			cache.Clear();
		}

		public static WaitForSeconds Get(float seconds)
		{
			if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f)
				return GetByMilliseconds(0);

			int ms = Mathf.RoundToInt(seconds * 1000f);
			return GetByMilliseconds(ms);
		}

		public static void ClearForTest() => cache.Clear();

		private static WaitForSeconds GetByMilliseconds(int ms)
		{
			if (cache.TryGetValue(ms, out WaitForSeconds wait) == false)
			{
				wait = new WaitForSeconds(ms * 0.001f);
				cache[ms] = wait;
			}
			return wait;
		}
	}
}
