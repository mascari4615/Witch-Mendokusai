using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 몸 앞 땅의 기울기. 앞으로 뻗는 근접 판정 상자를 비탈에 눕히는 데 씀.
	/// 앞에 땅이 없거나 (절벽 끝) 한도보다 가파르면 (벽) 수평 그대로
	/// </summary>
	public static class GroundSlope
	{
		private static readonly RaycastHit[] HITS = new RaycastHit[16];

		/// <summary> 발 위치에서 flat 방향으로 reach 앞의 땅을 향하는 방향 </summary>
		public static Vector3 Along(Vector3 feet, Vector3 flat, float reach, float maxDegrees)
		{
			flat.y = 0f;
			if (flat.sqrMagnitude <= Vector3.kEpsilon)
				return flat;
			flat = flat.normalized;
			float maxRise = Mathf.Tan(maxDegrees * Mathf.Deg2Rad) * reach;
			Vector3 origin = feet + flat * reach + Vector3.up * (maxRise + 0.05f);
			int count = Physics.RaycastNonAlloc(origin, Vector3.down, HITS, maxRise * 2f + 0.1f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
			float nearest = float.PositiveInfinity;
			float rise = 0f;
			for (int index = 0; index < count; index++)
			{
				if (HITS[index].distance >= nearest || HITS[index].collider.GetComponentInParent<GroundSurface>() == null)
					continue;
				nearest = HITS[index].distance;
				rise = HITS[index].point.y - feet.y;
			}
			return (flat * reach + Vector3.up * rise).normalized;
		}
	}
}
