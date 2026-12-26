using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WitchMendokusai.EditorTools;

namespace WitchMendokusai.Tests
{
	// 링 프리팹에 구운 눈물 (AvatarTearSetup) 이 바르게 붙었는지 구조로 확인. 화면은 시험이 아니라 Game 뷰 그림으로 판정
	[TestFixture("ring")]
	[TestFixture("ringtall")]
	public class RingTearPrefabTests
	{
		private readonly AvatarFaceCharacter character;

		public RingTearPrefabTests(string id) => character = AvatarFaceCharacters.All.Single(candidate => candidate.Id == id);

		private GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>(character.RigPrefabPath);

		private static SkinnedMeshRenderer Body(GameObject root) =>
			AvatarTearSetup.FindBody(root, root.GetComponentsInChildren<Transform>(true).Single(node => node.name == "Head"));

		[Test]
		public void The_tear_driver_is_wired_to_the_face_the_body_the_patch_and_the_data()
		{
			GameObject prefab = Prefab();
			AvatarTearDriver driver = prefab.GetComponent<AvatarTearDriver>();
			Assert.That(driver, Is.Not.Null);
			SerializedObject serialized = new(driver);
			Assert.That(serialized.FindProperty("face").objectReferenceValue, Is.SameAs(prefab.GetComponent<AvatarFace>()));
			Assert.That(serialized.FindProperty("bodyRenderer").objectReferenceValue, Is.SameAs(Body(prefab)));
			Assert.That(serialized.FindProperty("data").objectReferenceValue, Is.SameAs(AssetDatabase.LoadAssetAtPath<AvatarTearData>(AvatarTearSetup.DataPath(character.Folder, character.Id))));
			Renderer tear = (Renderer)serialized.FindProperty("tearRenderer").objectReferenceValue;
			Assert.That(tear, Is.Not.Null);
			Assert.That(tear.transform.parent.name, Is.EqualTo("Head"), "패치는 머리뼈 자식");
			Assert.That(tear.enabled, Is.False, "구동자가 켜므로 프리팹에서는 꺼 둠 (1인칭 숨김 목록에 안 들어가게)");
			Assert.That(tear.sharedMaterial.shader.name, Is.EqualTo("WM/Avatar Tear"));
		}

		[Test]
		public void The_baked_data_has_the_shapes_the_shader_and_timeline_expect()
		{
			AvatarTearData data = AssetDatabase.LoadAssetAtPath<AvatarTearData>(AvatarTearSetup.DataPath(character.Folder, character.Id));
			Assert.That(data, Is.Not.Null);
			Assert.DoesNotThrow(data.Validate);
			Assert.That(data.PathLength, Is.GreaterThan(1f));
			Assert.That(data.Anchor.x, Is.InRange(data.XRange.x, data.XRange.y), "눈물 시작점은 눈꺼풀 선 위");
			Assert.That(Vector3.Dot(data.FaceRight, data.FaceUp), Is.EqualTo(0f).Within(1e-3f));
			Assert.That(new TearTimeline(data.PathLength, data.Gravity, new TearTimelineSettings()).RollSeconds, Is.LessThan(9f), "방울이 턱까지 감");
		}

		[Test]
		public void The_shut_lid_reaches_the_lower_lid_so_no_water_is_left_on_the_closed_eye()
		{
			AvatarTearData data = AssetDatabase.LoadAssetAtPath<AvatarTearData>(AvatarTearSetup.DataPath(character.Folder, character.Id));
			float lowestLower = float.MinValue;
			foreach (float edge in data.LowerLid)
				lowestLower = Mathf.Max(lowestLower, edge);
			for (int i = 0; i < AvatarTearData.ARC_SAMPLES; i++)
			{
				Assert.That(data.ShutLid[i], Is.LessThanOrEqualTo(lowestLower + 0.01f), "아래 눈꺼풀의 가장 낮은 점보다 더 내려가지 않음: " + i);
				Assert.That(data.ShutLid[i], Is.GreaterThanOrEqualTo(data.UpperLid[i]), "감으면 내려옴 (y 는 아래로): " + i);
				Assert.That(data.ShutLid[i], Is.GreaterThanOrEqualTo(data.LowerLid[i] - 1e-3f), "아래 눈꺼풀 선까지: " + i);
			}
		}

		[Test]
		public void The_patch_sits_on_the_skin_at_the_bind_pose()
		{
			GameObject instance = Object.Instantiate(Prefab());
			try
			{
				SkinnedMeshRenderer body = Body(instance);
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
		public void The_skin_under_the_patch_moves_only_with_the_head_so_the_rigid_patch_stays_on_it()
		{
			GameObject instance = Object.Instantiate(Prefab());
			try
			{
				SkinnedMeshRenderer body = Body(instance);
				MeshFilter patch = instance.GetComponentsInChildren<MeshFilter>(true).Single(filter => filter.name == "TearPatch");
				Mesh bodyMesh = body.sharedMesh;
				Mesh patchMesh = patch.sharedMesh;
				int headIndex = System.Array.IndexOf(body.bones, patch.transform.parent);
				float tolerance = bodyMesh.bounds.size.magnitude * 1e-4f;
				Vector3[] bodyVertices = bodyMesh.vertices;
				Vector3[] patchVertices = patchMesh.vertices;
				System.Collections.Generic.List<Vector2> path = new();
				patchMesh.GetUVs(0, path);
				Unity.Collections.NativeArray<byte> bonesPerVertex = bodyMesh.GetBonesPerVertex();
				Unity.Collections.NativeArray<BoneWeight1> weights = bodyMesh.GetAllBoneWeights();
				int[] firstWeight = new int[bodyVertices.Length];
				for (int i = 1; i < bodyVertices.Length; i++)
					firstWeight[i] = firstWeight[i - 1] + bonesPerVertex[i - 1];

				int covered = 0;
				int below = 0;
				float minimumHead = 1f;
				float jawPath = -1f;
				float jawHead = 1f;
				for (int i = 0; i < bodyVertices.Length; i++)
				{
					int nearest = -1;
					for (int j = 0; j < patchVertices.Length; j++)
					{
						if ((patchVertices[j] - bodyVertices[i]).sqrMagnitude <= tolerance * tolerance)
						{
							nearest = j;
							break;
						}
					}
					if (nearest < 0)
						continue;
					float head = 0f;
					for (int k = 0; k < bonesPerVertex[i]; k++)
					{
						BoneWeight1 weight = weights[firstWeight[i] + k];
						if (weight.boneIndex == headIndex)
							head += weight.weight;
					}
					covered++;
					if (head < 0.999f)
						below++;
					minimumHead = Mathf.Min(minimumHead, head);
					if (path[nearest].x > jawPath)
					{
						jawPath = path[nearest].x;
						jawHead = head;
					}
				}
				Assert.That(covered, Is.GreaterThanOrEqualTo(12));
				Assert.That(minimumHead, Is.GreaterThanOrEqualTo(0.999f),
					$"패치 아래 몸 꼭짓점 {covered} 개 중 {below} 개가 머리뼈 100% 가 아님. 최소 머리 가중치 {minimumHead:F3}, 턱 끝 (s {jawPath:F2}) {jawHead:F3}");
			}
			finally
			{
				Object.DestroyImmediate(instance);
			}
		}

		[Test]
		public void The_patch_mesh_carries_path_and_eye_coordinates_and_downhill_tangents()
		{
			Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(AvatarTearSetup.PatchPath(character.Folder, character.Id)).OfType<Mesh>().Single();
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
