using System.Diagnostics;

namespace WitchMendokusai
{
	/// <summary>
	/// Motor 의 Physics 질의 호출 수 계측. 에디터와 계측 변형 (UNITY_INCLUDE_INSTRUMENTATION) 에서만 집계
	/// Unity 7 에서 DEVELOPMENT_BUILD 기호 삭제. 쓰면 분석기 오류 UAC0009
	/// 릴리스 변형은 Count* 호출 지점이 컴파일 단계에서 지워져 비용 0.
	/// 메인 스레드 전용. 값은 누적이므로 구간 측정은 <see cref="Capture"/> 두 번의 차이로 계산
	/// </summary>
	public static class MotorQueryStats
	{
		public readonly struct Snapshot
		{
			public readonly long Ticks;
			public readonly long CapsuleCasts;
			public readonly long CapsuleCastSaturations;
			public readonly long OverlapCapsules;
			public readonly long OverlapCapsuleSaturations;
			public readonly long Raycasts;
			public readonly long RaycastAllFallbacks;
			public readonly long RaycastAllSaturations;
			public readonly long ComputePenetrations;

			public Snapshot(long ticks, long capsuleCasts, long capsuleCastSaturations, long overlapCapsules,
				long overlapCapsuleSaturations, long raycasts, long raycastAllFallbacks, long raycastAllSaturations,
				long computePenetrations)
			{
				Ticks = ticks;
				CapsuleCasts = capsuleCasts;
				CapsuleCastSaturations = capsuleCastSaturations;
				OverlapCapsules = overlapCapsules;
				OverlapCapsuleSaturations = overlapCapsuleSaturations;
				Raycasts = raycasts;
				RaycastAllFallbacks = raycastAllFallbacks;
				RaycastAllSaturations = raycastAllSaturations;
				ComputePenetrations = computePenetrations;
			}

			/// <summary> 질의 호출 총합 (포화 횟수는 호출의 부분집합이라 제외) </summary>
			public long TotalQueries => CapsuleCasts + OverlapCapsules + Raycasts + RaycastAllFallbacks + ComputePenetrations;

			/// <summary> this - earlier. 두 시점 사이의 증가분 </summary>
			public Snapshot Since(Snapshot earlier) => new(
				Ticks - earlier.Ticks,
				CapsuleCasts - earlier.CapsuleCasts,
				CapsuleCastSaturations - earlier.CapsuleCastSaturations,
				OverlapCapsules - earlier.OverlapCapsules,
				OverlapCapsuleSaturations - earlier.OverlapCapsuleSaturations,
				Raycasts - earlier.Raycasts,
				RaycastAllFallbacks - earlier.RaycastAllFallbacks,
				RaycastAllSaturations - earlier.RaycastAllSaturations,
				ComputePenetrations - earlier.ComputePenetrations);
		}

		private static long ticks;
		private static long capsuleCasts;
		private static long capsuleCastSaturations;
		private static long overlapCapsules;
		private static long overlapCapsuleSaturations;
		private static long raycasts;
		private static long raycastAllFallbacks;
		private static long raycastAllSaturations;
		private static long computePenetrations;

		/// <summary> 이 빌드가 질의를 세는가. false 면 Capture 값은 항상 0 </summary>
		public static bool IsEnabled
		{
			get
			{
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
				return true;
#else
				return false;
#endif
			}
		}

		public static Snapshot Capture() => new(ticks, capsuleCasts, capsuleCastSaturations, overlapCapsules,
			overlapCapsuleSaturations, raycasts, raycastAllFallbacks, raycastAllSaturations, computePenetrations);

		public static void Reset()
		{
			ticks = 0;
			capsuleCasts = 0;
			capsuleCastSaturations = 0;
			overlapCapsules = 0;
			overlapCapsuleSaturations = 0;
			raycasts = 0;
			raycastAllFallbacks = 0;
			raycastAllSaturations = 0;
			computePenetrations = 0;
		}

		[Conditional("UNITY_EDITOR"), Conditional("UNITY_INCLUDE_INSTRUMENTATION")]
		public static void CountTick() => ticks++;

		[Conditional("UNITY_EDITOR"), Conditional("UNITY_INCLUDE_INSTRUMENTATION")]
		public static void CountCapsuleCast(int hitCount, int bufferCapacity)
		{
			capsuleCasts++;
			if (hitCount >= bufferCapacity)
				capsuleCastSaturations++;
		}

		[Conditional("UNITY_EDITOR"), Conditional("UNITY_INCLUDE_INSTRUMENTATION")]
		public static void CountOverlapCapsule(int overlapCount, int bufferCapacity)
		{
			overlapCapsules++;
			if (overlapCount >= bufferCapacity)
				overlapCapsuleSaturations++;
		}

		/// <summary> 최근접 한 건 Raycast. 대부분의 접지와 천장 판정 </summary>
		[Conditional("UNITY_EDITOR"), Conditional("UNITY_INCLUDE_INSTRUMENTATION")]
		public static void CountRaycast() => raycasts++;

		/// <summary> 자기 몸이 먼저 잡혀 전체 조회로 내려간 호출 </summary>
		[Conditional("UNITY_EDITOR"), Conditional("UNITY_INCLUDE_INSTRUMENTATION")]
		public static void CountRaycastAll(int hitCount, int bufferCapacity)
		{
			raycastAllFallbacks++;
			if (hitCount >= bufferCapacity)
				raycastAllSaturations++;
		}

		[Conditional("UNITY_EDITOR"), Conditional("UNITY_INCLUDE_INSTRUMENTATION")]
		public static void CountComputePenetration() => computePenetrations++;
	}
}
