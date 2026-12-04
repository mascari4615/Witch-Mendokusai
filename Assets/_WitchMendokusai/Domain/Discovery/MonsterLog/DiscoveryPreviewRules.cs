using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 도감 몬스터 3D 보기의 순수 규칙. 카메라와 화면 없이 계산만 해서 시험할 수 있음.
	/// 보일지 (CanShow3D), 몸 크기에 맞춘 칸 채움 비율 (FillRatio), 카메라 거리 (CameraDistance), 몸 범위 재기 (TryMeasure).
	/// </summary>
	public static class DiscoveryPreviewRules
	{
		private const float HALF = 0.5f;
		private const float MIN_DIVISOR = 0.0001f;

		/// <summary>
		/// 3D 로 보여 줄지. body 는 설정이 3D 일 때만 값이 있음 (MonsterViewSettings.ResolveBody).
		/// 못 만난 종은 3D 가 아니라 검은 실루엣 스프라이트.
		/// </summary>
		public static bool CanShow3D(bool met, GameObject body) => met && body != null;

		/// <summary>
		/// 몸의 큰 쪽 길이에 비례해 칸을 채우는 비율. 작은 몸을 지나치게 키우지 않고 큰 몸은 칸을 넘지 않게 범위를 좁힘.
		/// referenceExtent 길이의 몸이 baseFill 만큼 보임.
		/// </summary>
		public static float FillRatio(float bodyExtent, float referenceExtent, float baseFill, float minFill, float maxFill)
		{
			float proportional = baseFill * bodyExtent / Mathf.Max(MIN_DIVISOR, referenceExtent);
			return Mathf.Clamp(proportional, minFill, maxFill);
		}

		/// <summary>정사각 칸에서 몸의 큰 쪽 길이가 fillRatio 만큼 보이는 카메라 거리.</summary>
		public static float CameraDistance(float bodyExtent, float fieldOfViewDegrees, float fillRatio)
		{
			float halfFieldOfView = fieldOfViewDegrees * HALF * Mathf.Deg2Rad;
			return bodyExtent * HALF / (Mathf.Tan(halfFieldOfView) * Mathf.Max(MIN_DIVISOR, fillRatio));
		}

		/// <summary>켜진 메시 렌더러 전체의 월드 범위. 입자, VFX, 선 같은 효과 렌더러는 범위가 몸보다 훨씬 부풀어 있어서 뺌. 잴 것이 없으면 false.</summary>
		public static bool TryMeasure(GameObject root, out Bounds bounds)
		{
			bounds = new Bounds(root.transform.position, Vector3.zero);
			bool found = false;
			foreach (Renderer bodyRenderer in root.GetComponentsInChildren<Renderer>())
			{
				if (bodyRenderer.enabled == false || IsBodyMesh(bodyRenderer) == false)
				{
					continue;
				}
				if (found)
				{
					bounds.Encapsulate(bodyRenderer.bounds);
				}
				else
				{
					bounds = bodyRenderer.bounds;
					found = true;
				}
			}
			return found;
		}

		private static bool IsBodyMesh(Renderer bodyRenderer) => bodyRenderer is MeshRenderer || bodyRenderer is SkinnedMeshRenderer;
	}
}
