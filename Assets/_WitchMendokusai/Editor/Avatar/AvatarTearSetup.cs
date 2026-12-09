using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 구운 눈물 (Blender 굽기: memo facearch tools/tear_unity_bake.py) 을 치비 프리팹에 붙임. 다시 돌려도 같은 결과 (멱등)
	/// 캐릭터 폴더의 Tear/ 에 두 파일이 있으면 붙음: &lt;Name&gt;TearPatch.fbx (머리 표면 패치), &lt;prefix&gt;_tear.json (눈과 경로 숫자)
	/// 1. 패치 모델 가져오기: 리그와 같은 축과 크기. 접선은 Unity 가 uv0 (경로 좌표) 에서 MikkTSpace 로 계산 (= 경로를 따라 내려가는 방향)
	/// 2. 굽기 값 (AvatarTearData): JSON 숫자에 더해, 패치 메시에서 눈 좌표 (uv1) 의 기울기와 얼굴 축을 최소제곱으로 맞춤. 메시 축 변환을 몰라도 됨
	/// 3. 프리팹: 패치를 Head 뼈 자식으로, 몸의 바인드 포즈로 놓음 (패치와 몸은 같은 메시 공간에서 구웠음). 렌더러는 꺼 둠. 뿌리에 AvatarTearDriver
	/// BakedChibiSetup 이 프리팹을 다시 만든 뒤에도 부르므로 치비 설정을 다시 돌려도 눈물이 남음
	/// </summary>
	public static class AvatarTearSetup
	{
		private const string TEAR_FOLDER = "Tear/";
		private const string PATCH_OBJECT_NAME = "TearPatch";
		private const string SHADER_NAME = "WM/Avatar Tear";
		private const string HEAD_BONE = "Head";
		private const float MAX_EYE_FIT_ERROR = 1e-3f;
		private const int MIN_SHARED_VERTICES = 12;

		// JsonUtility 가 읽는 굽기 JSON 의 모양 (tear_unity_bake.py 의 data)
		[Serializable]
		private sealed class TearBakeJson
		{
			public float[] xRange;
			public float[] arc;
			public float[] lid;
			public float[] shutLid;
			public float[] iris;
			public float[] anchor;
			public float side;
			public float unitWidth;
			public float pathLength;
			public float[] gravity;
		}

		[MenuItem("WM/Avatar/Setup Tear (Ring)")]
		private static void RunFromMenu()
		{
			StringBuilder log = new();
			AvatarFaceCharacter ring = AvatarFaceCharacters.Ring;
			Apply(ring.Folder, ring.Id, ring.RigPrefabPath, log);
			AssetDatabase.SaveAssets();
			Debug.Log(log.ToString());
		}

		private static string Pascal(string prefix) => char.ToUpper(prefix[0]) + prefix.Substring(1);
		public static string PatchPath(string folder, string prefix) => folder + TEAR_FOLDER + Pascal(prefix) + "TearPatch.fbx";
		public static string JsonPath(string folder, string prefix) => folder + TEAR_FOLDER + prefix + "_tear.json";
		public static string DataPath(string folder, string prefix) => folder + TEAR_FOLDER + Pascal(prefix) + "Tear.asset";
		public static string MaterialPath(string folder, string prefix) => folder + "Materials/" + Pascal(prefix) + "_Tear.mat";

		/// <summary> 굽기 파일이 있는 캐릭터면 붙이고 true. 없으면 아무것도 안 하고 false </summary>
		public static bool ApplyIfBaked(string folder, string prefix, string prefabPath, StringBuilder log)
		{
			if (File.Exists(JsonPath(folder, prefix)) == false || File.Exists(PatchPath(folder, prefix)) == false)
				return false;
			Apply(folder, prefix, prefabPath, log);
			return true;
		}

		public static void Apply(string folder, string prefix, string prefabPath, StringBuilder log)
		{
			log.Append("[tear " + prefix + "] ");
			Mesh patch = ImportPatch(PatchPath(folder, prefix), log);
			Material material = EnsureMaterial(MaterialPath(folder, prefix), log);
			TearBakeJson bake = JsonUtility.FromJson<TearBakeJson>(File.ReadAllText(JsonPath(folder, prefix)));
			AvatarTearData data = EnsureData(DataPath(folder, prefix), bake, patch, log);
			AttachToPrefab(prefabPath, patch, material, data, log);
		}

		private static Mesh ImportPatch(string path, StringBuilder log)
		{
			ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
			if (importer == null)
				throw new InvalidOperationException("눈물 패치 모델이 없음: " + path);
			// 리그 (BakedChibiSetup.ImportModel) 와 같은 축과 크기. 그래야 몸과 같은 메시 공간
			importer.globalScale = 1f;
			importer.useFileScale = true;
			importer.bakeAxisConversion = false;
			importer.importCameras = false;
			importer.importLights = false;
			importer.importBlendShapes = false;
			importer.importAnimation = false;
			importer.animationType = ModelImporterAnimationType.None;
			importer.materialImportMode = ModelImporterMaterialImportMode.None;
			importer.importNormals = ModelImporterNormals.Import;
			importer.importTangents = ModelImporterTangents.CalculateMikk;
			importer.isReadable = true;
			importer.SaveAndReimport();
			Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Single();
			log.Append("patch " + mesh.vertexCount + " verts; ");
			return mesh;
		}

		private static Material EnsureMaterial(string path, StringBuilder log)
		{
			Shader shader = Shader.Find(SHADER_NAME);
			if (shader == null)
				throw new InvalidOperationException("셰이더를 못 찾음: " + SHADER_NAME);
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (material == null)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				material = new Material(shader);
				AssetDatabase.CreateAsset(material, path);
			}
			else
				material.shader = shader;
			EditorUtility.SetDirty(material);
			log.Append("material; ");
			return material;
		}

		/// <summary>
		/// 눈 좌표 e (uv1) 를 패치 메시 위치 p 의 일차식 e = G p + c 로 맞춤 (정면 투영이라 정확히 일차). G 의 두 줄이 눈 x, y 의 기울기
		/// 굽기 단위 하나 = 메시 단위 몇인지 (k) 는 |G 첫 줄| = 1 / (메시 단위의 눈 폭) 에서 나옴
		/// </summary>
		public static void FitEyeGradient(Mesh patch, out Vector3 gradientX, out Vector3 gradientY, out float maxError)
		{
			Vector3[] positions = patch.vertices;
			System.Collections.Generic.List<Vector2> eye = new();
			patch.GetUVs(1, eye);
			if (eye.Count != positions.Length)
				throw new InvalidOperationException("패치 메시에 눈 좌표 (uv1) 가 없음");
			double[,] normal = new double[4, 4];
			double[,] right = new double[4, 2];
			for (int i = 0; i < positions.Length; i++)
			{
				double[] row = { positions[i].x, positions[i].y, positions[i].z, 1.0 };
				for (int rowIndex = 0; rowIndex < 4; rowIndex++)
				{
					for (int columnIndex = 0; columnIndex < 4; columnIndex++)
						normal[rowIndex, columnIndex] += row[rowIndex] * row[columnIndex];
					right[rowIndex, 0] += row[rowIndex] * eye[i].x;
					right[rowIndex, 1] += row[rowIndex] * eye[i].y;
				}
			}
			double[,] solution = Solve(normal, right);
			gradientX = new Vector3((float)solution[0, 0], (float)solution[1, 0], (float)solution[2, 0]);
			gradientY = new Vector3((float)solution[0, 1], (float)solution[1, 1], (float)solution[2, 1]);
			maxError = 0f;
			for (int i = 0; i < positions.Length; i++)
			{
				Vector2 fitted = new(Vector3.Dot(gradientX, positions[i]) + (float)solution[3, 0], Vector3.Dot(gradientY, positions[i]) + (float)solution[3, 1]);
				maxError = Mathf.Max(maxError, (fitted - eye[i]).magnitude);
			}
		}

		// 가우스 소거 (4x4, 오른쪽 열 둘)
		private static double[,] Solve(double[,] matrix, double[,] right)
		{
			int size = matrix.GetLength(0);
			int columns = right.GetLength(1);
			double[,] work = (double[,])matrix.Clone();
			double[,] rhs = (double[,])right.Clone();
			for (int pivot = 0; pivot < size; pivot++)
			{
				int best = pivot;
				for (int row = pivot + 1; row < size; row++)
				{
					if (Math.Abs(work[row, pivot]) > Math.Abs(work[best, pivot]))
						best = row;
				}
				if (Math.Abs(work[best, pivot]) < 1e-12)
					throw new InvalidOperationException("눈 좌표 맞춤의 행렬이 특이함 (패치가 평면에 가깝거나 비어 있음)");
				for (int column = 0; column < size; column++)
					(work[pivot, column], work[best, column]) = (work[best, column], work[pivot, column]);
				for (int column = 0; column < columns; column++)
					(rhs[pivot, column], rhs[best, column]) = (rhs[best, column], rhs[pivot, column]);
				for (int row = 0; row < size; row++)
				{
					if (row == pivot)
						continue;
					double factor = work[row, pivot] / work[pivot, pivot];
					for (int column = 0; column < size; column++)
						work[row, column] -= factor * work[pivot, column];
					for (int column = 0; column < columns; column++)
						rhs[row, column] -= factor * rhs[pivot, column];
				}
			}
			double[,] result = new double[size, columns];
			for (int row = 0; row < size; row++)
			{
				for (int column = 0; column < columns; column++)
					result[row, column] = rhs[row, column] / work[row, row];
			}
			return result;
		}

		private static AvatarTearData EnsureData(string path, TearBakeJson bake, Mesh patch, StringBuilder log)
		{
			FitEyeGradient(patch, out Vector3 gradientX, out Vector3 gradientY, out float maxError);
			if (maxError > MAX_EYE_FIT_ERROR)
				throw new InvalidOperationException($"눈 좌표가 메시 위치의 일차식으로 안 맞음 (최대 오차 {maxError}). 굽기와 가져오기 설정을 확인");
			// 메시 단위 -> 굽기 단위: 눈 폭이 메시 단위로 1/|gx|, 굽기 단위로 unitWidth
			float meshPerBake = 1f / (gradientX.magnitude * bake.unitWidth);
			Vector3 right = (bake.side * gradientX).normalized;
			Vector3 up = Vector3.ProjectOnPlane(-gradientY, right).normalized;
			Vector3 front = Vector3.Cross(right, up).normalized;
			Vector3 meanNormal = Vector3.zero;
			foreach (Vector3 normal in patch.normals)
				meanNormal += normal;
			if (Vector3.Dot(front, meanNormal) < 0f)
				front = -front;

			AvatarTearData data = AssetDatabase.LoadAssetAtPath<AvatarTearData>(path);
			if (data == null)
			{
				data = ScriptableObject.CreateInstance<AvatarTearData>();
				AssetDatabase.CreateAsset(data, path);
			}
			data.EditorAssign(new Vector2(bake.xRange[0], bake.xRange[1]), bake.arc, bake.lid, bake.shutLid, new Vector3(bake.iris[0], bake.iris[1], bake.iris[2]),
				new Vector2(bake.anchor[0], bake.anchor[1]), bake.side, bake.unitWidth, bake.pathLength, bake.gravity,
				gradientX * meshPerBake, gradientY * meshPerBake, right, up, front);
			data.Validate();
			EditorUtility.SetDirty(data);
			log.Append($"data (eye fit error {maxError:0.######}, mesh units per bake unit {meshPerBake:0.#####}); ");
			return data;
		}

		/// <summary> 몸 메시와 패치가 같은 메시 공간인지: 패치는 몸 삼각형을 잘게 나눈 것이라 원래 꼭짓점이 몸 꼭짓점과 겹쳐야 함. 겹치는 수 </summary>
		public static int CountSharedVertices(Mesh body, Mesh patch, float tolerance)
		{
			Vector3[] bodyVertices = body.vertices;
			float toleranceSquared = tolerance * tolerance;
			int shared = 0;
			foreach (Vector3 vertex in patch.vertices)
			{
				foreach (Vector3 bodyVertex in bodyVertices)
				{
					if ((bodyVertex - vertex).sqrMagnitude <= toleranceSquared)
					{
						shared++;
						break;
					}
				}
			}
			return shared;
		}

		/// <summary> 머리뼈에 묶인 몸 메시. 뼈 없는 스키닝 렌더러 (얼굴 부품) 는 몸이 아님 </summary>
		public static SkinnedMeshRenderer FindBody(GameObject root, Transform head) =>
			root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(renderer => Array.IndexOf(renderer.bones, head) >= 0);

		/// <summary>
		/// 머리뼈에 걸린 렌더러가 여럿인 리그 (알리사: 귀, 머리카락, 안경, 리본이 다 머리뼈) 는 이름으로 몸 피부 메시를 고름.
		/// bodyMeshName 이 null 이면 위의 하나뿐인 경우와 같음. 이름이 없거나 둘이면 Single 이 던짐
		/// </summary>
		public static SkinnedMeshRenderer FindBody(GameObject root, Transform head, string bodyMeshName)
		{
			if (bodyMeshName == null)
				return FindBody(root, head);
			return root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(renderer => renderer.name == bodyMeshName && Array.IndexOf(renderer.bones, head) >= 0);
		}

		private static void AttachToPrefab(string prefabPath, Mesh patch, Material material, AvatarTearData data, StringBuilder log)
		{
			GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
			try
			{
				Transform head = root.GetComponentsInChildren<Transform>(true).Single(node => node.name == HEAD_BONE);
				SkinnedMeshRenderer body = FindBody(root, head, AvatarFaceCharacters.BodyMeshNameForPrefab(prefabPath));
				int headIndex = Array.IndexOf(body.bones, head);
				float tolerance = body.sharedMesh.bounds.size.magnitude * 1e-4f;
				int shared = CountSharedVertices(body.sharedMesh, patch, tolerance);
				if (shared < MIN_SHARED_VERTICES)
					throw new InvalidOperationException($"패치가 몸 메시 공간에 없음 (겹친 꼭짓점 {shared}). 굽기의 Body 변환과 가져오기 축을 확인");

				Transform old = head.Find(PATCH_OBJECT_NAME);
				if (old != null)
					UnityEngine.Object.DestroyImmediate(old.gameObject);
				GameObject patchObject = new(PATCH_OBJECT_NAME);
				patchObject.transform.SetParent(head, false);
				// 바인드 포즈 = 몸 메시 공간 -> 머리뼈 공간. 패치 메시도 몸 메시 공간이라 이 행렬이 곧 패치의 로컬 변환
				Matrix4x4 bindPose = body.sharedMesh.bindposes[headIndex];
				patchObject.transform.localPosition = bindPose.GetColumn(3);
				patchObject.transform.localRotation = bindPose.rotation;
				patchObject.transform.localScale = bindPose.lossyScale;
				patchObject.AddComponent<MeshFilter>().sharedMesh = patch;
				MeshRenderer renderer = patchObject.AddComponent<MeshRenderer>();
				renderer.sharedMaterial = material;
				renderer.shadowCastingMode = ShadowCastingMode.Off;
				renderer.receiveShadows = false;
				renderer.lightProbeUsage = LightProbeUsage.Off;
				renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				renderer.enabled = false;

				AvatarTearDriver driver = root.GetComponent<AvatarTearDriver>();
				if (driver == null)
					driver = root.AddComponent<AvatarTearDriver>();
				SerializedObject serialized = new(driver);
				serialized.FindProperty("face").objectReferenceValue = root.GetComponent<AvatarFace>();
				serialized.FindProperty("tearRenderer").objectReferenceValue = renderer;
				serialized.FindProperty("bodyRenderer").objectReferenceValue = body;
				serialized.FindProperty("data").objectReferenceValue = data;
				serialized.ApplyModifiedPropertiesWithoutUndo();
				if (root.GetComponent<AvatarFace>() == null)
					throw new InvalidOperationException("프리팹 뿌리에 얼굴 (AvatarFace) 이 없음: " + prefabPath);
				PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
				log.Append($"prefab (shared verts {shared}); ");
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(root);
			}
		}
	}
}
