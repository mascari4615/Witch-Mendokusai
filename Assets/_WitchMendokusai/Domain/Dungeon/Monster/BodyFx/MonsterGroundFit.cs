using UnityEngine;

namespace WitchMendokusai
{
	// 3D 몸 하나의 지형 접지. 간격을 두고 발 둘레 네 점의 지면을 재고, 사이는 보간
	public sealed class MonsterGroundFit
	{
		private static readonly RaycastHit[] hitBuffer = new RaycastHit[8];

		private GroundFit target = GroundFit.Identity;
		private GroundFit current = GroundFit.Identity;
		private float nextSampleTime;

		public GroundFit Current => current;

		// 풀에서 다시 나올 때 옛 지형의 값이 남지 않게
		public void Reset()
		{
			target = GroundFit.Identity;
			current = GroundFit.Identity;
			nextSampleTime = 0f;
		}

		public GroundFit Step(GroundFitTuning tuning, Vector3 footPosition, float footRadius, float now, float deltaTime)
		{
			if (tuning.Enabled == false || footRadius <= 0f)
				return GroundFit.Identity;
			if (now >= nextSampleTime)
			{
				nextSampleTime = now + tuning.SampleInterval * Random.Range(0.8f, 1.2f);
				target = Sample(tuning, footPosition, footRadius);
			}
			float blend = 1f - Mathf.Exp(-tuning.FollowRate * deltaTime);
			current = new GroundFit(Quaternion.Slerp(current.Tilt, target.Tilt, blend), Mathf.Lerp(current.YOffset, target.YOffset, blend));
			return current;
		}

		private static GroundFit Sample(GroundFitTuning tuning, Vector3 foot, float radius)
		{
			float plusX = Height(tuning, foot + Vector3.right * radius, foot.y);
			float minusX = Height(tuning, foot + Vector3.left * radius, foot.y);
			float plusZ = Height(tuning, foot + Vector3.forward * radius, foot.y);
			float minusZ = Height(tuning, foot + Vector3.back * radius, foot.y);
			return GroundFitMath.Fit(foot.y, plusX, minusX, plusZ, minusZ, radius, tuning.MaxTiltDegrees, tuning.MaxDrop, tuning.MaxRaise);
		}

		// 가장 높은 바닥 (유닛 몸과 트리거 제외). 못 찾으면 발 높이
		private static float Height(GroundFitTuning tuning, Vector3 point, float fallbackY)
		{
			Vector3 origin = new(point.x, fallbackY + tuning.CastUp, point.z);
			int count = Physics.RaycastNonAlloc(origin, Vector3.down, hitBuffer, tuning.CastUp + tuning.CastDown, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
			float best = float.NegativeInfinity;
			for (int i = 0; i < count; i++)
			{
				RaycastHit hit = hitBuffer[i];
				if (hit.rigidbody != null && hit.rigidbody.TryGetComponent(out UnitMovement _))
					continue;
				if (hit.point.y > best)
					best = hit.point.y;
			}
			return best == float.NegativeInfinity ? fallbackY : best;
		}
	}
}
