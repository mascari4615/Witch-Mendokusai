using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 지형에 투영되는 바닥 선 하나. 맵 오브젝트 표식, 머무름 진행 호, 판 경계가 같이 씀
	// 공유 재질 (MapObjectSettings.GroundLineMaterial), 개체별 값은 MaterialPropertyBlock
	public sealed class GroundLine : MonoBehaviour
	{
		private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
		private static readonly int RADIUS_ID = Shader.PropertyToID("_Radius");
		private static readonly int WIDTH_ID = Shader.PropertyToID("_Width");
		private static readonly int BOX_SIZE_ID = Shader.PropertyToID("_BoxSize");
		private static readonly int CORNERS_ID = Shader.PropertyToID("_Corners");
		private static readonly int START_ANGLE_ID = Shader.PropertyToID("_StartAngle");
		private static readonly int ARC_ID = Shader.PropertyToID("_Arc");

		private MaterialPropertyBlock block;
		private MeshRenderer lineRenderer;
		private Color color;
		private float width;

		public static GroundLine Make(Transform parent, string lineName, Material material, Color color, float width)
		{
			GameObject owner = new(lineName);
			owner.transform.SetParent(parent, false);
			owner.AddComponent<MeshFilter>().sharedMesh = GroundProjectionMesh.Box;
			GroundLine line = owner.AddComponent<GroundLine>();
			line.lineRenderer = owner.AddComponent<MeshRenderer>();
			line.lineRenderer.sharedMaterial = material;
			line.lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
			line.lineRenderer.receiveShadows = false;
			line.block = new MaterialPropertyBlock();
			line.color = color;
			line.width = width;
			return line;
		}

		public void SetVisible(bool visible) => lineRenderer.enabled = visible;

		// 닫힌 정다각형. 꼭짓점이 많으면 원. radius 는 중심에서 꼭짓점까지
		// coversWholeMap 은 판 경계처럼 지형 높낮이를 다 덮는 큰 선
		public void SetPolygon(int corners, float radius, float startAngle, bool coversWholeMap = false) => Apply(corners, radius, startAngle, 1f, coversWholeMap);

		// 원의 일부. ratio 만큼 한 바퀴를 채움
		public void SetArc(float radius, float ratio) => Apply(0, radius, 0f, ratio, false);

		private void Apply(int corners, float radius, float startAngle, float arc, bool coversWholeMap)
		{
			float reach = radius + width;
			float height = coversWholeMap ? GroundProjectionHeight.Unlimited(reach) : GroundProjectionHeight.For(reach);
			transform.localScale = new Vector3(reach * 2f, height, reach * 2f);
			block.SetColor(COLOR_ID, color);
			block.SetFloat(RADIUS_ID, radius);
			block.SetFloat(WIDTH_ID, width);
			block.SetFloat(BOX_SIZE_ID, reach * 2f);
			block.SetFloat(CORNERS_ID, corners);
			block.SetFloat(START_ANGLE_ID, startAngle);
			block.SetFloat(ARC_ID, arc);
			lineRenderer.SetPropertyBlock(block);
		}
	}
}
