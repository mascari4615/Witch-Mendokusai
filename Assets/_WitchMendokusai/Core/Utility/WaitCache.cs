using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 밀리초 양자화 공용 WaitForSeconds / WaitForSecondsRealtime 캐시
	public static class WaitCache
	{
		private static readonly Dictionary<int, WaitForSeconds> cache = new();
		private static readonly Dictionary<int, WaitForSecondsRealtime> realtimeCache = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStaticState()
		{
			cache.Clear();
			realtimeCache.Clear();
		}

		public static WaitForSeconds Get(float seconds)
		{
			if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f)
				return GetByMilliseconds(0);

			int ms = Mathf.RoundToInt(seconds * 1000f);
			return GetByMilliseconds(ms);
		}

		public static WaitForSecondsRealtime GetRealtime(float seconds)
		{
			if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f)
				return GetRealtimeByMilliseconds(0);

			int ms = Mathf.RoundToInt(seconds * 1000f);
			return GetRealtimeByMilliseconds(ms);
		}

		public static void ClearForTest()
		{
			cache.Clear();
			realtimeCache.Clear();
		}

		private static WaitForSeconds GetByMilliseconds(int ms)
		{
			if (cache.TryGetValue(ms, out WaitForSeconds wait) == false)
			{
				wait = new WaitForSeconds(ms * 0.001f);
				cache[ms] = wait;
			}
			return wait;
		}

		private static WaitForSecondsRealtime GetRealtimeByMilliseconds(int ms)
		{
			if (realtimeCache.TryGetValue(ms, out WaitForSecondsRealtime wait) == false)
			{
				wait = new WaitForSecondsRealtime(ms * 0.001f);
				realtimeCache[ms] = wait;
			}
			return wait;
		}
	}
}
