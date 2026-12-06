using UnityEngine;

namespace WitchMendokusai
{
	// 크기 비교 진열용 키 재기. 프리팹 루트 발 (루트 y) 에서 보이는 몸체 렌더러 꼭대기까지의 높이 (Unity 세계 단위, u)
	// 몸체가 아닌 렌더러 (그림자, 체력바, 표식, 입자, 궤적, 선) 는 뺌. 정본 memo/wm/design/art/scale-canon.md
	public static class ScaleMeasure
	{
		private static readonly string[] NON_BODY_NAME_PARTS = { "Shadow", "HPBar", "Marker", "Canopy", "Interaction", "Label" };

		/// <summary> 몸체 높이 (u). 몸체 렌더러가 없으면 0 </summary>
		public static float BodyHeight(GameObject root)
		{
			if (TryBodyBounds(root, out Bounds bounds) == false)
				return 0f;
			return Mathf.Max(0f, bounds.max.y - root.transform.position.y);
		}

		/// <summary> 몸체 렌더러 경계의 폭 (가로 세로 중 큰 쪽, u) </summary>
		public static float BodyWidth(GameObject root)
		{
			if (TryBodyBounds(root, out Bounds bounds) == false)
				return 0f;
			return Mathf.Max(bounds.size.x, bounds.size.z);
		}

		public static bool TryBodyBounds(GameObject root, out Bounds bounds)
		{
			bounds = default;
			bool found = false;
			foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
			{
				if (IsBody(renderer) == false)
					continue;
				if (found == false)
				{
					bounds = renderer.bounds;
					found = true;
				}
				else
					bounds.Encapsulate(renderer.bounds);
			}
			return found;
		}

		private static bool IsBody(Renderer renderer)
		{
			if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
				return false;
			if (renderer is MeshRenderer meshRenderer && meshRenderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh == null)
				return false;
			if (renderer.bounds.size.sqrMagnitude <= 0f)
				return false;
			string name = renderer.name;
			foreach (string part in NON_BODY_NAME_PARTS)
			{
				if (name.Contains(part))
					return false;
			}
			return true;
		}
	}
}
