using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 씬이 열린 뒤 남은 무거운 준비를 로딩 화면 뒤에서 한 프레임에 한 단계씩 돌리는 줄
	// - 로딩 화면이 씬을 열기 직전에 Begin, 열린 뒤 Drain, 화면을 걷으며 End. Begin 부터 Drain 끝까지 무거운 Start 들이 TryDefer 로 줄을 섬
	// - 로딩 화면 없이 열린 씬 (에디터에서 바로 Play) 은 TryDefer 가 거절해 예전처럼 Start 에서 한 번에 준비
	public static class SceneStartup
	{
		private readonly struct Job
		{
			public readonly MonoBehaviour Owner;
			public readonly IEnumerator Steps;

			public Job(MonoBehaviour owner, IEnumerator steps)
			{
				Owner = owner;
				Steps = steps;
			}
		}

		private static readonly Queue<Job> jobs = new();
		private static int queuedCount;
		private static bool isAccepting;

		/// <summary>로딩 화면이 새 씬을 덮고 있음. 참이면 월드는 열렸어도 아직 놀 수 없음</summary>
		public static bool IsRunning { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() => End();

		public static void Begin()
		{
			End();
			IsRunning = true;
			isAccepting = true;
		}

		/// <summary>줄을 비우고 닫음. 로딩 화면이 걷히거나 도중에 사라질 때</summary>
		public static void End()
		{
			jobs.Clear();
			queuedCount = 0;
			isAccepting = false;
			IsRunning = false;
		}

		/// <summary>준비를 줄에 세움. 거짓이면 로딩 화면이 없으니 부른 쪽이 그 자리에서 끝까지 해야 함</summary>
		public static bool TryDefer(MonoBehaviour owner, IEnumerator steps)
		{
			if (isAccepting == false)
				return false;
			jobs.Enqueue(new Job(owner, steps));
			queuedCount++;
			return true;
		}

		/// <summary>선 순서대로 한 프레임에 한 단계씩. yield return null 하나가 한 단계. reportProgress 는 끝난 준비의 비율 (0 ~ 1)</summary>
		public static IEnumerator Drain(Action<float> reportProgress)
		{
			while (jobs.Count > 0)
			{
				reportProgress(1f - (float)jobs.Count / queuedCount);
				Job job = jobs.Dequeue();
				while (job.Owner != null && TryStep(job))
					yield return null;
				yield return null;
			}
			// 이 뒤에 온 준비는 꺼내 줄 사람이 없으니 받지 않음
			isAccepting = false;
			reportProgress(1f);
		}

		// 준비 하나가 터져도 로딩 화면에 갇히지 않게 기록하고 다음 준비로
		private static bool TryStep(Job job)
		{
			try
			{
				return job.Steps.MoveNext();
			}
			catch (Exception exception)
			{
				Debug.LogException(exception, job.Owner);
				return false;
			}
		}
	}
}
