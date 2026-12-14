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

		/// <summary>마우스 휠 입력에 따른 카메라 거리 배율 계산. 음수 휠은 확대(가까워짐), 양수 휠은 축소(멀어짐).</summary>
		public static float ClampZoom(float currentScale, float wheelDeltaY, float step, float minScale, float maxScale)
		{
			if (Mathf.Approximately(wheelDeltaY, 0f))
			{
				return Mathf.Clamp(currentScale, minScale, maxScale);
			}
			float nextScale = currentScale + Mathf.Sign(wheelDeltaY) * step;
			return Mathf.Clamp(nextScale, minScale, maxScale);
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
				Bounds rendererBounds = BodyBounds(bodyRenderer);
				if (found)
				{
					bounds.Encapsulate(rendererBounds);
				}
				else
				{
					bounds = rendererBounds;
					found = true;
				}
			}
			return found;
		}

		private static bool IsBodyMesh(Renderer bodyRenderer) => bodyRenderer is MeshRenderer || bodyRenderer is SkinnedMeshRenderer;

		// 스킨 메시의 Renderer.bounds 는 에셋의 localBounds 라서 뼈가 키운 실제 모양보다 작을 수 있음 (진흙 슬라임: bounds 0.71 폭, 구운 정점 1.15 폭).
		// 그 값으로 카메라를 잡으면 몸이 칸을 넘으므로, 스킨 메시는 지금 자세를 구워 정점으로 월드 범위를 잼. 구울 수 없으면 bounds 로 물러남.
		private static Bounds BodyBounds(Renderer bodyRenderer)
		{
			SkinnedMeshRenderer skinned = bodyRenderer as SkinnedMeshRenderer;
			if (skinned == null || skinned.sharedMesh == null)
			{
				return bodyRenderer.bounds;
			}

			Mesh baked = new Mesh();
			skinned.BakeMesh(baked, true);
			Vector3[] vertices = baked.vertices;
			DestroyMesh(baked);
			if (vertices.Length == 0)
			{
				return bodyRenderer.bounds;
			}

			// 구운 정점은 렌더러 로컬 공간이고 스케일은 이미 반영됨 (useScale)
			Matrix4x4 toWorld = Matrix4x4.TRS(skinned.transform.position, skinned.transform.rotation, Vector3.one);
			Bounds skinnedBounds = new Bounds(toWorld.MultiplyPoint3x4(vertices[0]), Vector3.zero);
			for (int index = 1; index < vertices.Length; index++)
			{
				skinnedBounds.Encapsulate(toWorld.MultiplyPoint3x4(vertices[index]));
			}
			return skinnedBounds;
		}

		private static void DestroyMesh(Mesh mesh)
		{
			if (Application.isPlaying)
			{
				Object.Destroy(mesh);
			}
			else
			{
				Object.DestroyImmediate(mesh);
			}
		}
	}
}
