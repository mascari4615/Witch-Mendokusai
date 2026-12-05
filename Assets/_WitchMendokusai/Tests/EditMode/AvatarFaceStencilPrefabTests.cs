using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.Tests
{
	// 티메토 프리팹의 눈썹 스텐실 장치: 눈썹 재질 값, 머리뼈 아래 마스크 판, 판이 눈썹을 앞에서 덮는지 (그림은 Play 캡처로)
	public class AvatarFaceStencilPrefabTests
	{
		private const string PREFAB_PATH = "Assets/_WitchMendokusai/Domain/Doll/Impl/TimetoDummy/Model3D/ChibiRig/TimetoChibiRig.prefab";
		private const string PLATE_NAME = "FaceStencilPlate";
		private const string HEAD_NAME = "Head";
		private const string BROW_PREFIX = "Brow_";

		private GameObject instance;

		[SetUp]
		public void SetUp()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
			Assert.That(prefab, Is.Not.Null, PREFAB_PATH);
			instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(instance);

		private Transform FindHead()
		{
			foreach (Transform node in instance.GetComponentsInChildren<Transform>(true))
			{
				if (node.name == HEAD_NAME)
					return node;
			}
			Assert.Fail("머리뼈가 없음");
			return null;
		}

		[Test]
		public void Brow_materials_draw_only_where_the_mask_wrote_stencil()
		{
			int browCount = 0;
			foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
			{
				if (skin.name.StartsWith(BROW_PREFIX) == false)
					continue;
				browCount++;
				Material material = skin.sharedMaterial;
				Assert.That(material.GetFloat("_ZTest"), Is.EqualTo((float)CompareFunction.Always), skin.name);
				Assert.That(material.GetFloat("_StencilComp"), Is.EqualTo((float)CompareFunction.Equal), skin.name);
				Assert.That(material.GetFloat("_StencilRef"), Is.EqualTo(1f), skin.name);
				Assert.That(material.renderQueue, Is.GreaterThan((int)RenderQueue.Transparent), skin.name);
			}
			Assert.That(browCount, Is.GreaterThan(0));
		}

		[Test]
		public void Mask_plate_hangs_under_the_head_bone_and_writes_the_same_stencil_value()
		{
			Transform plate = FindHead().Find(PLATE_NAME);
			Assert.That(plate, Is.Not.Null);
			MeshRenderer renderer = plate.GetComponent<MeshRenderer>();
			Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("WM/Face Stencil Mask"));
			Assert.That(renderer.sharedMaterial.GetFloat("_StencilRef"), Is.EqualTo(1f));
			Assert.That(renderer.sharedMaterial.renderQueue, Is.LessThan((int)RenderQueue.Transparent));
			Assert.That(plate.GetComponent<MeshFilter>().sharedMesh.triangles.Length, Is.EqualTo(6));
		}

		[Test]
		public void Mask_plate_faces_the_front_and_covers_every_brow()
		{
			Transform plate = FindHead().Find(PLATE_NAME);
			Mesh mesh = plate.GetComponent<MeshFilter>().sharedMesh;
			Vector3[] vertices = mesh.vertices;
			int[] triangles = mesh.triangles;
			Vector3 first = plate.TransformPoint(vertices[triangles[0]]);
			Vector3 normal = Vector3.Cross(plate.TransformPoint(vertices[triangles[1]]) - first, plate.TransformPoint(vertices[triangles[2]]) - first);
			Assert.That(Vector3.Dot(normal, instance.transform.forward), Is.GreaterThan(0f), "앞면이 앞을 향함");

			float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
			foreach (Vector3 vertex in vertices)
			{
				Vector3 world = plate.TransformPoint(vertex);
				float x = Vector3.Dot(world, instance.transform.right);
				float y = Vector3.Dot(world, instance.transform.up);
				minX = Mathf.Min(minX, x);
				maxX = Mathf.Max(maxX, x);
				minY = Mathf.Min(minY, y);
				maxY = Mathf.Max(maxY, y);
			}
			foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
			{
				if (skin.name.StartsWith(BROW_PREFIX) == false)
					continue;
				Bounds bounds = skin.bounds;
				float centerX = Vector3.Dot(bounds.center, instance.transform.right);
				float centerY = Vector3.Dot(bounds.center, instance.transform.up);
				Assert.That(centerX, Is.InRange(minX, maxX), skin.name + " 가로");
				Assert.That(centerY, Is.InRange(minY, maxY), skin.name + " 세로");
			}
		}
	}
}
