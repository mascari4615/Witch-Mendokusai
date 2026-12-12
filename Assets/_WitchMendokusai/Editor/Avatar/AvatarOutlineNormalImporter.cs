using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 윤곽선용 매끈한 노멀을 모델 임포트 때 접선 칸에 구움. 면 경계에서 갈라진 노멀로 부풀리면 선이 끊기기 때문
	/// 모델 임포터의 userData 에 MARKER 가 있는 모델만 대상. 접선 칸을 쓰는 까닭은 뼈 변형을 같이 받는 칸이라서 (UV 칸은 안 받음)
	/// 노멀 맵을 쓰는 재질에는 표시를 붙이지 않을 것
	/// </summary>
	public sealed class AvatarOutlineNormalImporter : AssetPostprocessor
	{
		public const string MARKER = "wm-outline-normals";

		// 같은 자리로 보는 정점 간격 (모델 단위의 역수)
		private const float POSITION_PRECISION = 100000f;

		public override uint GetVersion() => 1;

		private void OnPostprocessModel(GameObject root)
		{
			if (assetImporter.userData != MARKER)
				return;
			foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
				Bake(skinned.sharedMesh);
			foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
				Bake(filter.sharedMesh);
		}

		private static void Bake(Mesh mesh)
		{
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			Dictionary<Vector3Int, Vector3> sums = new();
			for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
			{
				int[] triangles = mesh.GetTriangles(subMesh);
				for (int i = 0; i < triangles.Length; i += 3)
				{
					for (int corner = 0; corner < 3; corner++)
					{
						int current = triangles[i + corner];
						Vector3 toNext = vertices[triangles[i + (corner + 1) % 3]] - vertices[current];
						Vector3 toPrevious = vertices[triangles[i + (corner + 2) % 3]] - vertices[current];
						// 모서리 각으로 무게를 줘서 삼각형이 나뉜 모양에 덜 휘둘림
						Vector3 weighted = normals[current] * Vector3.Angle(toNext, toPrevious);
						Vector3Int key = Key(vertices[current]);
						sums.TryGetValue(key, out Vector3 sum);
						sums[key] = sum + weighted;
					}
				}
			}
			Vector4[] tangents = new Vector4[vertices.Length];
			for (int i = 0; i < vertices.Length; i++)
			{
				sums.TryGetValue(Key(vertices[i]), out Vector3 sum);
				Vector3 smooth = sum == Vector3.zero ? normals[i] : sum.normalized;
				tangents[i] = new Vector4(smooth.x, smooth.y, smooth.z, 1f);
			}
			mesh.tangents = tangents;
		}

		private static Vector3Int Key(Vector3 position) => Vector3Int.RoundToInt(position * POSITION_PRECISION);
	}
}
