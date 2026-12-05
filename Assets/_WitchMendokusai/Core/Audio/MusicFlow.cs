using System.Collections.Generic;

namespace WitchMendokusai
{
	// 음악 전환 판단. 엔진 없이 시험할 수 있게 AudioManager 에서 뗌
	public static class MusicFlow
	{
		// 요청한 상태로 바꿔야 하나. 같은 상태를 다시 요청하면 곡을 처음부터 다시 틀지 않음
		// 승패 연출 중에는 던전과 보스 요청을 무시 (연출 지연 동안 웨이브가 돌아 보스가 나오거나 잡혀도 침묵 유지)
		// 승패 상태는 장면 전환이나 결과창의 실험실 요청으로만 빠져나감
		public static bool ShouldSwitch(bool hasCurrent, MusicState current, MusicState requested)
		{
			if (hasCurrent == false)
				return true;
			if (current == requested)
				return false;
			bool inOutcome = current == MusicState.Victory || current == MusicState.Defeat;
			bool combatRequest = requested == MusicState.Dungeon || requested == MusicState.Boss;
			return (inOutcome && combatRequest) == false;
		}

		// 지금 곡이 끝났을 때 다시 틀어야 하나. 경로가 빈 상태 (조용히 두기) 는 다시 틀 것이 없음
		public static bool ShouldRestart(bool loop, bool hasEventPath, bool stopped)
			=> loop && hasEventPath && stopped;

		// 상태는 바뀌어도 같은 곡이면 이어서 틀기 (시작 화면에서 로비처럼 같은 곡을 쓰는 상태 사이)
		public static bool IsSameTrack(string currentPath, string nextPath)
			=> string.IsNullOrEmpty(nextPath) == false && currentPath == nextPath;

		// 지금 곡이 새 상태의 풀에 들어 있나. 들어 있으면 새 상태로 바뀌어도 이어서 틀기
		public static bool IsInPool(IReadOnlyList<string> pool, string currentPath)
		{
			foreach (string path in pool)
			{
				if (IsSameTrack(currentPath, path))
					return true;
			}
			return false;
		}

		// 풀에서 곡 하나 고르기. 난수 (0 이상 1 이하) 는 부르는 쪽이 줌. 풀이 둘 이상이면 직전 곡은 피함
		// 빈 풀은 빈 문자열 (조용히 둠). 풀이 전부 직전과 같은 경로뿐이면 그 곡
		public static string PickTrack(IReadOnlyList<string> pool, string previousPath, float randomValue)
		{
			if (pool.Count == 0)
				return string.Empty;
			if (pool.Count == 1)
				return pool[0];

			int candidateCount = 0;
			foreach (string path in pool)
			{
				if (IsSameTrack(previousPath, path) == false)
					candidateCount++;
			}
			if (candidateCount == 0)
				return pool[0];

			int pickIndex = (int)(randomValue * candidateCount);
			if (pickIndex < 0)
				pickIndex = 0;
			if (pickIndex > candidateCount - 1)
				pickIndex = candidateCount - 1;

			foreach (string path in pool)
			{
				if (IsSameTrack(previousPath, path))
					continue;
				if (pickIndex == 0)
					return path;
				pickIndex--;
			}
			return pool[0];
		}
	}
}
