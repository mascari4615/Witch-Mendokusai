using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 위협 판정의 "범위 안" 한 곳. 적 생성과 반납, 화면 처치, 얼음, 장식 그리기가 같은 판정을 씀
	/// - 어깨 시점 (던전): 플레이어 둘레 반경 안. 카메라가 플레이어 바로 뒤라 절두체가 앞쪽 좁은 콘이 되고 옆과 뒤가 빠지기 때문
	/// - 그 밖 (쿼터뷰, 마을, 터치 모드): 카메라 절두체 (CombatView.CalculatePlanes) 그대로
	/// 반경 값과 켜고 끄기의 주인은 CameraManager (매 프레임 SetRadius). 반경 0 이면 절두체
	/// 반경 판정은 XZ 평면 거리 제곱 비교. 높이는 무시
	/// </summary>
	public static class ThreatReach
	{
		/// <summary> 지금 쓰는 반경 (m). 0 이면 반경 판정 없음 (절두체) </summary>
		public static float Radius { get; private set; }

		/// <summary> 반경 판정 중. 거짓이면 절두체 </summary>
		public static bool IsRadial => Radius > 0f;

		public static void SetRadius(float radius) => Radius = Mathf.Max(0f, radius);

		/// <summary>
		/// 한 번의 판정 묶음을 준비. 절두체 모드면 planes 를 채우고, 반경 모드면 카메라 없이도 성립해 planes 를 안 건드림
		/// 절두체 모드에서 카메라가 없으면 (전환 중) 거짓
		/// </summary>
		public static bool Prepare(Camera camera, Plane[] planes)
		{
			if (IsRadial)
				return true;
			if (camera == null)
				return false;
			CombatView.CalculatePlanes(camera, planes);
			return true;
		}

		/// <summary>
		/// bounds 가 범위 안인가 (일부라도 걸치면 안). origin 은 플레이어 위치, padding 은 여유 (m).
		/// Prepare 가 참을 준 뒤에 부름
		/// </summary>
		public static bool Contains(Vector3 origin, Bounds bounds, Plane[] planes, float padding)
			=> IsRadial ? ContainsRadial(origin, bounds, Radius, padding) : ContainsFrustum(planes, bounds, padding);

		/// <summary> 순수 반경 판정 (시험용). 경계 위는 안. 높이는 무시 </summary>
		public static bool ContainsRadial(Vector3 origin, Bounds bounds, float radius, float padding)
		{
			float reach = radius + padding;
			return SqrDistanceXZ(origin, bounds) <= reach * reach;
		}

		/// <summary> 절두체 판정. 여유만큼 bounds 를 사방으로 넓혀 검사 </summary>
		public static bool ContainsFrustum(Plane[] planes, Bounds bounds, float padding)
		{
			bounds.Expand(padding * 2f);
			return GeometryUtility.TestPlanesAABB(planes, bounds);
		}

		/// <summary> origin 에서 bounds 까지 XZ 평면 최단 거리 제곱. bounds 안이면 0 </summary>
		public static float SqrDistanceXZ(Vector3 origin, Bounds bounds)
		{
			Vector3 center = bounds.center;
			Vector3 extents = bounds.extents;
			float dx = Mathf.Max(Mathf.Abs(origin.x - center.x) - extents.x, 0f);
			float dz = Mathf.Max(Mathf.Abs(origin.z - center.z) - extents.z, 0f);
			return dx * dx + dz * dz;
		}
	}
}
