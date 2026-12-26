using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
		// 얼굴 살의 노멀도 매끈하게 (AvatarFaceNormals). 윤곽선 노멀을 구운 뒤에 바꿈. 규칙을 바꾸면 AvatarFaceNormals.VERSION 을 올림
		public const string FACE_MARKER = "wm-outline-normals;face-normals";

		// 치비보다 머리가 작은 모델이 표시 뒤에 붙이는 머리 크기 (치비 = 1)
		private const string HEAD_SCALE_KEY = ";head-scale=";

		// 머리 살이 따로 한 메시인 모델 (알리사). 텍스처 대신 메시 이름으로 살을 가림
		public const string HEAD_MESH_MARKER = "wm-outline-normals;face-normals;head-mesh";

		// 얼굴 노멀 규칙의 버전. 메타에 번호를 적으면 코드보다 메타가 먼저 읽힐 때 옛 코드가 몰라보고 건너뜀. 의존값으로 두면 새 코드가 올라온 뒤 다시 임포트됨
		private const string FACE_VERSION_DEPENDENCY = "wm-avatar-face-normals";

		private const string HEAD_BONE = "Head";
		private const string HEAD_MESH_PREFIX = "Fitted head";
		private const string MODEL_SUFFIX = "ChibiRig";
		private const string TEXTURE_SUFFIX = "_basecolor.jpg";

		// 같은 자리로 보는 정점 간격 (모델 단위의 역수)
		private const float POSITION_PRECISION = 100000f;
		// 이웃 정점이 접평면 위로 솟은 정도 (사인) 의 평균. 시작부터 선이 얇아지고 끝에서 사라짐
		private const float CREASE_FADE_START = 0.08f;
		private const float CREASE_FADE_END = 0.2f;

		// 올리면 프로젝트의 모델 전부가 다시 임포트됨
		public override uint GetVersion() => 3;

		[InitializeOnLoadMethod]
		internal static void RegisterFaceVersion()
		{
			AvatarFaceRegionSettings region = AvatarFaceRegionSettings.instance;
			AssetDatabase.RegisterCustomDependency(FACE_VERSION_DEPENDENCY, Hash128.Compute($"{AvatarFaceNormals.VERSION} {region.CenterUp:R} {region.HalfHeight:R} {region.HalfWidth:R}"));
		}

		/// <summary> 얼굴 살까지 매끈하게 하는 모델의 표시. 머리 크기가 치비와 같으면 FACE_MARKER 그대로 </summary>
		public static string FaceMarker(float headScale)
			=> Mathf.Approximately(headScale, 1f) ? FACE_MARKER : FACE_MARKER + HEAD_SCALE_KEY + headScale.ToString("R", CultureInfo.InvariantCulture);

		/// <summary> 얼굴 표시가 있는 모델이면 true 와 머리 크기 </summary>
		public static bool TryReadFaceMarker(string userData, out float headScale)
		{
			headScale = 1f;
			if (userData == FACE_MARKER)
				return true;
			const string PREFIX = FACE_MARKER + HEAD_SCALE_KEY;
			return userData.StartsWith(PREFIX, System.StringComparison.Ordinal)
				&& float.TryParse(userData.Substring(PREFIX.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out headScale) && headScale > 0f;
		}

		private void OnPostprocessModel(GameObject root)
		{
			bool smoothsFace = TryReadFaceMarker(assetImporter.userData, out float headScale);
			bool smoothsHeadMesh = assetImporter.userData == HEAD_MESH_MARKER;
			if (assetImporter.userData != MARKER && smoothsFace == false && smoothsHeadMesh == false)
				return;
			if (smoothsFace || smoothsHeadMesh)
				context.DependsOnCustomDependency(FACE_VERSION_DEPENDENCY);
			foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
				Bake(skinned.sharedMesh);
			foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
				Bake(filter.sharedMesh);
			if (smoothsFace)
				SmoothFace(root, headScale);
			if (smoothsHeadMesh)
				SmoothHeadMesh(root);
		}

		private void SmoothHeadMesh(GameObject root)
		{
			SkinnedMeshRenderer skin = System.Array.Find(root.GetComponentsInChildren<SkinnedMeshRenderer>(true), skinned => skinned.name.StartsWith(HEAD_MESH_PREFIX));
			if (skin == null)
				throw new System.InvalidOperationException("머리 살 메시가 없음: " + assetPath);
			AvatarFaceNormals.ApplyWhole(skin.sharedMesh);
		}

		private void SmoothFace(GameObject root, float headScale)
		{
			string name = Path.GetFileNameWithoutExtension(assetPath).Replace(MODEL_SUFFIX, string.Empty).ToLowerInvariant();
			string texturePath = assetPath.Substring(0, assetPath.LastIndexOf('/') + 1) + name + TEXTURE_SUFFIX;
			context.DependsOnSourceAsset(texturePath);
			foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
			{
				int head = System.Array.FindIndex(skinned.bones, bone => bone.name == HEAD_BONE);
				if (head < 0)
					throw new System.InvalidOperationException("머리뼈가 없음: " + assetPath);
				Vector3 headPosition = skinned.sharedMesh.bindposes[head].inverse.GetColumn(3);
				AvatarFaceNormals.Apply(skinned.sharedMesh, headPosition, texturePath, headScale);
			}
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
