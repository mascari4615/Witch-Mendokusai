using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WitchMendokusai.EditorTools;

namespace WitchMendokusai.Tests
{
	// 링 프리팹에 구운 눈물 (AvatarTearSetup) 이 바르게 붙었는지 구조로 확인. 화면은 시험이 아니라 Game 뷰 그림으로 판정
	public class RingTearPrefabTests
	{
		private const string FOLDER = "Assets/_WitchMendokusai/Domain/Doll/_Common/Avatars3D/Ring/";
		private const string PREFAB_PATH = FOLDER + "RingChibiRig.prefab";

		private static GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);

		[Test]
		public void The_tear_driver_is_wired_to_the_face_the_body_the_patch_and_the_data()
		{
			GameObject prefab = Prefab();
			AvatarTearDriver driver = prefab.GetComponent<AvatarTearDriver>();
			Assert.That(driver, Is.Not.Null);
			SerializedObject serialized = new(driver);
			Assert.That(serialized.FindProperty("face").objectReferenceValue, Is.SameAs(prefab.GetComponent<AvatarFaceStatic>()));
			Assert.That(serialized.FindProperty("bodyRenderer").objectReferenceValue, Is.SameAs(prefab.GetComponentInChildren<SkinnedMeshRenderer>(true)));
			Assert.That(serialized.FindProperty("data").objectReferenceValue, Is.SameAs(AssetDatabase.LoadAssetAtPath<AvatarTearData>(AvatarTearSetup.DataPath(FOLDER, "ring"))));
			Renderer tear = (Renderer)serialized.FindProperty("tearRenderer").objectReferenceValue;
			Assert.That(tear, Is.Not.Null);
			Assert.That(tear.transform.parent.name, Is.EqualTo("Head"), "패치는 머리뼈 자식");
			Assert.That(tear.enabled, Is.False, "구동자가 켜므로 프리팹에서는 꺼 둠 (1인칭 숨김 목록에 안 들어가게)");
			Assert.That(tear.sharedMaterial.shader.name, Is.EqualTo("WM/Avatar Tear"));
		}

		[Test]
		public void The_baked_data_has_the_shapes_the_shader_and_timeline_expect()
		{
			AvatarTearData data = AssetDatabase.LoadAssetAtPath<AvatarTearData>(AvatarTearSetup.DataPath(FOLDER, "ring"));
			Assert.That(data, Is.Not.Null);
			Assert.DoesNotThrow(data.Validate);
			Assert.That(data.PathLength, Is.GreaterThan(1f));
			Assert.That(data.Anchor.x, Is.InRange(data.XRange.x, data.XRange.y), "눈물 시작점은 눈꺼풀 선 위");
			Assert.That(Vector3.Dot(data.FaceRight, data.FaceUp), Is.EqualTo(0f).Within(1e-3f));
			Assert.That(new TearTimeline(data.PathLength, data.Gravity, new TearTimelineSettings()).RollSeconds, Is.LessThan(9f), "방울이 턱까지 감");
		}

		[Test]
		public void The_patch_sits_on_the_skin_at_the_bind_pose()
		{
			GameObject instance = Object.Instantiate(Prefab());
			try
			{
				SkinnedMeshRenderer body = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
				MeshFilter patch = instance.GetComponentsInChildren<MeshFilter>(true).Single(filter => filter.name == "TearPatch");
				// 패치는 몸 삼각형을 나눈 것이라 원래 꼭짓점이 몸 꼭짓점과 같은 메시 공간에서 겹침
				float tolerance = body.sharedMesh.bounds.size.magnitude * 1e-4f;
				Assert.That(AvatarTearSetup.CountSharedVertices(body.sharedMesh, patch.sharedMesh, tolerance), Is.GreaterThanOrEqualTo(12));
				// 머리뼈 아래 놓인 변환이 몸의 바인드 포즈와 같음
				Transform head = patch.transform.parent;
				int headIndex = System.Array.IndexOf(body.bones, head);
				Matrix4x4 bindPose = body.sharedMesh.bindposes[headIndex];
				Matrix4x4 local = Matrix4x4.TRS(patch.transform.localPosition, patch.transform.localRotation, patch.transform.localScale);
				for (int i = 0; i < 16; i++)
					Assert.That(local[i], Is.EqualTo(bindPose[i]).Within(1e-3f * Mathf.Max(1f, Mathf.Abs(bindPose[i]))), "행렬 " + i);
			}
			finally
			{
				Object.DestroyImmediate(instance);
			}
		}

		[Test]
		public void The_patch_mesh_carries_path_and_eye_coordinates_and_downhill_tangents()
		{
			Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(AvatarTearSetup.PatchPath(FOLDER, "ring")).OfType<Mesh>().Single();
			System.Collections.Generic.List<Vector2> path = new();
			System.Collections.Generic.List<Vector2> eye = new();
			mesh.GetUVs(0, path);
			mesh.GetUVs(1, eye);
			Assert.That(path.Count, Is.EqualTo(mesh.vertexCount));
			Assert.That(eye.Count, Is.EqualTo(mesh.vertexCount));
			Assert.That(mesh.tangents.Length, Is.EqualTo(mesh.vertexCount));
			AvatarTearSetup.FitEyeGradient(mesh, out _, out _, out float maxError);
			Assert.That(maxError, Is.LessThan(1e-3f), "눈 좌표는 정면 투영이라 위치의 일차식");
		}
	}
}
