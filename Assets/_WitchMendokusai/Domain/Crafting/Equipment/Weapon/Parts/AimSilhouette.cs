using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 다음 공격이 닿을 자리를 발밑에 반투명으로 까는 바닥 실루엣. 지형에 투영
	// 모양은 공격 판정 상자의 바닥 면적 (끝이 뾰족한 칼날꼴), 방향과 크기는 쓰는 쪽이 정함
	public class AimSilhouette : MonoBehaviour
	{
		private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
		private static readonly int TIP_RATIO_ID = Shader.PropertyToID("_TipRatio");

		[SerializeField] private MeshFilter meshFilter;
		[SerializeField] private MeshRenderer meshRenderer;
		[SerializeField] private Color color = new(0f, 0f, 0f, 0.4f);
		[SerializeField, Range(0f, 1f), Tooltip("끝이 뾰족해지는 길이. 앞뒤 길이에 대한 비율")] private float tipRatio = 0.35f;

		private Vector4 footprint;
		private Vector3 center;
		private bool hasFootprint;

		private void Awake()
		{
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
			meshRenderer.enabled = false;
			meshFilter.sharedMesh = GroundProjectionMesh.Box;
			MaterialPropertyBlock block = new();
			block.SetColor(COLOR_ID, color);
			block.SetFloat(TIP_RATIO_ID, tipRatio);
			meshRenderer.SetPropertyBlock(block);
		}

		// 판정 상자의 바닥 면적. 공격 좌표 기준 (x 오른쪽, z 정면)
		public void SetFootprint(float minX, float maxX, float minZ, float maxZ)
		{
			Vector4 next = new(minX, maxX, minZ, maxZ);
			if (hasFootprint && next == footprint)
				return;
			footprint = next;
			hasFootprint = true;
			Rebuild();
		}

		public void Show(Vector3 origin, Vector3 direction)
		{
			if (hasFootprint == false || direction.sqrMagnitude < 0.0001f)
			{
				Hide();
				return;
			}
			Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
			transform.SetPositionAndRotation(origin + rotation * center, rotation);
			meshRenderer.enabled = true;
		}

		public void Hide() => meshRenderer.enabled = false;

		private void Rebuild()
		{
			float sizeX = footprint.y - footprint.x;
			float sizeZ = footprint.w - footprint.z;
			if (sizeX <= 0f || sizeZ <= 0f)
			{
				hasFootprint = false;
				return;
			}
			center = new Vector3((footprint.x + footprint.y) * 0.5f, 0f, (footprint.z + footprint.w) * 0.5f);
			// 높이는 공격 기준점에서 잼. 가장 먼 끝까지 닿게
			float reach = center.magnitude + Mathf.Max(sizeX, sizeZ) * 0.5f;
			transform.localScale = new Vector3(sizeX, GroundProjectionHeight.For(reach), sizeZ);
		}
	}
}
