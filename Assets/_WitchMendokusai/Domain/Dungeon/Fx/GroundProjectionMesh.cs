using UnityEngine;

namespace WitchMendokusai
{
	// 바닥 투영 (GroundProjection.hlsl) 이 그리는 한 변 1 의 상자. 납작한 판 대신 씀
	// localScale 의 x 와 z 가 표시 크기, y 가 투영하는 높이 범위. 중심은 바닥 높이
	public static class GroundProjectionMesh
	{
		private static Mesh box;

		public static Mesh Box => box != null ? box : box = Build();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetState() => box = null;

		private static Mesh Build()
		{
			Mesh mesh = new()
			{
				name = nameof(GroundProjectionMesh),
				hideFlags = HideFlags.HideAndDontSave,
				vertices = new Vector3[]
				{
					new(-0.5f, -0.5f, -0.5f), new(0.5f, -0.5f, -0.5f), new(0.5f, -0.5f, 0.5f), new(-0.5f, -0.5f, 0.5f),
					new(-0.5f, 0.5f, -0.5f), new(0.5f, 0.5f, -0.5f), new(0.5f, 0.5f, 0.5f), new(-0.5f, 0.5f, 0.5f),
				},
				// 바깥에서 볼 때 시계 방향
				triangles = new[]
				{
					0, 1, 2, 0, 2, 3,
					4, 6, 5, 4, 7, 6,
					0, 5, 1, 0, 4, 5,
					1, 6, 2, 1, 5, 6,
					2, 7, 3, 2, 6, 7,
					3, 4, 0, 3, 7, 4,
				},
			};
			mesh.RecalculateBounds();
			return mesh;
		}
	}
}
