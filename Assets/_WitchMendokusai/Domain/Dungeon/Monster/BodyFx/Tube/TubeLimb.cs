using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 마디 위치들을 지나는 매끈한 관 하나 (촉수 한 줄기, 다리 하나). 뿌리에서 끝으로 가늘어지고 끝은 둥긂
	/// - points 의 트랜스폼 위치를 따라가거나 (촉수), 다른 컴포넌트가 Rebuild 로 점을 건네줌 (다리)
	/// - 메시 만들기는 TubeMeshBuilder, 곡선과 반지름은 TubeMath. 이 컴포넌트는 월드 점을 로컬로 옮겨 메시에 쓰기만 함
	/// - MeshFilter 와 MeshRenderer 가 같은 오브젝트에 있어야 함. 월드 배율은 균일하다고 가정
	/// </summary>
	// 마디 사슬 (100), 발 디딤 (110), 다리 막대 (120) 가 점을 옮긴 뒤에 그림
	[DefaultExecutionOrder(130)]
	[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
	public sealed class TubeLimb : MonoBehaviour
	{
		[SerializeField, Tooltip("관이 따라갈 마디 트랜스폼 (뿌리부터 끝). 비우면 Rebuild 로 점을 건네받음")] private Transform[] points;
		[SerializeField, Min(0.001f), Tooltip("뿌리 반지름 (월드 미터)")] private float rootRadius = 0.08f;
		[SerializeField, Min(0.001f), Tooltip("끝 반지름 (월드 미터)")] private float tipRadius = 0.02f;
		[SerializeField, Min(0f), Tooltip("뿌리 혹의 추가 굵기 비율. 0 이면 혹 없음")] private float bulbRatio = 0.35f;
		[SerializeField, Range(0.05f, 1f), Tooltip("혹이 이어지는 길이 (관 전체 길이 비율)")] private float bulbLength = 0.25f;
		[SerializeField, Range(3, 16), Tooltip("관 둘레 분할 수")] private int sides = 8;
		[SerializeField, Range(1, 8), Tooltip("마디 사이를 곡선으로 쪼개는 수")] private int subdivisions = 4;

		private readonly List<Vector3> raw = new();
		private readonly List<Vector3> smooth = new();
		private readonly List<Vector3> local = new();
		private readonly List<float> radii = new();
		private readonly TubeMeshBuilder builder = new();
		private Mesh mesh;

		private void OnEnable()
		{
			mesh = new Mesh { name = name + "_Tube" };
			mesh.MarkDynamic();
			GetComponent<MeshFilter>().sharedMesh = mesh;
			Refresh();
		}

		private void OnDisable()
		{
			if (mesh != null)
				Destroy(mesh);
		}

		private void LateUpdate() => Refresh();

		/// <summary> points 트랜스폼이 있으면 그 위치로 관을 다시 만듦. 없으면 아무것도 안 함 (Rebuild 로 건네받는 관) </summary>
		public void Refresh()
		{
			if (points == null || points.Length < 2)
				return;
			raw.Clear();
			foreach (Transform point in points)
				raw.Add(point.position);
			Rebuild(raw);
		}

		/// <summary> 월드 점 목록 (뿌리부터 끝) 으로 관을 다시 만듦 </summary>
		public void Rebuild(IReadOnlyList<Vector3> worldPoints)
		{
			if (mesh == null)
			{
				mesh = new Mesh { name = name + "_Tube" };
				GetComponent<MeshFilter>().sharedMesh = mesh;
			}
			TubeMath.Smooth(worldPoints, subdivisions, smooth);
			float scale = Mathf.Max(transform.lossyScale.x, 0.0001f);
			local.Clear();
			radii.Clear();
			for (int i = 0; i < smooth.Count; i++)
			{
				local.Add(transform.InverseTransformPoint(smooth[i]));
				float t = smooth.Count > 1 ? (float)i / (smooth.Count - 1) : 0f;
				radii.Add(TubeMath.Radius(t, rootRadius, tipRadius, bulbRatio, bulbLength) / scale);
			}
			builder.Build(mesh, local, radii, sides);
		}

		/// <summary> 반지름을 바꿈. 다리 크기 배율 같은 곳에서 부름 (월드 미터) </summary>
		public void SetRadii(float newRootRadius, float newTipRadius)
		{
			rootRadius = Mathf.Max(newRootRadius, 0.001f);
			tipRadius = Mathf.Max(newTipRadius, 0.001f);
		}
	}
}
