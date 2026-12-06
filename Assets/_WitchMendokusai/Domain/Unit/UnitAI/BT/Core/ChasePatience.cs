namespace WitchMendokusai
{
	// 추적 길의 상태. 닿는 길 (Complete), 가장 가까운 닿는 곳까지만 (Partial), 길 없음 (Lost)
	public enum ChasePathQuality
	{
		Lost = 0,
		Partial = 1,
		Complete = 2,
	}

	// 이번 틱에 몬스터가 할 일
	public enum ChaseMode
	{
		// 길의 모퉁이를 따라감
		FollowPath = 0,
		// 길 없이 플레이어의 수평 위치로 곧장 다가감
		Approach = 1,
		// 인내가 다해 잠시 서서 기다림
		Wait = 2,
	}

	// 닿을 수 없는 플레이어 (공중, 높은 단) 를 쫓는 규칙. 몬스터마다 하나씩 쥠
	// - 길이 닿으면 따라가고 타이머를 비움
	// - 가장 가까운 닿는 곳으로 가는 길 (Partial) 이 남아 있으면 계속 따라감
	// - 길이 없거나 다 왔으면 patience 동안 수평으로 다가감. 넘기면 wait 동안 기다린 뒤 타이머를 비우고 다시 다가감
	public struct ChasePatience
	{
		private float unreachableSince;
		private bool counting;

		public ChaseMode Update(float now, ChasePathQuality quality, bool hasCornersLeft, float patience, float wait)
		{
			if (quality == ChasePathQuality.Complete)
			{
				counting = false;
				return ChaseMode.FollowPath;
			}
			if (counting == false)
			{
				counting = true;
				unreachableSince = now;
			}
			if (quality == ChasePathQuality.Partial && hasCornersLeft)
				return ChaseMode.FollowPath;
			float elapsed = now - unreachableSince;
			if (elapsed < patience)
				return ChaseMode.Approach;
			if (elapsed < patience + wait)
				return ChaseMode.Wait;
			unreachableSince = now;
			return ChaseMode.Approach;
		}

		public void Reset() => counting = false;
	}
}
