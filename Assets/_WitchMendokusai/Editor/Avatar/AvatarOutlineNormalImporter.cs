using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 윤곽선용 매끈한 노멀을 모델 임포트 때 접선 칸에 구움. 면 경계에서 갈라진 노멀로 부풀리면 선이 끊기기 때문
	/// 모델 임포터의 userData 에 MARKER 가 있는 모델만 대상. 접선 칸을 쓰는 까닭은 뼈 변형을 같이 받는 칸이라서 (UV 칸은 안 받음)
	/// 접선의 w 에는 선 굵기 배율을 담음. 안으로 꺾인 자리 (입 둘레, 주름 속) 는 0. 거기서는 부풀린 면이 면 위로 비쳐 군선이 됨
	/// 노멀 맵을 쓰는 재질에는 표시를 붙이지 않을 것
	/// </summary>
	public sealed class AvatarOutlineNormalImporter : AssetPostprocessor
	{
		public const string MARKER = "wm-outline-normals";

		// 같은 자리로 보는 정점 간격 (모델 단위의 역수)
		private const float POSITION_PRECISION = 100000f;
		// 이웃 정점이 접평면 위로 솟은 정도 (사인) 의 평균. 시작부터 선이 얇아지고 끝에서 사라짐
		private const float CREASE_FADE_START = 0.08f;
		private const float CREASE_FADE_END = 0.2f;

		public override uint GetVersion() => 2;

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
			Dictionary<Vector3Int, float> widths = CreaseWidths(mesh, vertices, sums);
			Vector4[] tangents = new Vector4[vertices.Length];
			for (int i = 0; i < vertices.Length; i++)
			{
				Vector3Int key = Key(vertices[i]);
				sums.TryGetValue(key, out Vector3 sum);
				Vector3 smooth = sum == Vector3.zero ? normals[i] : sum.normalized;
				float width = widths.TryGetValue(key, out float found) ? found : 1f;
				tangents[i] = new Vector4(smooth.x, smooth.y, smooth.z, width);
			}
			mesh.tangents = tangents;
		}

		// 자리마다 이웃 방향이 노멀 쪽으로 얼마나 솟는지 평균을 냄. 볼록하면 음수, 오목하면 양수
		private static Dictionary<Vector3Int, float> CreaseWidths(Mesh mesh, Vector3[] vertices, Dictionary<Vector3Int, Vector3> sums)
		{
			Dictionary<Vector3Int, float> rises = new();
			Dictionary<Vector3Int, int> counts = new();
			for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
			{
				int[] triangles = mesh.GetTriangles(subMesh);
				for (int i = 0; i < triangles.Length; i += 3)
				{
					for (int corner = 0; corner < 3; corner++)
					{
						Vector3 current = vertices[triangles[i + corner]];
						Vector3Int key = Key(current);
						Vector3 normal = sums[key].normalized;
						for (int step = 1; step < 3; step++)
						{
							Vector3 toNeighbor = vertices[triangles[i + (corner + step) % 3]] - current;
							rises.TryGetValue(key, out float rise);
							counts.TryGetValue(key, out int count);
							rises[key] = rise + Vector3.Dot(normal, toNeighbor.normalized);
							counts[key] = count + 1;
						}
					}
				}
			}
			Dictionary<Vector3Int, float> widths = new(rises.Count);
			foreach (KeyValuePair<Vector3Int, float> pair in rises)
				widths[pair.Key] = 1f - Mathf.InverseLerp(CREASE_FADE_START, CREASE_FADE_END, pair.Value / counts[pair.Key]);
			return widths;
		}

		private static Vector3Int Key(Vector3 position) => Vector3Int.RoundToInt(position * POSITION_PRECISION);
	}
}
