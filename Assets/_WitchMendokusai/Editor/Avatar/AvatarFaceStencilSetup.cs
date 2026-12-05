using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 눈썹이 앞머리 (몸 메시 안의 불투명 머리카락) 위로 나오게 하는 스텐실 장치를 프리팹에 붙임.
	/// 얼굴 앞을 덮는 얇은 마스크 판이 스텐실 값 1 을 쓰고 (그리지는 않음), 눈썹 재질은 깊이 검사를 끄되 스텐실 값이 1 인 곳에만 그림.
	/// 판은 앞면만 쓰므로 뒤통수 쪽에서는 값이 안 써져 눈썹이 비치지 않음. 판은 머리뼈 아래에 두어 움직임을 따라감
	/// 판 크기는 눈썹 렌더러 전부의 합친 경계 상자 (표정마다 눈썹 높이가 달라도 덮이게) 에 여유를 둠
	/// </summary>
	public static class AvatarFaceStencilSetup
	{
		public const string PLATE_NAME = "FaceStencilPlate";
		public const string MASK_SHADER_NAME = "WM/Face Stencil Mask";
		public const int STENCIL_REF = 1;
		public const int BROW_QUEUE = 3100;
		public const float DEFAULT_WIDTH_MARGIN = 1.5f;
		public const float DEFAULT_HEIGHT_MARGIN = 2.5f;

		/// <summary>눈썹 재질: 깊이 검사 끔 (Always), 스텐실 값이 마스크와 같을 때만 그림 (Equal), 마스크 뒤에 그려지게 큐를 올림</summary>
		public static void ConfigureBrowMaterial(Material brow)
		{
			brow.SetFloat("_ZTest", (float)CompareFunction.Always);
			brow.SetFloat("_StencilRef", STENCIL_REF);
			brow.SetFloat("_StencilComp", (float)CompareFunction.Equal);
			brow.renderQueue = BROW_QUEUE;
			EditorUtility.SetDirty(brow);
		}

		public static void ConfigureMaskMaterial(Material mask)
		{
			mask.SetFloat("_StencilRef", STENCIL_REF);
			EditorUtility.SetDirty(mask);
		}

		/// <summary>
		/// 눈썹 렌더러에 눈썹 재질을 걸고, 머리뼈 아래에 마스크 판을 만듦. instance 는 기본 자세의 프리팹 인스턴스 (앞이 +Z, 위가 +Y)
		/// 판 렌더러는 꺼 둔 채 돌려줌 (켜고 끄는 건 AvatarFaceVectorDriver 가 맡음). 판 메시는 meshPath 에 자산으로 저장 (같은 경로면 덮어씀). 여유 배수는 눈썹 경계 상자 반폭과 반높이에 곱함 (DEFAULT_* 가 시험한 값)
		/// </summary>
		public static MeshRenderer Attach(GameObject instance, Transform headBone, SkinnedMeshRenderer[] brows, Material browMaterial, Material maskMaterial, string meshPath, float widthMargin, float heightMargin, StringBuilder log)
		{
			if (brows.Length == 0)
				throw new InvalidOperationException("눈썹 렌더러가 없음");
			foreach (SkinnedMeshRenderer brow in brows)
				brow.sharedMaterial = browMaterial;

			Bounds union = brows[0].bounds;
			for (int index = 1; index < brows.Length; index++)
				union.Encapsulate(brows[index].bounds);

			Transform root = instance.transform;
			Vector3 right = root.right * (union.extents.x * widthMargin);
			Vector3 up = root.up * (union.extents.y * heightMargin);
			Vector3[] world = { union.center - right - up, union.center - right + up, union.center + right + up, union.center + right - up };
			int[] triangles = { 0, 1, 2, 0, 2, 3 };
			Vector3 normal = Vector3.Cross(world[triangles[1]] - world[triangles[0]], world[triangles[2]] - world[triangles[0]]);
			if (Vector3.Dot(normal, root.forward) < 0f)
				triangles = new[] { 0, 2, 1, 0, 3, 2 };

			Vector3[] local = new Vector3[world.Length];
			for (int index = 0; index < world.Length; index++)
				local[index] = headBone.InverseTransformPoint(world[index]);
			Mesh mesh = SaveMesh(meshPath, local, triangles);

			Transform old = headBone.Find(PLATE_NAME);
			if (old != null)
				UnityEngine.Object.DestroyImmediate(old.gameObject);
			GameObject plate = new(PLATE_NAME);
			plate.layer = instance.layer;
			plate.transform.SetParent(headBone, false);
			plate.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = plate.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = maskMaterial;
			renderer.enabled = false;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			renderer.lightProbeUsage = LightProbeUsage.Off;
			renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
			log.Append("stencil plate " + union.center.ToString("F3") + " half " + (union.extents.x * widthMargin).ToString("F3") + "x" + (union.extents.y * heightMargin).ToString("F3") + " brows=" + brows.Length + "; ");
			return renderer;
		}

		private static Mesh SaveMesh(string path, Vector3[] vertices, int[] triangles)
		{
			Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
			if (mesh == null)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
				AssetDatabase.CreateAsset(mesh, path);
			}
			mesh.Clear();
			mesh.vertices = vertices;
			mesh.triangles = triangles;
			mesh.RecalculateBounds();
			EditorUtility.SetDirty(mesh);
			return mesh;
		}
	}
}
